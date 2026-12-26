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
        assert!(ldy >= self.np && y.len() >= m * ldy && (m == 0 || a.len() >= (m - 1) * lda + self.k));
        for r in 0..m { y[r * ldy..r * ldy + self.np].copy_from_slice(&self.b); }
        self.acc::<V>(a, lda, m, y, ldy);
    }
    /// y += a W (sin sesgo)
    pub unsafe fn acc<V: Vx>(&self, a: &[f32], lda: usize, m: usize, y: &mut [f32], ldy: usize) {
        const KC: usize = 240;
        const MB: usize = 240;
        crate::uso::respira();
        let nr = self.nr;
        if m == 1 {
            // una sola fila: cuatro tiras a la vez (8 sumas en vuelo)
            let mut p = 0;
            while p + 4 <= self.np / nr { uno::<V, 4>(self.k, a.as_ptr(), self.w.as_ptr().add(p * self.k * nr), self.k * nr, y.as_mut_ptr().add(p * nr)); p += 4; }
            while p < self.np / nr { uno::<V, 1>(self.k, a.as_ptr(), self.w.as_ptr().add(p * self.k * nr), self.k * nr, y.as_mut_ptr().add(p * nr)); p += 1; }
            return;
        }
        let mut k0 = 0;
        while k0 < self.k {
            let kc = KC.min(self.k - k0);
            let mut m0 = 0;
            while m0 < m {
                let mc = MB.min(m - m0);
                for p in 0..self.np / nr {
                    if p % 16 == 15 { crate::uso::respira(); }
                    let wp = self.w.as_ptr().add(p * self.k * nr + k0 * nr);
                    let mut r = 0;
                    while r < mc {
                        let ap = a.as_ptr().add((m0 + r) * lda + k0);
                        let yp = y.as_mut_ptr().add((m0 + r) * ldy + p * nr);
                        match mc - r {
                            1 => micro::<V, 1>(kc, ap, lda, wp, yp, ldy),
                            2 => micro::<V, 2>(kc, ap, lda, wp, yp, ldy),
                            3 => micro::<V, 3>(kc, ap, lda, wp, yp, ldy),
                            4 => micro::<V, 4>(kc, ap, lda, wp, yp, ldy),
                            5 => micro::<V, 5>(kc, ap, lda, wp, yp, ldy),
                            _ => micro::<V, 6>(kc, ap, lda, wp, yp, ldy),
                        }
                        r += MR;
                    }
                }
                m0 += mc;
            }
            k0 += kc;
        }
    }
}
#[inline(always)]
unsafe fn micro<V: Vx, const R: usize>(kc: usize, a: *const f32, lda: usize, w: *const f32, y: *mut f32, ldy: usize) {
    let mut s0 = [V::set(0.0); R];
    let mut s1 = [V::set(0.0); R];
    for r in 0..R { s0[r] = V::ld(y.add(r * ldy)); s1[r] = V::ld(y.add(r * ldy + V::W)); }
    for i in 0..kc {
        let w0 = V::ld(w.add(i * 2 * V::W));
        let w1 = V::ld(w.add(i * 2 * V::W + V::W));
        for r in 0..R {
            let x = V::set(*a.add(r * lda + i));
            s0[r] = s0[r].fma(x, w0);
            s1[r] = s1[r].fma(x, w1);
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
