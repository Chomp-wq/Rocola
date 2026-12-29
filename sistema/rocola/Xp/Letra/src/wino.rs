// La convolucion de 3x3 por Winograd F(4x4, 3x3): cada bloque de 4 cuadros x 4 frecuencias sale de 36 multiplicaciones y no de 144.
// Da lo mismo que la cuenta directa salvo el redondeo de los ultimos bits.
use crate::gemm::micro;
use crate::vx::Vx;
const CH: usize = 32;
const F: usize = 128;
const FF: usize = F + 2;
const TF: usize = F / 4;
/// de una de las seis partes a la siguiente: dos renglones de memoria mas de lo justo. Lo justo era 4 y 16 KB, las seis caian en el mismo sitio de la L1 (de 4
/// lugares, 4 KB cada uno en el A4) y se echaban unas a otras.
const SU: usize = TF * CH + 32;
const SZ: usize = F * CH + 32;
pub struct Wino { w: Vec<f32>, b: Vec<f32>, nr: usize }
#[inline(always)]
unsafe fn ida<V: Vx>(d: [V; 6]) -> [V; 6] {
    let k = |x: f32| V::set(x);
    let a = d[4].fma(d[2], k(-4.0)); let b = d[3].fma(d[1], k(-4.0));
    let c = d[4].sub(d[2]); let e = d[3].sub(d[1]).mul(k(2.0));
    [d[4].fma(d[0], k(4.0)).fma(d[2], k(-5.0)), a.add(b), a.sub(b), c.add(e), c.sub(e), d[5].fma(d[1], k(4.0)).fma(d[3], k(-5.0))]
}
#[inline(always)]
unsafe fn vuelta<V: Vx>(m: [V; 6]) -> [V; 4] {
    let k = |x: f32| V::set(x);
    let (a, b) = (m[1].add(m[2]), m[1].sub(m[2]));
    let (c, d) = (m[3].add(m[4]), m[3].sub(m[4]));
    [m[0].add(a).add(c), b.fma(d, k(2.0)), a.fma(c, k(4.0)), m[5].add(b).fma(d, k(8.0))]
}
pub struct Obra { t: Vec<f32>, u: Vec<f32>, m: Vec<f32>, z: Vec<f32> }
impl Obra { pub fn nueva() -> Obra { Obra { t: vec![0.0; 6 * FF * CH], u: vec![0.0; 6 * SU], m: vec![0.0; 6 * SU], z: vec![0.0; 6 * SZ] } } }
impl Wino {
    /// w: sal x ent x frecuencia x tiempo
    pub fn new<V: Vx>(w: &[f32], b: &[f32]) -> Wino {
        const G: [[f64; 3]; 6] = [[0.25, 0.0, 0.0], [-1.0 / 6.0, -1.0 / 6.0, -1.0 / 6.0], [-1.0 / 6.0, 1.0 / 6.0, -1.0 / 6.0],
            [1.0 / 24.0, 1.0 / 12.0, 1.0 / 6.0], [1.0 / 24.0, -1.0 / 12.0, 1.0 / 6.0], [0.0, 0.0, 1.0]];
        let nr = 2 * V::W;
        let mut q = vec![0f32; 36 * CH * CH];
        for o in 0..CH { for c in 0..CH {
            let k = &w[(o * CH + c) * 9..(o * CH + c + 1) * 9];
            for t in 0..6 { for f in 0..6 {
                let mut s = 0.0;
                for i in 0..3 { for j in 0..3 { s += G[f][i] * G[t][j] * k[i * 3 + j] as f64; } }
                q[(t * 6 + f) * CH * CH + (o / nr) * CH * nr + c * nr + o % nr] = s as f32;
            } }
        } }
        Wino { w: q, b: b.to_vec(), nr }
    }
    /// Una ficha: los cuatro cuadros de `s` (los `n` primeros) salen de los seis de `d` (uno antes y uno despues; los de fuera, en ceros).
    /// Cada cuadro son 130 renglones de 32 canales: el primero y el ultimo, en ceros.
    pub unsafe fn ficha<V: Vx>(&self, d: &[*const f32; 6], s: &[*mut f32; 4], n: usize, g: &mut Obra) {
        let w = V::W;
        {
            crate::uso::respira();
            // 1. por el tiempo
            let pt = g.t.as_mut_ptr();
            let mut i = 0;
            while i < FF * CH {
                let s = ida::<V>([V::ld(d[0].add(i)), V::ld(d[1].add(i)), V::ld(d[2].add(i)), V::ld(d[3].add(i)), V::ld(d[4].add(i)), V::ld(d[5].add(i))]);
                for k in 0..6 { s[k].st(pt.add(k * FF * CH + i)); }
                i += w;
            }
            // 2. por la frecuencia, y 3. las multiplicaciones
            for k in 0..6 {
                let pu = g.u.as_mut_ptr();
                for f in (0..TF).step_by(4) {
                    let mut c = 0;
                    while c < CH {
                        let mut v = [[V::set(0.0); 6]; 4];
                        for (n, v) in v.iter_mut().enumerate() {
                            let a = pt.add((k * FF + 4 * (f + n)) * CH + c);
                            *v = ida::<V>([V::ld(a), V::ld(a.add(CH)), V::ld(a.add(2 * CH)), V::ld(a.add(3 * CH)), V::ld(a.add(4 * CH)), V::ld(a.add(5 * CH))]);
                        }
                        // entrelazadas de a 4 filas: asi las lee la multiplicacion
                        for h in 0..6 { V::cruza([v[0][h], v[1][h], v[2][h], v[3][h]], pu.add(h * SU + f * CH + c * 4)); }
                        c += w;
                    }
                }
                let pm = g.m.as_mut_ptr();
                std::ptr::write_bytes(pm, 0, 6 * SU);
                for h in 0..6 {
                    let wp = self.w.as_ptr().add((k * 6 + h) * CH * CH);
                    for p in 0..CH / self.nr {
                        let mut r = 0;
                        while r < TF {
                            micro::<V, 4>(CH, pu.add(h * SU + r * CH), wp.add(p * CH * self.nr), pm.add(h * SU + r * CH + p * self.nr), CH);
                            r += 4;
                        }
                    }
                }
                // 4. de vuelta por la frecuencia
                let pz = g.z.as_mut_ptr().add(k * SZ);
                for f in 0..TF {
                    let a = pm.add(f * CH);
                    let mut c = 0;
                    while c < CH {
                        let y = vuelta::<V>([V::ld(a.add(c)), V::ld(a.add(SU + c)), V::ld(a.add(2 * SU + c)), V::ld(a.add(3 * SU + c)), V::ld(a.add(4 * SU + c)), V::ld(a.add(5 * SU + c))]);
                        for h in 0..4 { y[h].st(pz.add((4 * f + h) * CH + c)); }
                        c += w;
                    }
                }
            }
            // 5. de vuelta por el tiempo, con el sesgo
            let pz = g.z.as_ptr();
            for f in 0..F {
                let mut c = 0;
                while c < CH {
                    let i = f * CH + c;
                    let sb = V::ld(self.b.as_ptr().add(c));
                    let y = vuelta::<V>([V::ld(pz.add(i)), V::ld(pz.add(SZ + i)), V::ld(pz.add(2 * SZ + i)), V::ld(pz.add(3 * SZ + i)), V::ld(pz.add(4 * SZ + i)), V::ld(pz.add(5 * SZ + i))]);
                    for h in 0..n { y[h].add(sb).st(s[h].add((1 + f) * CH + c)); }
                    c += w;
                }
            }
        }
    }
}
