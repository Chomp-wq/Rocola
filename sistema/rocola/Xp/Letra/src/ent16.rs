// Y += A W con los pesos en 8 bits (como vienen en el archivo) y la entrada en 16: las cuentas de en medio son EXACTAS (enteros de 32) y lo unico que se
// redondea es la entrada, a 1/32767 de lo mas grande de su fila (medio paso: 0,000015). Cada peso ocupa 1 byte y no 4, y cada instruccion hace 8
// multiplicaciones y no 4: en el A4 (L1 de 16 KB, L2 de 1 MB para los dos nucleos y sin L3) lo caro era traer de la memoria.
// Orden: tiras de NR salidas; dentro, las entradas de a dos (o0k0 o0k1 o1k0 o1k1 ...). La fila de la entrada, tambien de a dos.
use std::arch::x86_64::*;
use std::sync::atomic::{AtomicU8, Ordering::Relaxed};
pub const COMUN: u8 = 0;
pub const XOP: u8 = 1;
/// (solo en las pruebas: la misma cuenta que XOP, en un Intel nuevo)
#[cfg(feature = "pruebas")]
pub const VNNI: u8 = 2;
static CUAL: AtomicU8 = AtomicU8::new(COMUN);
fn cual() -> u8 { CUAL.load(Relaxed) }
/// que instruccion se usa para multiplicar. Devuelve como quedo («xop», «dos» o «xop-mal»): va en la respuesta, para la bitacora de la rocola.
/// XOP solo si el procesador la dice, si la rocola no la prohibe (ROCOLA_LETRA_SIN_XOP=1: la pone cuando este programa murio por instruccion desconocida)
/// y si una cuenta chica sale igual que con las dos de siempre
pub fn escoge() -> &'static str {
    #[allow(unused_unsafe)]
    let xop = unsafe { __cpuid(0x8000_0000).eax >= 0x8000_0001 && __cpuid(0x8000_0001).ecx & (1 << 11) != 0 };
    // (solo en las pruebas: hacer como que el procesador tiene XOP, para probar la comprobacion y la caida por instruccion desconocida)
    #[cfg(feature = "pruebas")]
    let xop = xop || std::env::var_os("ROCOLA_LETRA_CPU_XOP").is_some();
    let prohibida = std::env::var_os("ROCOLA_LETRA_SIN_XOP").is_some_and(|x| x == "1");
    let (mut cual, mut como) = (COMUN, "dos");
    if xop && !prohibida {
        if unsafe { igual_que_dos::<XOP>() } { (cual, como) = (XOP, "xop"); } else { como = "xop-mal"; }
    }
    #[cfg(feature = "pruebas")]
    if let Ok(x) = std::env::var("ROCOLA_LETRA_MULT") {
        cual = x.parse().unwrap();
        como = match cual { XOP => "xop", VNNI => "vnni", _ => "dos" };
    }
    CUAL.store(cual, Relaxed);
    como
}
/// una cuenta chica (con los numeros mas grandes y de los dos signos) con `X` y con las dos de siempre: ¿sale lo mismo?
unsafe fn igual_que_dos<const X: u8>() -> bool {
    use std::hint::black_box;
    let x = black_box([32767i16, -32767, 12345, -1, 1, -20000, 0, 32767]);
    let w = black_box([127i16, -128, -77, 127, -128, 3, 99, 127]);
    let s = black_box([1_000_000_000i32, -1_000_000_000, 7, -7]);
    let (x, w, s) = (_mm_loadu_si128(x.as_ptr() as *const __m128i), _mm_loadu_si128(w.as_ptr() as *const __m128i), _mm_loadu_si128(s.as_ptr() as *const __m128i));
    let (mut a, mut b) = ([0i32; 4], [0i32; 4]);
    _mm_storeu_si128(a.as_mut_ptr() as *mut __m128i, mas::<X>(s, x, w));
    _mm_storeu_si128(b.as_mut_ptr() as *mut __m128i, mas::<COMUN>(s, x, w));
    black_box(a) == black_box(b)
}
const NR: usize = 8;
const MR: usize = 6;
/// entradas por vuelta: 2 tiras de pesos (4 KB) y las 6 filas (3 KB) caben en la L1. Nunca mas de 512: 512 * 32767 * 127 es lo que cabe en 32 bits
const KC: usize = 256;
/// tiras por cada vez que se leen las 6 filas (dos tiras: un renglon de memoria de la salida)
const PB: usize = 2;
/// filas que se acomodan de una vez
const MB: usize = 96;
pub struct Mat16 { pub k: usize, pub np: usize, rala: bool, kc: usize, kp: usize, w: Vec<i8>, e: Vec<f32>, b: Vec<f32> }
thread_local! { static EMPACA: std::cell::RefCell<Vec<i16>> = const { std::cell::RefCell::new(Vec::new()) }; }
impl Mat16 {
    /// w: n x k por filas (salida x entrada), con su escala por salida; `sal`, `ent`: cuales salidas y entradas se usan (todas si no hay)
    pub fn nueva((w, e): (&[i8], Vec<f32>), n: usize, k: usize, b: &[f32], sal: Option<&[usize]>, ent: Option<&[usize]>) -> Mat16 {
        assert!(w.len() == n * k && e.len() == n);
        let (ts, te): (Vec<usize>, Vec<usize>) = ((0..n).collect(), (0..k).collect());
        let (sal, ent) = (sal.unwrap_or(&ts), ent.unwrap_or(&te));
        let np = sal.len().next_multiple_of(NR);
        let (k2, kp) = (ent.len(), ent.len().next_multiple_of(2));
        let mut p = vec![0i8; np * kp];
        let (mut ee, mut bb) = (vec![0f32; np], vec![0f32; np]);
        for (o, &os) in sal.iter().enumerate() {
            for (i, &is) in ent.iter().enumerate() { p[o / NR * NR * kp + i / 2 * 2 * NR + o % NR * 2 + i % 2] = w[os * k + is]; }
            ee[o] = e[os];
            if !b.is_empty() { bb[o] = b[os]; }
        }
        Mat16 { k: k2, np, rala: false, kc: KC, kp, w: p, e: ee, b: bb }
    }
    /// una escala para cada `kc` entradas (si unas son mucho mas grandes que otras)
    pub fn cada(mut self, kc: usize) -> Mat16 { assert!(kc % 2 == 0 && kc <= KC); self.kc = kc; self }
    /// la entrada trae muchos ceros (sale de una relu): los pares que son cero en las 6 filas se saltan
    pub fn rala(mut self) -> Mat16 { self.rala = true; self }
    /// y: m x ldy; `fila(r)`: donde empieza la fila r de a
    pub unsafe fn run_filas(&self, fila: impl Fn(usize) -> *const f32, m: usize, y: &mut [f32], ldy: usize) {
        assert!(ldy >= self.np && y.len() >= m * ldy);
        for r in 0..m { y[r * ldy..r * ldy + self.np].copy_from_slice(&self.b); }
        self.acc(fila, m, y, ldy);
    }
    pub unsafe fn run(&self, a: &[f32], lda: usize, m: usize, y: &mut [f32], ldy: usize) {
        assert!(m == 0 || a.len() >= (m - 1) * lda + self.k);
        let p = a.as_ptr();
        self.run_filas(|r| p.add(r * lda), m, y, ldy);
    }
    /// y += a W (sin sesgo)
    pub unsafe fn acc(&self, fila: impl Fn(usize) -> *const f32, m: usize, y: &mut [f32], ldy: usize) {
        assert!(ldy >= self.np && (m == 0 || y.len() >= (m - 1) * ldy + self.np));
        crate::uso::respira();
        EMPACA.with(|e| {
            let g = &mut e.borrow_mut();
            match cual() {
                XOP => self.bloques::<XOP>(&fila, m, y, ldy, g),
                #[cfg(feature = "pruebas")]
                VNNI => self.bloques::<VNNI>(&fila, m, y, ldy, g),
                _ => self.bloques::<COMUN>(&fila, m, y, ldy, g),
            }
        });
    }
    unsafe fn bloques<const X: u8>(&self, fila: &impl Fn(usize) -> *const f32, m: usize, y: &mut [f32], ldy: usize, g: &mut Vec<i16>) {
        if g.len() < KC * (MB + 1) { g.resize(KC * (MB + 1), 0); }
        let (fi, g) = g.as_mut_ptr_range_split();
        let tiras = self.np / NR;
        let rala = self.rala && m > 1; // (`uno` no salta nada: con una sola fila va entera)
        let mut m0 = 0;
        while m0 < m {
            let mc = MB.min(m - m0);
            let mut sa = [0f32; MB]; // la escala de cada fila en esta vuelta
            let mut ix = [[0u16; KC / 2]; MB / MR]; // (rala) que pares van en cada 6 filas, y cuantos
            let mut cu = [0usize; MB / MR];
            let mut k0 = 0;
            while k0 < self.kp {
                let kc = self.kc.min(self.kp - k0);
                let (pares, hay) = (kc / 2, kc.min(self.k - k0));
                for r in 0..mc { sa[r] = tope(fila(m0 + r).add(k0), hay) / 32767.0; }
                let mut r = 0;
                while r < mc {
                    let n = MR.min(mc - r);
                    for q in 0..n {
                        a16(fila(m0 + r + q).add(k0), hay, kc, sa[r + q], fi);
                        let (s, d) = (fi as *const i32, g.add(r * kc) as *mut i32);
                        for i in 0..pares { *d.add(i * n + q) = s.add(i).read_unaligned(); }
                    }
                    cu[r / MR] = pares;
                    if !rala && n < MR { for i in 0..pares { ix[r / MR][i] = i as u16; } }
                    if rala {
                        let (d, x, mut c) = (g.add(r * kc) as *mut i32, &mut ix[r / MR], 0);
                        for i in 0..pares {
                            let mut hay = 0;
                            for q in 0..n { hay |= *d.add(i * n + q); }
                            if hay == 0 { continue; }
                            x[c] = i as u16;
                            for q in 0..n { *d.add(c * n + q) = *d.add(i * n + q); }
                            c += 1;
                        }
                        cu[r / MR] = c;
                    }
                    r += MR;
                }
                let mut p = 0;
                if m == 1 {
                    // una sola fila: cuatro tiras a la vez (ocho sumas en vuelo)
                    let w = |p: usize| self.w.as_ptr().add(p * NR * self.kp + k0 * NR);
                    while p + 4 <= tiras { uno::<X, 4>(pares, g, w(p), NR * self.kp, self.e.as_ptr().add(p * NR), sa[0], y.as_mut_ptr().add(p * NR)); p += 4; }
                    while p < tiras { uno::<X, 1>(pares, g, w(p), NR * self.kp, self.e.as_ptr().add(p * NR), sa[0], y.as_mut_ptr().add(p * NR)); p += 1; }
                }
                while p < tiras {
                    if p % 32 == 0 { crate::uso::respira(); }
                    let pf = (p + PB).min(tiras);
                    let mut r = 0;
                    while r < mc {
                        for t in p..pf {
                            let (a, w, e) = (g.add(r * kc), self.w.as_ptr().add(t * NR * self.kp + k0 * NR), self.e.as_ptr().add(t * NR));
                            let yp = y.as_mut_ptr().add((m0 + r) * ldy + t * NR);
                            let (pares, x) = (cu[r / MR], ix[r / MR].as_ptr());
                            if rala && mc - r >= MR { micro::<X, true, MR>(pares, a, x, w, e, &sa[r..], yp, ldy); continue; }
                            match mc - r {
                                1 => micro::<X, true, 1>(pares, a, x, w, e, &sa[r..], yp, ldy),
                                2 => micro::<X, true, 2>(pares, a, x, w, e, &sa[r..], yp, ldy),
                                3 => micro::<X, true, 3>(pares, a, x, w, e, &sa[r..], yp, ldy),
                                4 => micro::<X, true, 4>(pares, a, x, w, e, &sa[r..], yp, ldy),
                                5 => micro::<X, true, 5>(pares, a, x, w, e, &sa[r..], yp, ldy),
                                _ => micro::<X, false, 6>(pares, a, x, w, e, &sa[r..], yp, ldy),
                            }
                        }
                        r += MR;
                    }
                    p = pf;
                }
                k0 += kc;
            }
            m0 += mc;
        }
    }
}
trait Parte { fn as_mut_ptr_range_split(&mut self) -> (*mut i16, *mut i16); }
/// la fila suelta (KC) y lo acomodado (KC x MB)
impl Parte for Vec<i16> { fn as_mut_ptr_range_split(&mut self) -> (*mut i16, *mut i16) { let p = self.as_mut_ptr(); (p, unsafe { p.add(KC) }) } }
/// lo mas grande (sin signo) de la fila
#[inline(always)]
unsafe fn tope(a: *const f32, k: usize) -> f32 {
    let q = _mm_castsi128_ps(_mm_set1_epi32(0x7fff_ffff));
    let mut s = [_mm_setzero_ps(); 4];
    let mut i = 0;
    while i + 16 <= k {
        for n in 0..4 { s[n] = _mm_max_ps(s[n], _mm_and_ps(q, _mm_loadu_ps(a.add(i + 4 * n)))); }
        i += 16;
    }
    while i + 4 <= k { s[0] = _mm_max_ps(s[0], _mm_and_ps(q, _mm_loadu_ps(a.add(i)))); i += 4; }
    let m = _mm_max_ps(_mm_max_ps(s[0], s[1]), _mm_max_ps(s[2], s[3]));
    let mut v = [0f32; 4];
    _mm_storeu_ps(v.as_mut_ptr(), m);
    let mut x = v[0].max(v[1]).max(v[2].max(v[3]));
    while i < k { x = x.max((*a.add(i)).abs()); i += 1; }
    x
}
/// `n` numeros a enteros de 16 bits (de paso `s`), con ceros hasta `kc`
#[inline(always)]
unsafe fn a16(a: *const f32, n: usize, kc: usize, s: f32, d: *mut i16) {
    let v = if s > 0.0 { 1.0 / s } else { 0.0 };
    let q = _mm_set1_ps(v);
    let mut i = 0;
    while i + 8 <= n {
        let x = _mm_cvtps_epi32(_mm_mul_ps(q, _mm_loadu_ps(a.add(i))));
        let y = _mm_cvtps_epi32(_mm_mul_ps(q, _mm_loadu_ps(a.add(i + 4))));
        _mm_storeu_si128(d.add(i) as *mut __m128i, _mm_packs_epi32(x, y));
        i += 8;
    }
    while i < n { *d.add(i) = _mm_cvtss_si32(_mm_set_ss(*a.add(i) * v)).clamp(-32767, 32767) as i16; i += 1; }
    while i < kc { *d.add(i) = 0; i += 1; }
}
/// s + (de a dos) x * w. En el A4 (Piledriver) hay UNA instruccion que hace las dos cosas (XOP, vpmadcswd); si no la hay, dos
#[inline(always)]
unsafe fn mas<const X: u8>(s: __m128i, x: __m128i, w: __m128i) -> __m128i {
    let mut d = s;
    match X {
        XOP => std::arch::asm!("vpmadcswd {d}, {x}, {w}, {d}", d = inout(xmm_reg) d, x = in(xmm_reg) x, w = in(xmm_reg) w, options(pure, nomem, nostack, preserves_flags)),
        #[cfg(feature = "pruebas")]
        VNNI => std::arch::asm!("{{vex}} vpdpwssd {d}, {x}, {w}", d = inout(xmm_reg) d, x = in(xmm_reg) x, w = in(xmm_reg) w, options(pure, nomem, nostack, preserves_flags)),
        _ => d = _mm_add_epi32(s, _mm_madd_epi16(x, w)),
    }
    d
}
#[inline(always)]
unsafe fn micro<const X: u8, const RALA: bool, const R: usize>(pares: usize, a: *const i16, ix: *const u16, w: *const i8, e: *const f32, sa: &[f32], y: *mut f32, ldy: usize) {
    let mut s0 = [_mm_setzero_si128(); R];
    let mut s1 = [_mm_setzero_si128(); R];
    let a = a as *const f32;
    for i in 0..pares {
        let j = if RALA { *ix.add(i) as usize } else { i };
        let w0 = _mm_cvtepi8_epi16(_mm_loadl_epi64(w.add(j * 2 * NR) as *const __m128i));
        let w1 = _mm_cvtepi8_epi16(_mm_loadl_epi64(w.add(j * 2 * NR + NR) as *const __m128i));
        for r in 0..R {
            let x = _mm_castps_si128(_mm_load1_ps(a.add(i * R + r)));
            s0[r] = mas::<X>(s0[r], x, w0);
            s1[r] = mas::<X>(s1[r], x, w1);
        }
    }
    let (e0, e1) = (_mm_loadu_ps(e), _mm_loadu_ps(e.add(4)));
    for r in 0..R {
        let (q, s) = (y.add(r * ldy), _mm_set1_ps(*sa.get_unchecked(r)));
        _mm_storeu_ps(q, _mm_add_ps(_mm_loadu_ps(q), _mm_mul_ps(_mm_cvtepi32_ps(s0[r]), _mm_mul_ps(e0, s))));
        _mm_storeu_ps(q.add(4), _mm_add_ps(_mm_loadu_ps(q.add(4)), _mm_mul_ps(_mm_cvtepi32_ps(s1[r]), _mm_mul_ps(e1, s))));
    }
}
#[inline(always)]
unsafe fn uno<const X: u8, const P: usize>(pares: usize, a: *const i16, w: *const i8, salto: usize, e: *const f32, sa: f32, y: *mut f32) {
    let mut s0 = [_mm_setzero_si128(); P];
    let mut s1 = [_mm_setzero_si128(); P];
    let a = a as *const f32;
    for i in 0..pares {
        let x = _mm_castps_si128(_mm_load1_ps(a.add(i)));
        for p in 0..P {
            let wp = w.add(p * salto + i * 2 * NR);
            s0[p] = mas::<X>(s0[p], x, _mm_cvtepi8_epi16(_mm_loadl_epi64(wp as *const __m128i)));
            s1[p] = mas::<X>(s1[p], x, _mm_cvtepi8_epi16(_mm_loadl_epi64(wp.add(NR) as *const __m128i)));
        }
    }
    let s = _mm_set1_ps(sa);
    for p in 0..P {
        let (q, e) = (y.add(p * NR), e.add(p * NR));
        _mm_storeu_ps(q, _mm_add_ps(_mm_loadu_ps(q), _mm_mul_ps(_mm_cvtepi32_ps(s0[p]), _mm_mul_ps(_mm_loadu_ps(e), s))));
        _mm_storeu_ps(q.add(4), _mm_add_ps(_mm_loadu_ps(q.add(4)), _mm_mul_ps(_mm_cvtepi32_ps(s1[p]), _mm_mul_ps(_mm_loadu_ps(e.add(4)), s))));
    }
}

#[cfg(test)]
mod pruebas {
    use super::*;
    /// LAS FILAS SUELTAS (el error que hubo: con la entrada llena de ceros y UNA sola fila se usaban los pares equivocados): contra la misma cuenta
    /// hecha a mano, con y sin «rala», de 1 a 13 filas y con casi todo en cero
    #[test]
    fn filas_y_ceros() {
        let mut r = 12345u64;
        let mut azar = move || { r = r.wrapping_mul(6364136223846793005).wrapping_add(1); (r >> 33) as u32 };
        for &(n, k) in &[(8usize, 6usize), (24, 37), (40, 300), (72, 515)] {
            let w: Vec<i8> = (0..n * k).map(|_| (azar() % 255) as i32 as i8).collect();
            let e: Vec<f32> = (0..n).map(|_| 0.001 + (azar() % 1000) as f32 * 1e-5).collect();
            for m in 1..=13usize {
                for rala in [false, true] {
                    let a: Vec<f32> = (0..m * k).map(|i| if (i % k) % 3 != 0 || azar() % 4 == 0 { 0.0 } else { (azar() % 2001) as f32 / 1000.0 - 1.0 }).collect();
                    let mut mat = Mat16::nueva((&w, e.clone()), n, k, &[], None, None);
                    if rala { mat = mat.rala(); }
                    let mut y = vec![0f32; m * mat.np];
                    unsafe { mat.run(&a, k, m, &mut y, mat.np) };
                    for f in 0..m {
                        for o in 0..n {
                            let mut suma = 0f64;
                            let mut margen = 1e-4f64;
                            let mut k0 = 0;
                            while k0 < k {
                                let fin = (k0 + KC).min(k);
                                let s = a[f * k + k0..f * k + fin].iter().fold(0f32, |x, v| x.max(v.abs())) / 32767.0;
                                for i in k0..fin {
                                    let q = if s > 0.0 { (a[f * k + i] as f64 / s as f64).round_ties_even() } else { 0.0 };
                                    suma += q * w[o * k + i] as f64 * e[o] as f64 * s as f64;
                                    margen += 1e-6 * (w[o * k + i] as f64 * e[o] as f64).abs();
                                }
                                k0 = fin;
                            }
                            let dio = y[f * mat.np + o] as f64;
                            assert!((dio - suma).abs() <= margen + suma.abs() * 1e-5, "n {n} k {k} filas {m} rala {rala} fila {f} salida {o}: {dio} y es {suma}");
                        }
                    }
                }
            }
        }
    }
    /// la comprobacion de XOP al abrir: con las dos de siempre contra si mismas sale igual
    #[test]
    fn comprobacion() { assert!(unsafe { igual_que_dos::<COMUN>() }); }
}
