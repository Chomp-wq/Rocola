// Las dos redes, iguales paso por paso a las de referencia (Open-Unmix y la de Queen Mary, en PyTorch)
use crate::fft::Fft;
use crate::gemm::Mat;
use crate::pesos::Pesos;
use crate::vx::*;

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
pub struct Lstm { wx: Mat, wh: Mat }
impl Lstm {
    pub fn new<V: Vx>(p: &Pesos, n: &str, ent: usize) -> Lstm {
        let b = p.lee(&format!("{n}.b"));
        Lstm {
            wx: Mat::new::<V>(&p.lee(&format!("{n}.wx")), 4 * H, ent, ent, &b),
            wh: Mat::new::<V>(&p.lee(&format!("{n}.wh")), 4 * H, H, H, &[]),
        }
    }
    /// varias secuencias a la vez: filas de x = secuencias seguidas de largos `l`. Sale en o[fila*512 + col..]
    pub unsafe fn corre<V: Vx>(&self, x: &[f32], l: &[usize], vuelta: bool, o: &mut [f32], col: usize) {
        let filas: usize = l.iter().sum();
        let ent = self.wx.k;
        let mut a = vec![0f32; filas * 4 * H];
        self.wx.run::<V>(x, ent, filas, &mut a, 4 * H);
        let mut ini = vec![0usize; l.len()];
        for s in 1..l.len() { ini[s] = ini[s - 1] + l[s - 1]; }
        let ns = l.len();
        let (mut h, mut c) = (vec![0f32; ns * H], vec![0f32; ns * H]);
        let (mut hh, mut z) = (vec![0f32; ns * H], vec![0f32; ns * 4 * H]);
        let max = *l.iter().max().unwrap_or(&0);
        let mut act = Vec::with_capacity(ns);
        for t in 0..max {
            act.clear();
            for s in 0..ns { if t < l[s] { act.push(s); } }
            crate::uso::respira();
            for (i, &s) in act.iter().enumerate() {
                let fila = ini[s] + if vuelta { l[s] - 1 - t } else { t };
                hh[i * H..(i + 1) * H].copy_from_slice(&h[s * H..(s + 1) * H]);
                z[i * 4 * H..(i + 1) * 4 * H].copy_from_slice(&a[fila * 4 * H..(fila + 1) * 4 * H]);
            }
            self.wh.acc::<V>(&hh, H, act.len(), &mut z, 4 * H);
            for (i, &s) in act.iter().enumerate() {
                let fila = ini[s] + if vuelta { l[s] - 1 - t } else { t };
                celda::<V>(&z[i * 4 * H..(i + 1) * 4 * H], &mut h[s * H..(s + 1) * H], &mut c[s * H..(s + 1) * H]);
                o[fila * 2 * H + col..fila * 2 * H + col + H].copy_from_slice(&h[s * H..(s + 1) * H]);
            }
        }
    }
}
pub struct Bi { ida: Lstm, vuelta: Lstm }
impl Bi {
    pub fn new<V: Vx>(p: &Pesos, n: &str, ent: usize) -> Bi { Bi { ida: Lstm::new::<V>(p, &format!("{n}.ida"), ent), vuelta: Lstm::new::<V>(p, &format!("{n}.vuelta"), ent) } }
    pub unsafe fn corre<V: Vx>(&self, x: &[f32], l: &[usize]) -> Vec<f32> {
        let filas: usize = l.iter().sum();
        let mut o = vec![0f32; filas * 2 * H];
        self.ida.corre::<V>(x, l, false, &mut o, 0);
        self.vuelta.corre::<V>(x, l, true, &mut o, H);
        o
    }
}
fn mat<V: Vx>(p: &Pesos, n: &str, sal: usize, ent: usize, usa: usize) -> Mat { Mat::new::<V>(&p.lee(&format!("{n}.w")), sal, ent, usa, &p.lee(&format!("{n}.b"))) }
#[inline(always)]
unsafe fn relu(x: &mut [f32]) { for v in x { *v = v.max(0.0); } }

// ---------------- la voz (Open-Unmix) ----------------
const N4: usize = 4096;
pub const HOP: usize = 1024;
const BU: usize = 1487; // casillas que entran
const KS: usize = 744; // casillas que salen
pub struct Voz { ent: Mat, r: Vec<Bi>, med: Mat, sal: Mat, fft: Fft, ifft: Fft, w: Vec<f32> }
/// cuadros de cada trozo, traslape a cada lado y trozos que se calculan juntos
const TROZO: usize = 384;
const TRASLAPE: usize = 96;
const LOTE: usize = 4;
impl Voz {
    pub fn new<V: Vx>(p: &Pesos) -> Voz {
        Voz { ent: mat::<V>(p, "ent", 512, 2 * BU, 2 * BU), r: (0..3).map(|l| Bi::new::<V>(p, &format!("r{l}"), 512)).collect(),
              med: mat::<V>(p, "med", 512, 1024, 1024), sal: mat::<V>(p, "sal", 2 * KS, 512, 512), fft: Fft::new(N4), ifft: Fft::new(2048), w: hann(N4) }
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
    pub unsafe fn voz<V: Vx>(&self, x: &[f32], quiere: &[bool]) -> Vec<f32> {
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
        for grupo in tz.chunks(LOTE) {
            let ctx: Vec<(usize, usize)> = grupo.iter().map(|&(a, b)| (a.saturating_sub(TRASLAPE), (b + TRASLAPE).min(tt))).collect();
            let mut cu: Vec<usize> = ctx.iter().flat_map(|&(a, b)| a..b).collect();
            cu.sort_unstable();
            cu.dedup();
            let pos = |t: usize| cu.binary_search(&t).unwrap();
            // magnitudes y capa de entrada, de a 96 cuadros
            let mut e = vec![0f32; cu.len() * 512];
            let mut zm = vec![0f32; cu.len() * 2 * KS]; // para la mascara: [cuadro][re 744 | im 744]
            const L: usize = 96;
            let mut mag = vec![0f32; L * 2 * BU];
            for (g, lote) in cu.chunks(L).enumerate() {
                self.stft::<V>(x, lote, |i, r, m| {
                    let t = g * L + i;
                    for k in 0..BU {
                        let v = (r[k] * r[k] + m[k] * m[k]).sqrt();
                        mag[i * 2 * BU + k] = v;
                        mag[i * 2 * BU + BU + k] = v;
                    }
                    zm[t * 2 * KS..t * 2 * KS + KS].copy_from_slice(&r[..KS]);
                    zm[t * 2 * KS + KS..(t + 1) * 2 * KS].copy_from_slice(&m[..KS]);
                });
                let m = lote.len();
                let y = &mut e[g * L * 512..(g * L + m) * 512];
                self.ent.run::<V>(&mag, 2 * BU, m, y, 512);
                let mut i = 0;
                while i < y.len() { tanh(V::ld(y.as_ptr().add(i))).st(y.as_mut_ptr().add(i)); i += V::W; }
            }
            drop(mag);
            let largos: Vec<usize> = ctx.iter().map(|&(a, b)| b - a).collect();
            let filas: usize = largos.iter().sum();
            let mut y = Vec::with_capacity(filas * 512);
            for &(a, b) in &ctx { let p = pos(a); y.extend_from_slice(&e[p * 512..(p + b - a) * 512]); }
            for bi in &self.r { y = bi.corre::<V>(&y, &largos); }
            // salida, solo de lo que se queda de cada trozo
            let mut ini = 0;
            for (s, &(a, b)) in grupo.iter().enumerate() {
                let mut p = a;
                while p < b {
                    let m = L.min(b - p);
                    let mut ey = vec![0f32; m * 1024];
                    for i in 0..m {
                        let re_ = pos(p + i);
                        let ry = ini + (p + i - ctx[s].0);
                        ey[i * 1024..i * 1024 + 512].copy_from_slice(&e[re_ * 512..(re_ + 1) * 512]);
                        ey[i * 1024 + 512..(i + 1) * 1024].copy_from_slice(&y[ry * 512..(ry + 1) * 512]);
                    }
                    let mut md = vec![0f32; m * 512];
                    self.med.run::<V>(&ey, 1024, m, &mut md, 512);
                    relu(&mut md);
                    let mut k = vec![0f32; m * 2 * KS];
                    self.sal.run::<V>(&md, 512, m, &mut k, 2 * KS);
                    relu(&mut k);
                    let w = V::W;
                    let mut i = 0;
                    while i < m {
                        let c = w.min(m - i);
                        let mut fr = vec![0f32; KS * w];
                        let mut fi = vec![0f32; KS * w];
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
        let mut nr = vec![0f32; tt * 512 + 2048];
        for t in 0..tt { for j in 0..2048 { nr[t * 512 + j] += w2[j] * w2[j]; } }
        for i in 0..n / 2 { sal[i] = sal[1024 + i] / nr[1024 + i].max(1e-4); }
        drop(nr);
        sal.truncate(n / 2);
        sal.shrink_to_fit();
        sal
    }
}

// ---------------- la red de los sonidos ----------------
const F: usize = 128;
const CH: usize = 32;
const K8: usize = 186;
pub struct Letra { mel: Mat, c: Vec<Mat>, n: Vec<(Vec<f32>, Vec<f32>)>, fc: Mat, l1: Bi, l2: (Mat, Mat), l3: (Mat, Mat), out: Mat, fft: Fft, w: Vec<f32> }
impl Letra {
    pub fn new<V: Vx>(p: &Pesos) -> Letra {
        let conv = |n: &str, cin: usize| {
            let w = p.lee(&format!("{n}.w")); // sal x ent x frecuencia x tiempo
            let mut q = vec![0f32; CH * 9 * cin];
            for o in 0..CH { for c in 0..cin { for i in 0..3 { for j in 0..3 { q[o * 9 * cin + (i * 3 + j) * cin + c] = w[((o * cin + c) * 3 + i) * 3 + j]; } } } }
            Mat::new::<V>(&q, CH, 9 * cin, 9 * cin, &p.lee(&format!("{n}.b")))
        };
        let paso = |n: &str| {
            let m = |d: &str| Mat::new::<V>(&p.lee(&format!("{n}.{d}.wx")), 3 * H, 2 * H, 2 * H, &p.lee(&format!("{n}.{d}.b")));
            (m("ida"), m("vuelta"))
        };
        let mel = p.lee("mel"); // 128 x 257
        Letra { mel: Mat::new::<V>(&mel, F, 257, K8, &[]), c: vec![conv("c0", 1), conv("c1", CH), conv("c2", CH)],
                n: ["n1", "n2"].iter().map(|n| (p.lee(&format!("{n}.w")), p.lee(&format!("{n}.b")))).collect(),
                fc: mat::<V>(p, "fc", 256, 2048, 2048), l1: Bi::new::<V>(p, "l1", 256), l2: paso("l2"), l3: paso("l3"), out: mat::<V>(p, "out", 72, 512, 512),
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
    /// x: tiempo x 128 x cin -> tiempo x 128 x 32
    unsafe fn conv<V: Vx>(&self, m: &Mat, x: &[f32], t: usize, cin: usize) -> Vec<f32> {
        const B: usize = 8;
        let k = 9 * cin;
        let mut o = vec![0f32; t * F * CH];
        let np = m.np;
        let mut col = vec![0f32; B * F * k];
        let mut y = vec![0f32; B * F * np];
        for a in (0..t).step_by(B) {
            let b = B.min(t - a);
            for q in 0..b {
                for f in 0..F {
                    let d = &mut col[(q * F + f) * k..(q * F + f + 1) * k];
                    for i in 0..3 {
                        for j in 0..3 {
                            let dd = &mut d[(i * 3 + j) * cin..(i * 3 + j + 1) * cin];
                            let (ff, tq) = (f as isize + i as isize - 1, (a + q) as isize + j as isize - 1);
                            if ff < 0 || ff >= F as isize || tq < 0 || tq >= t as isize { dd.fill(0.0); }
                            else { let s = (tq as usize * F + ff as usize) * cin; dd.copy_from_slice(&x[s..s + cin]); }
                        }
                    }
                }
            }
            m.run::<V>(&col, k, b * F, &mut y, np);
            for r in 0..b * F { o[(a * F + r) * CH..(a * F + r + 1) * CH].copy_from_slice(&y[r * np..r * np + CH]); }
        }
        o
    }
    unsafe fn norma<V: Vx>(&self, x: &mut [f32], n: usize) {
        let (w, b) = &self.n[n];
        for t in x.chunks_mut(F * CH) {
            let mut c = 0;
            while c < CH {
                let p = t.as_mut_ptr().add(c);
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
    }
    /// entra: tiempo x 128 (mel). sale: cuadros de 3 x (64*32) para fc
    unsafe fn frente<V: Vx>(&self, m: &[f32], t: usize) -> Vec<f32> {
        let mut a = self.conv::<V>(&self.c[0], m, t, 1);
        relu(&mut a);
        let mut y = a.clone();
        self.norma::<V>(&mut y, 0);
        let mut y = self.conv::<V>(&self.c[1], &y, t, CH);
        self.norma::<V>(&mut y, 1);
        let mut y = self.conv::<V>(&self.c[2], &y, t, CH);
        for (u, v) in y.iter_mut().zip(&a) { *u += *v; }
        y
    }
    /// v: voz mono 22050; `quiere(t3)` -> si hay que calcular ese cuadro (si no, se pone el del silencio). Sale log prob: T3 x 72
    pub unsafe fn corre<V: Vx>(&self, v: &[f32], quiere: impl Fn(usize) -> bool) -> (Vec<f32>, usize) {
        let (m, t) = self.mel::<V>(v);
        let t3 = t / 3;
        let mut f = vec![0f32; t3 * 256];
        let callado = {
            let y = self.frente::<V>(&vec![0f32; 3 * F], 3);
            let mut q = vec![0f32; 2048];
            junta(&y, 0, &mut q);
            let mut s = vec![0f32; 256];
            self.fc.run::<V>(&q, 2048, 1, &mut s, 256);
            s
        };
        const C: usize = 64; // cuadros de salida por trozo (192 de mel)
        let mut a = 0;
        while a < t3 {
            let b = (a + C).min(t3);
            if !(a..b).any(&quiere) {
                for r in a..b { f[r * 256..(r + 1) * 256].copy_from_slice(&callado); }
            } else {
                let i = (a * 3).saturating_sub(6);
                let z = (b * 3 + 6).min(t);
                let y = self.frente::<V>(&m[i * F..z * F], z - i);
                let mut q = vec![0f32; (b - a) * 2048];
                for r in a..b { junta(&y, r * 3 - i, &mut q[(r - a) * 2048..(r - a + 1) * 2048]); }
                self.fc.run::<V>(&q, 2048, b - a, &mut f[a * 256..b * 256], 256);
            }
            a = b;
        }
        let r = self.l1.corre::<V>(&f, &[t3]);
        let paso = |m: &(Mat, Mat), x: &[f32]| {
            let mut o = vec![0f32; t3 * 2 * H];
            let mut z = vec![0f32; 64 * 3 * H];
            for (d, mm) in [&m.0, &m.1].iter().enumerate() {
                for a in (0..t3).step_by(64) {
                    let n = 64.min(t3 - a);
                    mm.run::<V>(&x[a * 512..], 512, n, &mut z, 3 * H);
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
        let r3 = paso(&self.l3, &r2);
        let np = self.out.np;
        let mut z = vec![0f32; t3 * np];
        self.out.run::<V>(&r3, 512, t3, &mut z, np);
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
fn junta(y: &[f32], t0: usize, q: &mut [f32]) {
    for f in 0..64 {
        for c in 0..CH {
            let mut m = f32::MIN;
            for dt in 0..3 { for df in 0..2 { m = m.max(y[((t0 + dt) * F + 2 * f + df) * CH + c]); } }
            q[c * 64 + f] = m;
        }
    }
}
