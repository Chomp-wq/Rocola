// FFT real de N puntos, W cuadros a la vez (un cuadro por carril del vector).
use crate::vx::Vx;
pub struct Fft { pub n: usize, rev: Vec<usize>, tw: Vec<(f32, f32)>, tr: Vec<(f32, f32)> }
impl Fft {
    pub fn new(n: usize) -> Fft {
        let h = n / 2;
        let bits = h.trailing_zeros();
        let rev = (0..h).map(|i| (i as u32).reverse_bits() as usize >> (32 - bits)).collect();
        let ang = |j: usize, m: usize| { let a = -2.0 * std::f64::consts::PI * j as f64 / m as f64; (a.cos() as f32, a.sin() as f32) };
        let mut tw = Vec::new();
        let mut m = 2;
        while m <= h { for j in 0..m / 2 { tw.push(ang(j, m)); } m *= 2; }
        let tr = (0..h).map(|k| ang(k, n)).collect();
        Fft { n, rev, tw, tr }
    }
    #[inline(always)]
    unsafe fn complejo<V: Vx>(&self, re: &mut [V], im: &mut [V], inv: bool) {
        let h = self.n / 2;
        for i in 0..h { let j = self.rev[i]; if j > i { re.swap(i, j); im.swap(i, j); } }
        // las primeras vueltas, por pedazos de 256 (caben en la L1 de 16 KB del A4) y seguidas; las demas, sobre todo. Las mismas cuentas en otro orden
        let bl = h.min(256);
        for d in (0..h).step_by(bl) {
            let (mut m, mut base) = (2, 0);
            while m <= bl { self.vuelta(re, im, d, d + bl, m, base, inv); base += m / 2; m *= 2; }
        }
        let (mut m, mut base) = (2 * bl, bl - 1);
        while m <= h { self.vuelta(re, im, 0, h, m, base, inv); base += m / 2; m *= 2; }
    }
    #[inline(always)]
    unsafe fn vuelta<V: Vx>(&self, re: &mut [V], im: &mut [V], de: usize, a: usize, m: usize, base: usize, inv: bool) {
        let half = m / 2;
        assert!(a <= re.len() && a <= im.len() && base + half <= self.tw.len() && (a - de) % m == 0);
        let (re, im, tw) = (re.as_mut_ptr(), im.as_mut_ptr(), self.tw.as_ptr().add(base));
        for k0 in (de..a).step_by(m) {
            for j in 0..half {
                let (c, s) = *tw.add(j);
                let (c, s) = (V::set(c), V::set(if inv { -s } else { s }));
                let (k, l) = (k0 + j, k0 + j + half);
                let (rk, ik, rl, il) = (*re.add(k), *im.add(k), *re.add(l), *im.add(l));
                let tr = rl.mul(c).sub(il.mul(s));
                let ti = il.mul(c).fma(rl, s);
                *re.add(l) = rk.sub(tr); *im.add(l) = ik.sub(ti);
                *re.add(k) = rk.add(tr); *im.add(k) = ik.add(ti);
            }
        }
    }
    /// x: n vectores reales -> xr, xi con n/2+1 casillas. re, im: n/2 de trabajo
    #[inline(always)]
    pub unsafe fn directa<V: Vx>(&self, x: &[V], re: &mut [V], im: &mut [V], xr: &mut [V], xi: &mut [V]) {
        let h = self.n / 2;
        for i in 0..h { re[i] = x[2 * i]; im[i] = x[2 * i + 1]; }
        self.complejo(re, im, false);
        xr[0] = re[0].add(im[0]); xi[0] = V::set(0.0);
        xr[h] = re[0].sub(im[0]); xi[h] = V::set(0.0);
        let med = V::set(0.5);
        for k in 1..h {
            let (ar, ai, br, bi) = (re[k], im[k], re[h - k], im[h - k]);
            // pares = (Z[k]+conj Z[h-k])/2, impares = (Z[k]-conj Z[h-k])/(2i)
            let er = ar.add(br).mul(med); let ei = ai.sub(bi).mul(med);
            let or = ai.add(bi).mul(med); let oi = br.sub(ar).mul(med);
            let (c, s) = self.tr[k];
            let (c, s) = (V::set(c), V::set(s));
            xr[k] = er.add(or.mul(c).sub(oi.mul(s)));
            xi[k] = ei.add(or.mul(s).fma(oi, c));
        }
    }
    /// xr, xi (n/2+1) -> x (n), escalado como numpy.irfft
    #[inline(always)]
    pub unsafe fn inversa<V: Vx>(&self, xr: &[V], xi: &[V], re: &mut [V], im: &mut [V], x: &mut [V]) {
        let h = self.n / 2;
        let med = V::set(0.5);
        for k in 0..h {
            let (ar, ai, br, bi) = (xr[k], xi[k], xr[h - k], xi[h - k]);
            let er = ar.add(br).mul(med); let ei = ai.sub(bi).mul(med);
            let dr = ar.sub(br).mul(med); let di = ai.add(bi).mul(med);
            let (c, s) = self.tr[k];
            let (c, s) = (V::set(c), V::set(-s));
            let or = dr.mul(c).sub(di.mul(s)); let oi = di.mul(c).fma(dr, s);
            re[k] = er.sub(oi); im[k] = ei.add(or);
        }
        self.complejo(re, im, true);
        let e = V::set(1.0 / h as f32);
        for i in 0..h { x[2 * i] = re[i].mul(e); x[2 * i + 1] = im[i].mul(e); }
    }
}
