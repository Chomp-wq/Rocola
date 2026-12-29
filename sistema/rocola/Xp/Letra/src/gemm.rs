// Y = A W + b.  A: m filas (cuadros) x k; W guardada en tiras de NR salidas; 6 filas x 2 vectores por vuelta.
use crate::vx::Vx;
pub const MR: usize = 6;
pub struct Mat { pub k: usize, pub np: usize, nr: usize, w: Vec<f32>, b: Vec<f32> }
impl Mat {
    /// w: n x k por filas (salida x entrada). Solo se usan las primeras `usa` entradas.
    pub fn new<V: Vx>(w: &[f32], n: usize, k: usize, usa: usize, b: &[f32]) -> Mat {
        let nr = 2 * V::W;
        let np = (n + nr - 1) / nr * nr;
        let mut p = vec![0f32; np * usa];
        for o in 0..n {
            for i in 0..usa { p[(o / nr) * usa * nr + i * nr + o % nr] = w[o * k + i]; }
        }
        let mut bb = vec![0f32; np];
        bb[..b.len()].copy_from_slice(b);
        Mat { k: usa, np, nr, w: p, b: bb }
    }
    /// y: m x ldy con ldy >= np. a: filas separadas por lda (>= k)
    pub unsafe fn run<V: Vx>(&self, a: &[f32], lda: usize, m: usize, y: &mut [f32], ldy: usize) {
        assert!(m == 0 || a.len() >= (m - 1) * lda + self.k);
        let p = a.as_ptr();
        self.run_filas::<V>(|r| p.add(r * lda), m, y, ldy);
    }
    pub unsafe fn run_filas<V: Vx>(&self, fila: impl Fn(usize) -> *const f32, m: usize, y: &mut [f32], ldy: usize) {
        assert!(ldy >= self.np && y.len() >= m * ldy);
        for r in 0..m { y[r * ldy..r * ldy + self.np].copy_from_slice(&self.b); }
        self.acc::<V>(fila, m, y, ldy);
    }
    /// y += a W (sin sesgo); `fila(r)`: donde empieza la fila r de a
    pub unsafe fn acc<V: Vx>(&self, fila: impl Fn(usize) -> *const f32, m: usize, y: &mut [f32], ldy: usize) {
        assert!(ldy >= self.np && y.len() >= m * ldy);
        crate::uso::respira();
        let nr = self.nr;
        if m == 1 {
            // una sola fila: cuatro tiras a la vez (8 sumas en vuelo)
            let (a, mut p) = (fila(0), 0);
            while p + 4 <= self.np / nr { uno::<V, 4>(self.k, a, self.w.as_ptr().add(p * self.k * nr), self.k * nr, y.as_mut_ptr().add(p * nr)); p += 4; }
            while p < self.np / nr { uno::<V, 1>(self.k, a, self.w.as_ptr().add(p * self.k * nr), self.k * nr, y.as_mut_ptr().add(p * nr)); p += 1; }
        } else { EMPACA.with(|e| self.bloques::<V>(&fila, m, y, ldy, &mut e.borrow_mut())); }
    }
    unsafe fn bloques<V: Vx>(&self, fila: &impl Fn(usize) -> *const f32, m: usize, y: &mut [f32], ldy: usize, e: &mut Vec<f32>) {
        // la tira de pesos (KC x NR) y las 6 filas juntas caben en la L1 de 16 KB de Piledriver
        const KC: usize = 128;
        const MB: usize = 120;
        let nr = self.nr;
        if e.len() < KC * MB { e.resize(KC * MB, 0.0); }
        let mut k0 = 0;
        while k0 < self.k {
            let kc = KC.min(self.k - k0);
            let mut m0 = 0;
            while m0 < m {
                let mc = MB.min(m - m0);
                // las filas, entrelazadas de a 6: se leen seguidas (sueltas, a 2 KB una de otra, chocan en la L1 de 4 vias)
                let mut r = 0;
                while r < mc {
                    let n = MR.min(mc - r);
                    let d = e.as_mut_ptr().add(r * kc);
                    for q in 0..n { let s = fila(m0 + r + q).add(k0); for i in 0..kc { *d.add(i * n + q) = *s.add(i); } }
                    r += MR;
                }
                for p in 0..self.np / nr {
                    if p % 32 == 31 { crate::uso::respira(); }
                    let wp = self.w.as_ptr().add(p * self.k * nr + k0 * nr);
                    let mut r = 0;
                    while r < mc {
                        let ap = e.as_ptr().add(r * kc);
                        let yp = y.as_mut_ptr().add((m0 + r) * ldy + p * nr);
                        match mc - r {
                            1 => micro::<V, 1>(kc, ap, wp, yp, ldy),
                            2 => micro::<V, 2>(kc, ap, wp, yp, ldy),
                            3 => micro::<V, 3>(kc, ap, wp, yp, ldy),
                            4 => micro::<V, 4>(kc, ap, wp, yp, ldy),
                            5 => micro::<V, 5>(kc, ap, wp, yp, ldy),
                            _ => micro::<V, 6>(kc, ap, wp, yp, ldy),
                        }
                        r += MR;
                    }
                }
                m0 += mc;
            }
            k0 += kc;
        }
    }
    /// Convolucion de 3x3 sin copiar la entrada: para `n` frecuencias seguidas, `b[s]` es donde empieza cada uno de los 9 pedazos de `cin`
    /// canales de la primera; las demas van seguidas (a `cin`).
    pub unsafe fn nueve<V: Vx>(&self, b: &[*const f32; 9], cin: usize, n: usize, y: *mut f32) {
        let nr = self.nr;
        for r in 0..n { std::ptr::copy_nonoverlapping(self.b.as_ptr(), y.add(r * self.np), self.np); }
        for p in 0..self.np / nr {
            let wp = self.w.as_ptr().add(p * self.k * nr);
            let mut r = 0;
            while r < n {
                let yp = y.add(r * self.np + p * nr);
                match n - r {
                    1 => micro9::<V, 1>(b, r * cin, cin, wp, yp, self.np),
                    2 => micro9::<V, 2>(b, r * cin, cin, wp, yp, self.np),
                    3 => micro9::<V, 3>(b, r * cin, cin, wp, yp, self.np),
                    4 => micro9::<V, 4>(b, r * cin, cin, wp, yp, self.np),
                    5 => micro9::<V, 5>(b, r * cin, cin, wp, yp, self.np),
                    _ => micro9::<V, 6>(b, r * cin, cin, wp, yp, self.np),
                }
                r += MR;
            }
        }
    }
}
thread_local! { static EMPACA: std::cell::RefCell<Vec<f32>> = const { std::cell::RefCell::new(Vec::new()) }; }
#[inline(always)]
pub unsafe fn micro<V: Vx, const R: usize>(kc: usize, a: *const f32, w: *const f32, y: *mut f32, ldy: usize) {
    let mut s0 = [V::set(0.0); R];
    let mut s1 = [V::set(0.0); R];
    for r in 0..R { s0[r] = V::ld(y.add(r * ldy)); s1[r] = V::ld(y.add(r * ldy + V::W)); }
    for i in 0..kc {
        let w0 = V::ld(w.add(i * 2 * V::W));
        let w1 = V::ld(w.add(i * 2 * V::W + V::W));
        for r in 0..R {
            let x = V::set(*a.add(i * R + r));
            s0[r] = s0[r].fma(x, w0);
            s1[r] = s1[r].fma(x, w1);
        }
    }
    for r in 0..R { s0[r].st(y.add(r * ldy)); s1[r].st(y.add(r * ldy + V::W)); }
}
#[inline(always)]
unsafe fn micro9<V: Vx, const R: usize>(b: &[*const f32; 9], de: usize, cin: usize, w: *const f32, y: *mut f32, ldy: usize) {
    let mut s0 = [V::set(0.0); R];
    let mut s1 = [V::set(0.0); R];
    for r in 0..R { s0[r] = V::ld(y.add(r * ldy)); s1[r] = V::ld(y.add(r * ldy + V::W)); }
    for g in 0..9 {
        let (a, w) = (b[g].add(de), w.add(g * cin * 2 * V::W));
        for i in 0..cin {
            let w0 = V::ld(w.add(i * 2 * V::W));
            let w1 = V::ld(w.add(i * 2 * V::W + V::W));
            for r in 0..R {
                let x = V::set(*a.add(r * cin + i));
                s0[r] = s0[r].fma(x, w0);
                s1[r] = s1[r].fma(x, w1);
            }
        }
    }
    for r in 0..R { s0[r].st(y.add(r * ldy)); s1[r].st(y.add(r * ldy + V::W)); }
}
#[inline(always)]
unsafe fn uno<V: Vx, const P: usize>(k: usize, a: *const f32, w: *const f32, salto: usize, y: *mut f32) {
    let mut s0 = [V::set(0.0); P];
    let mut s1 = [V::set(0.0); P];
    for p in 0..P { s0[p] = V::ld(y.add(p * 2 * V::W)); s1[p] = V::ld(y.add(p * 2 * V::W + V::W)); }
    for i in 0..k {
        let x = V::set(*a.add(i));
        for p in 0..P {
            let wp = w.add(p * salto + i * 2 * V::W);
            s0[p] = s0[p].fma(x, V::ld(wp));
            s1[p] = s1[p].fma(x, V::ld(wp.add(V::W)));
        }
    }
    for p in 0..P { s0[p].st(y.add(p * 2 * V::W)); s1[p].st(y.add(p * 2 * V::W + V::W)); }
}

/// Y += A W con los pesos en 8 bits (como vienen) y su escala al final: para las multiplicaciones de pocas filas (la memoria de las LSTM), en
/// que se recorre la matriz entera cada vez: en 32 bits es 1 MB, lo que mide TODA la L2 de Piledriver, y se leia de la RAM en cada paso.
pub struct Mat8 { k: usize, np: usize, nr: usize, w: Vec<i8>, e: Vec<f32> }
impl Mat8 {
    pub fn new<V: Vx>((w, e): (&[i8], Vec<f32>), n: usize, k: usize) -> Mat8 {
        let nr = 2 * V::W;
        assert!(n % nr == 0 && w.len() == n * k && e.len() == n);
        let mut p = vec![0i8; n * k];
        for o in 0..n { for i in 0..k { p[(o / nr) * k * nr + i * nr + o % nr] = w[o * k + i]; } }
        Mat8 { k, np: n, nr, w: p, e }
    }
    /// a: m filas seguidas de k
    pub unsafe fn acc<V: Vx>(&self, a: *const f32, m: usize, y: &mut [f32]) {
        assert!(y.len() >= m * self.np);
        crate::uso::respira();
        let (nr, k, np) = (self.nr, self.k, self.np);
        if m == 1 {
            let mut p = 0;
            while p + 4 <= np / nr { uno8::<V, 4>(k, a, self.w.as_ptr().add(p * k * nr), self.e.as_ptr().add(p * nr), y.as_mut_ptr().add(p * nr)); p += 4; }
            while p < np / nr { uno8::<V, 1>(k, a, self.w.as_ptr().add(p * k * nr), self.e.as_ptr().add(p * nr), y.as_mut_ptr().add(p * nr)); p += 1; }
        } else {
            let mut e = [0f32; MR * 512];
            assert!(k <= 512);
            let mut r = 0;
            while r < m {
                let n = MR.min(m - r);
                for q in 0..n { for i in 0..k { e[i * n + q] = *a.add((r + q) * k + i); } }
                for p in 0..np / nr {
                    let (w, s, yp) = (self.w.as_ptr().add(p * k * nr), self.e.as_ptr().add(p * nr), y.as_mut_ptr().add(r * np + p * nr));
                    match n {
                        1 => micro8::<V, 1>(k, e.as_ptr(), w, s, yp, np),
                        2 => micro8::<V, 2>(k, e.as_ptr(), w, s, yp, np),
                        3 => micro8::<V, 3>(k, e.as_ptr(), w, s, yp, np),
                        4 => micro8::<V, 4>(k, e.as_ptr(), w, s, yp, np),
                        5 => micro8::<V, 5>(k, e.as_ptr(), w, s, yp, np),
                        _ => micro8::<V, 6>(k, e.as_ptr(), w, s, yp, np),
                    }
                }
                r += n;
            }
        }
    }
}
#[inline(always)]
unsafe fn micro8<V: Vx, const R: usize>(kc: usize, a: *const f32, w: *const i8, e: *const f32, y: *mut f32, ldy: usize) {
    let mut s0 = [V::set(0.0); R];
    let mut s1 = [V::set(0.0); R];
    for i in 0..kc {
        let w0 = V::ld8(w.add(i * 2 * V::W));
        let w1 = V::ld8(w.add(i * 2 * V::W + V::W));
        for r in 0..R {
            let x = V::set(*a.add(i * R + r));
            s0[r] = s0[r].fma(x, w0);
            s1[r] = s1[r].fma(x, w1);
        }
    }
    let (e0, e1) = (V::ld(e), V::ld(e.add(V::W)));
    for r in 0..R { let q = y.add(r * ldy); V::ld(q).fma(s0[r], e0).st(q); V::ld(q.add(V::W)).fma(s1[r], e1).st(q.add(V::W)); }
}
#[inline(always)]
unsafe fn uno8<V: Vx, const P: usize>(k: usize, a: *const f32, w: *const i8, e: *const f32, y: *mut f32) {
    let mut s0 = [V::set(0.0); P];
    let mut s1 = [V::set(0.0); P];
    let nr = 2 * V::W;
    for i in 0..k {
        let x = V::set(*a.add(i));
        for p in 0..P {
            let wp = w.add(p * k * nr + i * nr);
            s0[p] = s0[p].fma(x, V::ld8(wp));
            s1[p] = s1[p].fma(x, V::ld8(wp.add(V::W)));
        }
    }
    for p in 0..P {
        let (q, e) = (y.add(p * nr), e.add(p * nr));
        V::ld(q).fma(s0[p], V::ld(e)).st(q);
        V::ld(q.add(V::W)).fma(s1[p], V::ld(e.add(V::W))).st(q.add(V::W));
    }
}
