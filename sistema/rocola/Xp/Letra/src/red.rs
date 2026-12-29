// Las dos redes, iguales paso por paso a las de referencia (Open-Unmix y la de Queen Mary, en PyTorch)
use crate::fft::Fft;
use crate::ent16::Mat16;
use crate::gemm::Mat;
use crate::pesos::Pesos;
use crate::vx::*;
use crate::wino::{Obra, Wino};

pub fn hann(n: usize) -> Vec<f32> { (0..n).map(|i| (0.5 - 0.5 * (2.0 * std::f64::consts::PI * i as f64 / n as f64).cos()) as f32).collect() }
#[inline(always)]
fn espejo(i: isize, n: usize) -> usize { if i < 0 { (-i) as usize } else if i as usize >= n { 2 * n - 2 - i as usize } else { i as usize } }

// compuertas i,f,g,o -> c, h
#[inline(always)]
unsafe fn celda<V: Vx>(z: &[f32], h: &mut [f32], c: &mut [f32]) {
    let n = h.len();
    let mut k = 0;
    while k < n {
        let i = sig(V::ld(z.as_ptr().add(k)));
        let f = sig(V::ld(z.as_ptr().add(n + k)));
        let g = tanh(V::ld(z.as_ptr().add(2 * n + k)));
        let o = sig(V::ld(z.as_ptr().add(3 * n + k)));
        let cn = f.mul(V::ld(c.as_ptr().add(k))).fma(i, g);
        cn.st(c.as_mut_ptr().add(k));
        o.mul(tanh(cn)).st(h.as_mut_ptr().add(k));
        k += V::W;
    }
}
pub const H: usize = 256;
/// de una fila de compuertas a la siguiente: un renglon de memoria mas de lo justo (a 4 KB justos, las seis filas que se calculan juntas caen en el mismo sitio de la L1)
const LZ: usize = 4 * H + 16;
pub struct Lstm { wx: Mat16, wh: Mat16 }
impl Lstm {
    pub fn new(p: &Pesos, n: &str, ent: usize) -> Lstm {
        Lstm {
            wx: Mat16::nueva(p.crudos(&format!("{n}.wx")), 4 * H, ent, &p.lee(&format!("{n}.b")), None, None),
            wh: Mat16::nueva(p.crudos(&format!("{n}.wh")), 4 * H, H, &[], None, None),
        }
    }
    /// Varias secuencias a la vez. `l[s]`: su largo; `pasos[s]`: cuantos pasos hacen falta (de ida, los primeros; de vuelta, los ultimos).
    /// `x(s, t)`: la entrada; con `ya`, su multiplicacion ya hecha (fila de 4H). Sale en o[(ini[s]+t)*512 + col..]
    unsafe fn corre<V: Vx>(&self, x: impl Fn(usize, usize) -> *const f32, ya: bool, l: &[usize], ini: &[usize], pasos: &[usize], vuelta: bool, o: &mut [f32], col: usize) {
        // las mas largas primero: las que siguen vivas en cada paso son siempre las primeras
        let mut ord: Vec<usize> = (0..l.len()).collect();
        ord.sort_by_key(|&s| std::cmp::Reverse(pasos[s]));
        let ns = l.len();
        let (mut h, mut c) = (vec![0f32; ns * H], vec![0f32; ns * H]);
        let max = *pasos.iter().max().unwrap_or(&0);
        // de a VT pasos: lo de la entrada se multiplica junto y cabe en la L2
        let vt = (96 / ns).clamp(8, 96);
        let mut z = vec![0f32; vt * ns * LZ];
        let mut filas: Vec<*const f32> = Vec::with_capacity(vt * ns);
        let mut t0 = 0;
        while t0 < max {
            let t1 = (t0 + vt).min(max);
            filas.clear();
            for t in t0..t1 { for &s in ord.iter().take_while(|&&s| pasos[s] > t) { filas.push(x(s, if vuelta { l[s] - 1 - t } else { t })); } }
            if ya { for (r, &p) in filas.iter().enumerate() { std::ptr::copy_nonoverlapping(p, z.as_mut_ptr().add(r * LZ), 4 * H); } }
            else { self.wx.run_filas(|r| filas[r], filas.len(), &mut z, LZ); }
            let mut r = 0;
            for t in t0..t1 {
                let n = ord.iter().take_while(|&&s| pasos[s] > t).count();
                let zz = &mut z[r * LZ..(r + n) * LZ];
                let ph = h.as_ptr();
                self.wh.acc(|r| ph.add(r * H), n, zz, LZ);
                for i in 0..n {
                    let s = ord[i];
                    let fila = ini[s] + if vuelta { l[s] - 1 - t } else { t };
                    celda::<V>(&zz[i * LZ..i * LZ + 4 * H], &mut h[i * H..(i + 1) * H], &mut c[i * H..(i + 1) * H]);
                    o[fila * 2 * H + col..fila * 2 * H + col + H].copy_from_slice(&h[i * H..(i + 1) * H]);
                }
                r += n;
            }
            t0 = t1;
        }
    }
}
pub struct Bi { ida: Lstm, vuelta: Lstm }
impl Bi {
    pub fn new(p: &Pesos, n: &str, ent: usize) -> Bi { Bi { ida: Lstm::new(p, &format!("{n}.ida"), ent), vuelta: Lstm::new(p, &format!("{n}.vuelta"), ent) } }
    /// x: las secuencias seguidas. `sirve[s]`: de que cuadro a cual (dentro de la secuencia) se va a usar lo que sale
    /// (o: lo que sale; no se limpia: lo que no se va a usar se queda como estaba)
    pub unsafe fn corre<V: Vx>(&self, x: &[f32], l: &[usize], sirve: &[(usize, usize)], o: &mut Vec<f32>) {
        let (ini, filas) = inicios(l);
        let ent = self.ida.wx.k;
        assert!(x.len() >= filas * ent);
        let p = x.as_ptr();
        o.resize(filas * 2 * H, 0.0);
        let (pi, pv): (Vec<usize>, Vec<usize>) = l.iter().zip(sirve).map(|(&l, &(a, b))| (b, l - a)).unzip();
        self.ida.corre::<V>(|s, t| p.add((ini[s] + t) * ent), false, l, &ini, &pi, false, o, 0);
        self.vuelta.corre::<V>(|s, t| p.add((ini[s] + t) * ent), false, l, &ini, &pv, true, o, H);
    }
    /// lo mismo cuando las secuencias se traslapan: `fila[s] + t` es el cuadro de x (cada cuadro se multiplica una vez)
    pub unsafe fn corre_juntas<V: Vx>(&self, x: &[f32], n: usize, fila: &[usize], l: &[usize], a: &mut Vec<f32>, o: &mut Vec<f32>) {
        let (ini, filas) = inicios(l);
        o.resize(filas * 2 * H, 0.0);
        a.resize(n * LZ, 0.0);
        for (d, m) in [&self.ida, &self.vuelta].iter().enumerate() {
            m.wx.run(x, m.wx.k, n, a, LZ);
            let p = a.as_ptr();
            m.corre::<V>(|s, t| p.add((fila[s] + t) * LZ), true, l, &ini, l, d == 1, o, d * H);
        }
    }
}
fn inicios(l: &[usize]) -> (Vec<usize>, usize) { let mut n = 0; (l.iter().map(|&q| { let i = n; n += q; i }).collect(), n) }
fn mat(p: &Pesos, n: &str, sal: usize, ent: usize, vs: Option<&[usize]>, ve: Option<&[usize]>) -> Mat16 { Mat16::nueva(p.crudos(&format!("{n}.w")), sal, ent, &p.lee(&format!("{n}.b")), vs, ve) }
#[inline(always)]
unsafe fn relu(x: &mut [f32]) { for v in x { *v = v.max(0.0); } }

// ---------------- la voz (Open-Unmix) ----------------
const N4: usize = 4096;
pub const HOP: usize = 1024;
const BU: usize = 1487; // casillas que entran
const KS: usize = 744; // casillas que salen
/// `vivas`: las casillas del espectro que la capa de entrada de verdad mira (las demas tienen todos sus pesos en cero)
pub struct Voz { ent: Mat, vivas: Vec<usize>, r: Vec<Bi>, med: Mat16, sal: Mat16, fft: Fft, ifft: Fft, w: Vec<f32> }
/// cuadros de cada trozo, traslape a cada lado y trozos que se calculan juntos
const TROZO: usize = 384;
const TRASLAPE: usize = 96;
const LOTE: usize = 6;
impl Voz {
    pub fn new<V: Vx>(p: &Pesos) -> Voz {
        // los dos lados llevan el mismo sonido (mono): sus pesos se suman y se multiplica una sola vez
        let w = p.lee("ent.w");
        let vivas: Vec<usize> = (0..BU).filter(|&k| (0..512).any(|o| w[o * 2 * BU + k] != 0.0 || w[o * 2 * BU + BU + k] != 0.0)).collect();
        let nv = vivas.len();
        let mut q = vec![0f32; 512 * nv];
        for o in 0..512 { for (i, &k) in vivas.iter().enumerate() { q[o * nv + i] = w[o * 2 * BU + k] + w[o * 2 * BU + BU + k]; } }
        let ent = Mat::new::<V>(&q, 512, nv, nv, &p.lee("ent.b"));
        // las unidades de en medio que no le llegan a ninguna salida
        let ws = p.crudos("sal.w").0;
        let u: Vec<usize> = (0..512).filter(|&i| (0..2 * KS).any(|o| ws[o * 512 + i] != 0)).collect();
        Voz { ent, vivas, r: (0..3).map(|l| Bi::new(p, &format!("r{l}"), 512)).collect(),
              med: mat(p, "med", 512, 1024, Some(&u), None), sal: mat(p, "sal", 2 * KS, 512, None, Some(&u)).rala(), fft: Fft::new(N4), ifft: Fft::new(2048), w: hann(N4) }
    }
    /// STFT de los cuadros `cu`: llama sale(indice, re, im) con las primeras BU casillas
    unsafe fn stft<V: Vx>(&self, x: &[f32], cu: &[usize], mut sale: impl FnMut(usize, &[f32], &[f32])) {
        let n = x.len();
        let w = V::W;
        let z = V::set(0.0);
        let (mut b, mut re, mut im) = (vec![z; N4], vec![z; N4 / 2], vec![z; N4 / 2]);
        let (mut xr, mut xi) = (vec![z; N4 / 2 + 1], vec![z; N4 / 2 + 1]);
        let mut tmp = vec![0f32; w * N4];
        let (mut fr, mut fi) = (vec![0f32; BU * w], vec![0f32; BU * w]);
        for g in (0..cu.len()).step_by(w) {
            for l in 0..w {
                let t = cu[(g + l).min(cu.len() - 1)];
                for i in 0..N4 { tmp[i * w + l] = x[espejo((t * HOP + i) as isize - (N4 / 2) as isize, n)] * self.w[i]; }
            }
            for i in 0..N4 { b[i] = V::ld(tmp.as_ptr().add(i * w)); }
            self.fft.directa(&b, &mut re, &mut im, &mut xr, &mut xi);
            for k in 0..BU { xr[k].st(fr.as_mut_ptr().add(k * w)); xi[k].st(fi.as_mut_ptr().add(k * w)); }
            for l in 0..w.min(cu.len() - g) {
                let mut r = [0f32; BU];
                let mut m = [0f32; BU];
                for k in 0..BU { r[k] = fr[k * w + l]; m[k] = fi[k * w + l]; }
                sale(g + l, &r, &m);
            }
        }
    }
    /// x: mono 44100; `quiere[t]`: cuadros que hacen falta. Sale la voz mono a 22050.
    /// La cancion se va soltando conforme se usa (y la voz se va llenando): nunca estan las dos enteras en la memoria.
    pub unsafe fn voz<V: Vx>(&self, mut x: Vec<f32>, quiere: &[bool]) -> Vec<f32> {
        let n = x.len();
        let tt = n / HOP + 1;
        assert_eq!(quiere.len(), tt);
        let mut sal = vec![0f32; tt * 512 + 2048];
        // trozos: tramos seguidos que hacen falta, partidos de a `trozo`
        let mut tz: Vec<(usize, usize)> = Vec::new();
        let mut a = 0;
        while a < tt {
            if !quiere[a] { a += 1; continue; }
            let mut b = a;
            while b < tt && quiere[b] { b += 1; }
            let mut s = a;
            while s < b { let e = (s + TROZO).min(b); tz.push((s, e)); s = e; }
            a = b;
        }
        let w2: Vec<f32> = self.w.iter().step_by(2).cloned().collect();
        let z = V::set(0.0);
        let (mut re, mut im, mut yr, mut yi, mut q) = (vec![z; 1024], vec![z; 1024], vec![z; 1025], vec![z; 1025], vec![z; 2048]);
        // lo de cada grupo, en el mismo sitio que lo del anterior
        let (mut e, mut zm, mut a0, mut y, mut o): (Vec<f32>, Vec<f32>, Vec<f32>, Vec<f32>, Vec<f32>) = Default::default();
        const L: usize = 96;
        let nv = self.vivas.len();
        let nm = self.med.np;
        let (mut mag, mut ey, mut md, mut k) = (vec![0f32; L * nv], vec![0f32; L * 1024], vec![0f32; L * nm], vec![0f32; L * 2 * KS]);
        let (mut fr, mut fi) = (vec![0f32; KS * V::W], vec![0f32; KS * V::W]);
        let mut soltado = 0;
        for (ng, grupo) in tz.chunks(LOTE).enumerate() {
            let ctx: Vec<(usize, usize)> = grupo.iter().map(|&(a, b)| (a.saturating_sub(TRASLAPE), (b + TRASLAPE).min(tt))).collect();
            let mut cu: Vec<usize> = ctx.iter().flat_map(|&(a, b)| a..b).collect();
            cu.sort_unstable();
            cu.dedup();
            let pos = |t: usize| cu.binary_search(&t).unwrap();
            // magnitudes y capa de entrada, de a 96 cuadros
            e.resize(cu.len() * 512, 0.0);
            zm.resize(cu.len() * 2 * KS, 0.0); // para la mascara: [cuadro][re 744 | im 744]
            for (g, lote) in cu.chunks(L).enumerate() {
                self.stft::<V>(&x, lote, |i, r, m| {
                    let t = g * L + i;
                    for (y, &k) in mag[i * nv..(i + 1) * nv].iter_mut().zip(&self.vivas) { *y = (r[k] * r[k] + m[k] * m[k]).sqrt(); }
                    zm[t * 2 * KS..t * 2 * KS + KS].copy_from_slice(&r[..KS]);
                    zm[t * 2 * KS + KS..(t + 1) * 2 * KS].copy_from_slice(&m[..KS]);
                });
                let m = lote.len();
                let y = &mut e[g * L * 512..(g * L + m) * 512];
                self.ent.run::<V>(&mag, nv, m, y, 512);
                let mut i = 0;
                while i < y.len() { tanh(V::ld(y.as_ptr().add(i))).st(y.as_mut_ptr().add(i)); i += V::W; }
            }
            // de lo que ya se uso de la cancion, lo que no va a pedir el grupo que sigue
            let sigue = tz.get((ng + 1) * LOTE).map_or(n, |&(a, _)| (a.saturating_sub(TRASLAPE) * HOP).saturating_sub(N4));
            if sigue > soltado { crate::uso::suelta(&mut x[soltado..sigue]); soltado = sigue; }
            let largos: Vec<usize> = ctx.iter().map(|&(a, b)| b - a).collect();
            // los cuadros de cada trozo van seguidos en `cu`; la ultima capa, solo lo que se usa
            let fila: Vec<usize> = ctx.iter().map(|&(a, _)| pos(a)).collect();
            let todo: Vec<(usize, usize)> = largos.iter().map(|&l| (0, l)).collect();
            let sirve: Vec<(usize, usize)> = grupo.iter().zip(&ctx).map(|(&(a, b), &(c, _))| (a - c, b - c)).collect();
            self.r[0].corre_juntas::<V>(&e, cu.len(), &fila, &largos, &mut a0, &mut y);
            for (i, bi) in self.r[1..].iter().enumerate() { bi.corre::<V>(&y, &largos, if i == 1 { &sirve } else { &todo }, &mut o); std::mem::swap(&mut y, &mut o); }
            // salida, solo de lo que se queda de cada trozo
            let mut ini = 0;
            for (s, &(a, b)) in grupo.iter().enumerate() {
                let mut p = a;
                while p < b {
                    let m = L.min(b - p);
                    for i in 0..m {
                        let re_ = pos(p + i);
                        let ry = ini + (p + i - ctx[s].0);
                        ey[i * 1024..i * 1024 + 512].copy_from_slice(&e[re_ * 512..(re_ + 1) * 512]);
                        ey[i * 1024 + 512..(i + 1) * 1024].copy_from_slice(&y[ry * 512..(ry + 1) * 512]);
                    }
                    self.med.run(&ey, 1024, m, &mut md, nm);
                    relu(&mut md);
                    self.sal.run(&md, nm, m, &mut k, 2 * KS);
                    relu(&mut k);
                    let w = V::W;
                    let mut i = 0;
                    while i < m {
                        let c = w.min(m - i);
                        for l in 0..c {
                            let t = pos(p + i + l);
                            for j in 0..KS {
                                let (k0, k1) = (k[(i + l) * 2 * KS + j], k[(i + l) * 2 * KS + KS + j]);
                                // las dos mascaras (una por lado) sobre el mismo sonido, y la media
                                let g = (k0 + k1) * 0.5;
                                fr[j * w + l] = zm[t * 2 * KS + j] * g;
                                fi[j * w + l] = zm[t * 2 * KS + KS + j] * g;
                            }
                        }
                        for j in 0..1025 { if j < KS { yr[j] = V::ld(fr.as_ptr().add(j * w)); yi[j] = V::ld(fi.as_ptr().add(j * w)); } else { yr[j] = z; yi[j] = z; } }
                        self.ifft.inversa(&yr, &yi, &mut re, &mut im, &mut q);
                        let mut v = [0f32; 8];
                        for j in 0..2048 {
                            q[j].st(v.as_mut_ptr());
                            for l in 0..c { sal[(p + i + l) * 512 + j] += v[l] * 0.5 * w2[j]; }
                        }
                        i += c;
                    }
                    p += m;
                }
                ini += largos[s];
            }
        }
        // normaliza la suma traslapada
        // (dentro, la suma de ventanas se repite cada 512: solo se calcula en las orillas y una vez en medio)
        let suma = |i: usize| { let mut s = 0f32; for t in (i / 512).saturating_sub(3)..=(i / 512).min(tt - 1) { let j = i - t * 512; if j < 2048 { s += w2[j] * w2[j]; } } s.max(1e-4) };
        let medio: Vec<f32> = (0..512).map(|j| suma(1536 + j)).collect();
        for i in 0..n / 2 { let q = 1024 + i; sal[i] = sal[q] / if q >= 1536 && q < tt * 512 { medio[q % 512] } else { suma(q) }; }
        sal.truncate(n / 2);
        sal.shrink_to_fit();
        sal
    }
}

// ---------------- la red de los sonidos ----------------
/// cuadros de salida por trozo (192 de mel)
const C: usize = 64;
/// que trozos de `corre` se calculan para una voz de `n` muestras
pub fn trozos_letra(n: usize, quiere: impl Fn(usize) -> bool) -> Vec<bool> {
    let t3 = (n / 256 + 1) / 3;
    (0..t3).step_by(C).map(|a| (a..(a + C).min(t3)).any(&quiere)).collect()
}
const F: usize = 128;
const FF: usize = F + 2;
const CH: usize = 32;
const K8: usize = 186;
pub struct Letra { mel: Mat, c0: Mat, wi: Vec<Wino>, n: Vec<(Vec<f32>, Vec<f32>)>, fc: Mat16, l1: Bi, l2: (Mat16, Mat16), l3: (Mat16, Mat16), out: Mat16, fft: Fft, w: Vec<f32> }
impl Letra {
    pub fn new<V: Vx>(p: &Pesos) -> Letra {
        let paso = |n: &str| {
            let m = |d: &str| Mat16::nueva(p.crudos(&format!("{n}.{d}.wx")), 3 * H, 2 * H, &p.lee(&format!("{n}.{d}.b")), None, None);
            (m("ida"), m("vuelta"))
        };
        let mel = p.lee("mel"); // 128 x 257
        Letra { mel: Mat::new::<V>(&mel, F, 257, K8, &[]), c0: Mat::new::<V>(&p.lee("c0.w"), CH, 9, 9, &p.lee("c0.b")), wi: ["c1", "c2"].iter().map(|n| Wino::new::<V>(&p.lee(&format!("{n}.w")), &p.lee(&format!("{n}.b")))).collect(),
                n: ["n1", "n2"].iter().map(|n| (p.lee(&format!("{n}.w")), p.lee(&format!("{n}.b")))).collect(),
                fc: mat(p, "fc", 256, 2048, None, None).cada(64), l1: Bi::new(p, "l1", 256), l2: paso("l2"), l3: paso("l3"), out: mat(p, "out", 72, 512, None, None),
                fft: Fft::new(512), w: hann(512) }
    }
    unsafe fn mel<V: Vx>(&self, v: &[f32]) -> (Vec<f32>, usize) {
        let n = v.len();
        let t = n / 256 + 1;
        let w = V::W;
        let z = V::set(0.0);
        let (mut b, mut re, mut im, mut xr, mut xi) = (vec![z; 512], vec![z; 256], vec![z; 256], vec![z; 257], vec![z; 257]);
        let mut m = vec![0f32; t * F];
        let mut tmp = vec![0f32; 512 * w];
        let mut pw = vec![0f32; K8 * w];
        let mut pot = vec![0f32; w * K8];
        let mut sal = vec![0f32; w * F];
        for a in (0..t).step_by(w) {
            let c = w.min(t - a);
            for l in 0..w {
                let q = (a + l).min(t - 1);
                for i in 0..512 { tmp[i * w + l] = v[espejo((q * 256 + i) as isize - 256, n)] * self.w[i]; }
            }
            for i in 0..512 { b[i] = V::ld(tmp.as_ptr().add(i * w)); }
            self.fft.directa(&b, &mut re, &mut im, &mut xr, &mut xi);
            for k in 0..K8 { xr[k].mul(xr[k]).fma(xi[k], xi[k]).st(pw.as_mut_ptr().add(k * w)); }
            for l in 0..c { for k in 0..K8 { pot[l * K8 + k] = pw[k * w + l]; } }
            self.mel.run::<V>(&pot, K8, c, &mut sal, F);
            m[a * F..(a + c) * F].copy_from_slice(&sal[..c * F]);
        }
        (m, t)
    }
    /// un cuadro de la primera convolucion (y su relu): x, los tres cuadros de 130 frecuencias (con un cero antes y uno despues) -> 130 x 32
    unsafe fn conv<V: Vx>(&self, c: [*const f32; 3], o: *mut f32) {
        let m = &self.c0;
        assert!(m.np == CH);
        let mut b = [c[0]; 9];
        for i in 0..3 { for j in 0..3 { b[i * 3 + j] = c[j].add(i); } }
        m.nueve::<V>(&b, 1, F, o.add(CH));
        relu(std::slice::from_raw_parts_mut(o.add(CH), F * CH));
    }
    /// un cuadro de 130 x 32
    unsafe fn norma<V: Vx>(&self, t: *mut f32, n: usize) {
        let (w, b) = &self.n[n];
        let mut c = 0;
        while c < CH {
            let p = t.add(CH + c);
            let mut m = V::set(0.0);
            for f in 0..F { m = m.add(V::ld(p.add(f * CH))); }
            m = m.mul(V::set(1.0 / F as f32));
            let mut v = V::set(0.0);
            for f in 0..F { let d = V::ld(p.add(f * CH)).sub(m); v = v.fma(d, d); }
            let inv = V::set(1.0).div(v.mul(V::set(1.0 / F as f32)).add(V::set(1e-5)).sqrt());
            for f in 0..F {
                let y = V::set(b[f]).fma(V::ld(p.add(f * CH)).sub(m).mul(inv), V::set(w[f]));
                gelu(y).st(p.add(f * CH));
            }
            c += V::W;
        }
    }
    /// entra: tiempo x 128 (mel). sale, para fc, cada cuadro de 3 a partir de `t0`: 32 x 64 (q.len() / 2048 cuadros).
    /// Los cuadros van pasando por las tres convoluciones de a cuatro, en ruedas de pocos: lo de en medio cabe en la L2 (antes, 13 MB por la RAM).
    unsafe fn frente<V: Vx>(&self, m: &[f32], t: usize, t0: usize, q: &mut [f32], g: &mut Obra, z: &mut Ruedas) {
        let mut x = vec![0f32; t * FF];
        for q in 0..t { x[q * FF + 1..q * FF + 1 + F].copy_from_slice(&m[q * F..(q + 1) * F]); }
        let cero = [0f32; FF * CH];
        let (a, y, o1, o2) = (z.a.as_mut_ptr(), z.y.as_mut_ptr(), z.o1.as_mut_ptr(), z.o2.as_mut_ptr());
        // el cuadro k (contado desde uno antes) en una rueda de n
        let en = |p: *mut f32, n: usize, k: usize| p.add(k % n * FF * CH);
        let ve = |p: *mut f32, n: usize, k: usize| if k < 1 || k > t { cero.as_ptr() } else { en(p, n, k - 1) as *const f32 };
        let (mut ha, mut h1, mut hj) = (0, 0, 0);
        for q0 in (0..t).step_by(4) {
            while h1 < (q0 + 8).min(t) {
                while ha < (h1 + 5).min(t) {
                    let c = |j: usize| if ha + j < 1 || ha + j > t { cero.as_ptr() } else { x.as_ptr().add((ha + j - 1) * FF) };
                    let (pa, py) = (en(a, 9, ha), en(y, 6, ha));
                    self.conv::<V>([c(0), c(1), c(2)], pa);
                    std::ptr::copy_nonoverlapping(pa, py, FF * CH);
                    self.norma::<V>(py, 0);
                    ha += 1;
                }
                let n = 4.min(t - h1);
                let s = [0, 1, 2, 3].map(|h| en(o1, 9, h1 + h));
                self.wi[0].ficha::<V>(&[0, 1, 2, 3, 4, 5].map(|j| ve(y, 6, h1 + j)), &s, n, g);
                for p in &s[..n] { self.norma::<V>(*p, 1); }
                h1 += 4;
            }
            let n = 4.min(t - q0);
            let s = [0, 1, 2, 3].map(|h| en(o2, 6, q0 + h));
            self.wi[1].ficha::<V>(&[0, 1, 2, 3, 4, 5].map(|j| ve(o1, 9, q0 + j)), &s, n, g);
            for h in 0..n {
                let (p, pa) = (s[h].add(CH), en(a, 9, q0 + h).add(CH));
                let mut i = 0;
                while i < F * CH { V::ld(p.add(i)).add(V::ld(pa.add(i))).st(p.add(i)); i += V::W; }
            }
            while (hj + 1) * 2048 <= q.len() && t0 + hj * 3 + 3 <= q0 + n {
                junta::<V>([0, 1, 2].map(|h| en(o2, 6, t0 + hj * 3 + h) as *const f32), &mut q[hj * 2048..(hj + 1) * 2048]);
                hj += 1;
            }
        }
        assert!(hj * 2048 == q.len());
    }
    /// v: voz mono 22050; `quiere(t3)` -> si hay que calcular ese cuadro (si no, se pone el del silencio). Sale log prob: T3 x 72
    pub unsafe fn corre<V: Vx>(&self, v: &[f32], quiere: impl Fn(usize) -> bool) -> (Vec<f32>, usize) {
        let (m, t) = self.mel::<V>(v);
        let t3 = t / 3;
        let mut f = vec![0f32; t3 * 256];
        let (mut g, mut ru) = (Obra::nueva(), Ruedas::nuevas());
        let callado = {
            let mut q = vec![0f32; 2048];
            self.frente::<V>(&[0f32; 3 * F], 3, 0, &mut q, &mut g, &mut ru);
            let mut s = vec![0f32; 256];
            self.fc.run(&q, 2048, 1, &mut s, 256);
            s
        };
        let mut q = vec![0f32; C * 2048];
        let mut a = 0;
        while a < t3 {
            let b = (a + C).min(t3);
            if !(a..b).any(&quiere) {
                for r in a..b { f[r * 256..(r + 1) * 256].copy_from_slice(&callado); }
            } else {
                let i = (a * 3).saturating_sub(3);
                let z = (b * 3 + 3).min(t);
                let q = &mut q[..(b - a) * 2048];
                self.frente::<V>(&m[i * F..z * F], z - i, a * 3 - i, q, &mut g, &mut ru);
                self.fc.run(q, 2048, b - a, &mut f[a * 256..b * 256], 256);
            }
            a = b;
        }
        drop((m, q, g, ru));
        let mut r = Vec::new();
        self.l1.corre::<V>(&f, &[t3], &[(0, t3)], &mut r);
        drop(f);
        let paso = |m: &(Mat16, Mat16), x: &[f32]| {
            let mut o = vec![0f32; t3 * 2 * H];
            let mut z = vec![0f32; 64 * 3 * H];
            for (d, mm) in [&m.0, &m.1].iter().enumerate() {
                for a in (0..t3).step_by(64) {
                    let n = 64.min(t3 - a);
                    mm.run(&x[a * 512..], 512, n, &mut z, 3 * H);
                    for q in 0..n {
                        let zz = &z[q * 3 * H..(q + 1) * 3 * H];
                        let mut k = 0;
                        while k < H {
                            let i = sig(V::ld(zz.as_ptr().add(k)));
                            let g = tanh(V::ld(zz.as_ptr().add(H + k)));
                            let s = sig(V::ld(zz.as_ptr().add(2 * H + k)));
                            s.mul(tanh(i.mul(g))).st(o.as_mut_ptr().add((a + q) * 2 * H + d * H + k));
                            k += V::W;
                        }
                    }
                }
            }
            o
        };
        let r2 = paso(&self.l2, &r);
        drop(r);
        let r3 = paso(&self.l3, &r2);
        drop(r2);
        let np = self.out.np;
        let mut z = vec![0f32; t3 * np];
        self.out.run(&r3, 512, t3, &mut z, np);
        let mut lp = vec![0f32; t3 * 72];
        for q in 0..t3 {
            let l = &z[q * np..q * np + 72];
            let mx = l.iter().fold(f32::MIN, |a, &b| a.max(b));
            let s = mx + l.iter().map(|&x| (x - mx).exp()).sum::<f32>().ln();
            for k in 0..72 { lp[q * 72 + k] = l[k] - s; }
        }
        (lp, t3)
    }
}
/// maximo 2 (frecuencia) x 3 (tiempo) y acomodo canal*64+frecuencia
unsafe fn junta<V: Vx>(y: [*const f32; 3], q: &mut [f32]) {
    assert!(q.len() == CH * 64);
    let mut v = [0f32; CH];
    for f in 0..64 {
        let mut c = 0;
        while c < CH {
            let mut m = V::set(f32::MIN);
            for p in y { let p = p.add((1 + 2 * f) * CH + c); m = m.max(V::ld(p)).max(V::ld(p.add(CH))); }
            m.st(v.as_mut_ptr().add(c));
            c += V::W;
        }
        for c in 0..CH { q[c * 64 + f] = v[c]; }
    }
}
/// los cuadros que hacen falta a la vez de cada capa del frente (su primer y su ultimo renglon se quedan siempre en ceros)
struct Ruedas { a: Vec<f32>, y: Vec<f32>, o1: Vec<f32>, o2: Vec<f32> }
impl Ruedas { fn nuevas() -> Ruedas { let v = |n: usize| vec![0f32; n * FF * CH]; Ruedas { a: v(9), y: v(6), o1: v(9), o2: v(6) } } }
