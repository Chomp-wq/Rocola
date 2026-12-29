// Los pesos, metidos en el programa (herramientas/arma_pesos.py). Las matrices van en 8 bits, una escala por fila; aqui se
// devuelven en 32 (las cuentas son en coma flotante) y la copia se suelta en cuanto la red los acomoda.
use std::collections::HashMap;

pub static VOZ: &[u8] = include_bytes!("../pesos/voz.p8");
pub static LETRA: &[u8] = include_bytes!("../pesos/letra.p8");

pub struct Pesos { b: &'static [u8], t: HashMap<String, (usize, Vec<usize>)> }
impl Pesos {
    pub fn abre(b: &'static [u8]) -> Pesos {
        assert_eq!(&b[..8], b"ROCP8\0\0\0");
        let u = |p: &mut usize| { let v = u32::from_le_bytes(b[*p..*p + 4].try_into().unwrap()) as usize; *p += 4; v };
        let mut p = 8;
        let n = u(&mut p);
        let mut t = HashMap::new();
        for _ in 0..n {
            let k = u(&mut p);
            let nom = String::from_utf8(b[p..p + k].to_vec()).unwrap();
            p += k;
            let d = u(&mut p);
            let s: Vec<usize> = (0..d).map(|_| u(&mut p)).collect();
            t.insert(nom, (p, s.clone()));
            let c: usize = s.iter().product();
            p += 1 + if b[p] == 1 { 4 * s[0] + c } else { 4 * c };
        }
        Pesos { b, t }
    }
    pub fn lee(&self, n: &str) -> Vec<f32> {
        let (p, s) = &self.t[n];
        let c: usize = s.iter().product();
        let f = |q: usize| f32::from_le_bytes(self.b[q..q + 4].try_into().unwrap());
        let p = *p + 1;
        if self.b[p - 1] == 0 { return (0..c).map(|i| f(p + 4 * i)).collect(); }
        let (filas, fila) = (s[0], c / s[0]);
        let mut v = Vec::with_capacity(c);
        for r in 0..filas {
            let m = f(p + 4 * r);
            let d = &self.b[p + 4 * filas + r * fila..p + 4 * filas + (r + 1) * fila];
            v.extend(d.iter().map(|&x| (x as i8) as f32 * m / 127.0));
        }
        v
    }
    /// tal como estan: los enteros por filas y la escala de cada fila
    pub fn crudos(&self, n: &str) -> (&'static [i8], Vec<f32>) {
        let (p, s) = &self.t[n];
        assert!(self.b[*p] == 1);
        let (p, c) = (*p + 1, s.iter().product::<usize>());
        let e = (0..s[0]).map(|r| f32::from_le_bytes(self.b[p + 4 * r..p + 4 * r + 4].try_into().unwrap()) / 127.0).collect();
        let d = &self.b[p + 4 * s[0]..p + 4 * s[0] + c];
        (unsafe { std::slice::from_raw_parts(d.as_ptr() as *const i8, d.len()) }, e)
    }
}
