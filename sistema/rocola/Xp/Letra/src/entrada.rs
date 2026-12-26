// El protocolo de entrada: encabezado, renglones de letra y el sonido (float32 mono), que se lleva a 44 100 Hz al llegar.
use std::io::Read;

pub const MAX_SEGUNDOS: usize = 20 * 60;
/// espera maxima sin que llegue nada: nunca se queda colgado
const ESPERA_MS: i32 = 120_000;

#[repr(C)] struct Sondeo { fd: i32, pide: i16, hay: i16 }
extern "C" {
    fn poll(p: *mut Sondeo, n: u64, ms: i32) -> i32;
    fn read(fd: i32, b: *mut u8, n: usize) -> isize;
}
/// la entrada estandar sin guardado propio (para que poll diga la verdad)
struct Entrada;
impl Read for Entrada {
    fn read(&mut self, b: &mut [u8]) -> std::io::Result<usize> {
        let mut p = Sondeo { fd: 0, pide: 1, hay: 0 };
        if unsafe { poll(&mut p, 1, ESPERA_MS) } == 0 { return Err(std::io::Error::other("la entrada se quedo callada")); }
        let n = unsafe { read(0, b.as_mut_ptr(), b.len()) };
        if n < 0 { Err(std::io::Error::last_os_error()) } else { Ok(n as usize) }
    }
}

pub struct Verso { pub ini: f64, pub fin: f64, pub texto: String }
pub struct Pedido { pub uso: u32, pub versos: Vec<Verso>, pub audio: Vec<f32>, pub larga: bool }

fn renglon(e: &mut impl Read, tope: usize) -> Result<String, String> {
    let mut v = Vec::new();
    let mut c = [0u8; 1];
    loop {
        if e.read(&mut c).map_err(|x| x.to_string())? == 0 { return Err("entrada cortada en la letra".into()); }
        if c[0] == b'\n' { break; }
        v.push(c[0]);
        if v.len() > tope { return Err("renglon demasiado largo".into()); }
    }
    if v.last() == Some(&b'\r') { v.pop(); }
    Ok(String::from_utf8_lossy(&v).into_owned())
}

pub fn lee() -> Result<Pedido, String> {
    let mut e = std::io::BufReader::with_capacity(1 << 16, Entrada);
    let cab = renglon(&mut e, 200)?;
    let c: Vec<&str> = cab.split_whitespace().collect();
    if c.len() != 5 || c[0] != "LETRA1" { return Err("encabezado malo".into()); }
    let num = |s: &str| s.parse::<u64>().map_err(|_| "encabezado malo".to_string());
    let (tasa, muestras, n, uso) = (num(c[1])?, num(c[2])?, num(c[3])?, num(c[4])?);
    if !(8000..=192000).contains(&tasa) { return Err("tasa fuera de 8000..192000".into()); }
    if n > 2000 { return Err("demasiados renglones".into()); }
    let (mut versos, mut letras) = (Vec::new(), 0);
    for _ in 0..n {
        let l = renglon(&mut e, 4000)?;
        let (t, texto) = l.split_once('\t').ok_or("renglon sin tabulador")?;
        let t: Vec<f64> = t.split_whitespace().filter_map(|x| x.parse().ok()).filter(|x: &f64| x.is_finite()).collect();
        if t.len() != 2 { return Err("renglon sin sus dos tiempos".into()); }
        letras += texto.len();
        if letras > 60_000 { return Err("letra demasiado larga".into()); }
        let ini = t[0].clamp(0.0, 1e5);
        versos.push(Verso { ini, fin: t[1].clamp(0.0, 1e5), texto: texto.to_string() });
    }
    // el sonido
    let tope = MAX_SEGUNDOS * tasa as usize;
    let mut r = Remuestreo::nuevo(tasa as usize, 44100);
    let cuantas = (muestras as usize).min(tope) as u64 * 44100 / tasa;
    let mut audio: Vec<f32> = Vec::with_capacity(cuantas as usize + 64);
    let mut b = vec![0u8; 1 << 16];
    let (mut sobra, mut leidas, mut larga) = (0usize, 0usize, false);
    let mut trozo = Vec::with_capacity(1 << 14);
    loop {
        let k = e.read(&mut b[sobra..]).map_err(|x| x.to_string())?;
        if k == 0 { break; }
        let hay = sobra + k;
        let enteros = hay / 4 * 4;
        trozo.clear();
        trozo.extend(b[..enteros].chunks_exact(4).map(|c| { let x = f32::from_le_bytes([c[0], c[1], c[2], c[3]]); if x.is_finite() { x.clamp(-4.0, 4.0) } else { 0.0 } }));
        leidas += trozo.len();
        if leidas > tope { larga = true; audio = Vec::new(); }
        if !larga { r.mete(&trozo, &mut audio); }
        b.copy_within(enteros..hay, 0);
        sobra = hay - enteros;
        crate::uso::respira();
    }
    if !larga { r.acaba(&mut audio); }
    Ok(Pedido { uso: uso.min(100) as u32, versos, audio, larga })
}

/// Remuestreo por tramos: sinc con ventana de Kaiser, tabla de 512 fases y recta entre fases.
struct Remuestreo { paso: f64, medio: usize, tabla: Vec<f32>, cola: Vec<f32>, pos: f64, metidas: usize, sacadas: usize, igual: bool, de: usize, a: usize }
const FASES: usize = 512;
impl Remuestreo {
    fn nuevo(de: usize, a: usize) -> Remuestreo {
        let corte = (a as f64 / de as f64).min(1.0) * 0.95; // fraccion de la mitad de la tasa de entrada
        let medio = (24.0 / corte).ceil() as usize;
        let i0 = |x: f64| { let (mut s, mut t) = (1.0, 1.0); for k in 1..30 { t *= x * x / (4.0 * (k * k) as f64); s += t; } s };
        let beta = 8.6;
        let mut tabla = vec![0f32; (FASES + 1) * 2 * medio];
        for f in 0..=FASES {
            let fr = f as f64 / FASES as f64;
            let fila = &mut tabla[f * 2 * medio..(f + 1) * 2 * medio];
            let mut suma = 0.0;
            let v: Vec<f64> = (0..2 * medio).map(|j| {
                let x = j as f64 - (medio as f64 - 1.0) - fr;
                let s = if x.abs() < 1e-9 { corte } else { (std::f64::consts::PI * corte * x).sin() / (std::f64::consts::PI * x) };
                let u = x / medio as f64;
                let w = if u.abs() >= 1.0 { 0.0 } else { i0(beta * (1.0 - u * u).sqrt()) / i0(beta) };
                suma += s * w;
                s * w
            }).collect();
            for (o, x) in fila.iter_mut().zip(v) { *o = (x / suma) as f32; }
        }
        Remuestreo { paso: de as f64 / a as f64, medio, tabla, cola: vec![0.0; medio - 1], pos: 0.0, metidas: 0, sacadas: 0, igual: de == a, de, a }
    }
    fn saca(&mut self, sal: &mut Vec<f32>) {
        let n = 2 * self.medio;
        loop {
            let i = self.pos as usize;
            if i + n > self.cola.len() { break; }
            let f = (self.pos - i as f64) * FASES as f64;
            let k = f as usize;
            let g = (f - k as f64) as f32;
            let (p, q) = (&self.tabla[k * n..(k + 1) * n], &self.tabla[(k + 1) * n..(k + 2) * n]);
            let x = &self.cola[i..i + n];
            let mut s = 0.0;
            for j in 0..n { s += x[j] * (p[j] + g * (q[j] - p[j])); }
            sal.push(s);
            self.sacadas += 1;
            self.pos += self.paso;
        }
        let q = (self.pos as usize).min(self.cola.len());
        self.cola.drain(..q);
        self.pos -= q as f64;
    }
    fn mete(&mut self, x: &[f32], sal: &mut Vec<f32>) {
        if self.igual { sal.extend_from_slice(x); return; }
        self.metidas += x.len();
        self.cola.extend_from_slice(x);
        self.saca(sal);
    }
    fn acaba(&mut self, sal: &mut Vec<f32>) {
        if self.igual { return; }
        let debe = (self.metidas as u64 * self.a as u64 / self.de as u64) as usize;
        self.cola.resize(self.cola.len() + 2 * self.medio, 0.0);
        self.saca(sal);
        let de_mas = self.sacadas.saturating_sub(debe);
        sal.truncate(sal.len() - de_mas.min(sal.len()));
    }
}
