// Lo que se decide de la cancion: el desfase de toda la letra, donde empieza cada palabra, que versos se usan y donde acaban.
use crate::alinea::{self, Ancla, ESP, RES};
use crate::texto::{self, Idioma};

pub struct Verso {
    pub ini: f64,
    pub fin: f64,
    pub palabras: Vec<String>,
    pub sonidos: Vec<Vec<usize>>,
    pub silabas: Vec<usize>,
}
impl Verso {
    pub fn nuevo(ini: f64, fin: f64, palabras: Vec<String>, i: Idioma) -> Verso {
        let sonidos: Vec<Vec<usize>> = palabras.iter().map(|w| texto::son(w, i)).collect();
        let silabas = palabras.iter().zip(&sonidos).map(|(w, s)| if s.is_empty() { 0 } else { texto::silabas(w, i) }).collect();
        Verso { ini, fin, palabras, sonidos, silabas }
    }
    fn total(&self) -> f64 { self.silabas.iter().sum::<usize>() as f64 }
    /// la secuencia del verso: sus sonidos con un espacio entre palabras, y donde va cada palabra cantada
    fn secuencia(&self) -> (Vec<usize>, Vec<(usize, usize, usize)>) {
        let (mut s, mut ix) = (Vec::new(), Vec::new());
        for (k, p) in self.sonidos.iter().enumerate() {
            if p.is_empty() { continue; }
            if !s.is_empty() { s.push(ESP); }
            ix.push((k, s.len(), s.len() + p.len()));
            s.extend_from_slice(p);
        }
        (s, ix)
    }
}

/// Los tiempos de la letra, arreglados: finales imposibles (antes del principio, o muy lejos) y renglones repetidos a la misma hora.
pub fn arregla(v: &mut [Verso]) {
    let n = v.len();
    for i in 0..n {
        let s = v[i].total();
        if i + 1 < n && v[i + 1].ini <= v[i].ini + 0.05 { v[i + 1].ini = v[i].ini + (0.3 * s).clamp(0.3, 6.0); }
        let tope = v[i].ini + 0.8 * s + 4.0;
        let mut f = v[i].fin;
        if f <= v[i].ini + 0.2 { f = v[i].ini + 0.5 * s + 0.5; }
        f = f.min(tope);
        if i + 1 < n && v[i + 1].ini > v[i].ini { f = f.min(v[i + 1].ini); }
        v[i].fin = f.max(v[i].ini + 0.3);
    }
}

/// reparto por silabas dentro del renglon (lo que se haria sin la red): donde empieza cada palabra
pub fn estimado(v: &Verso) -> (Vec<f64>, f64) {
    let pe: Vec<f64> = v.silabas.iter().map(|&s| if s == 0 { 0.0 } else { s as f64 + 0.25 }).collect();
    let tot: f64 = pe.iter().sum::<f64>().max(1.0);
    let dur = (v.fin - v.ini).max(0.05);
    let mut t = v.ini;
    (pe.iter().map(|q| { let r = t; t += dur * q / tot; r }).collect(), v.ini + dur)
}

/// holgura de cada verso respecto de su hora: al alinear, y (mas justa) al buscar el desfase de toda la letra
const D0: f64 = 0.4;
const D0_DESFASE: f64 = 0.1;

/// cuanto se puede correr toda la letra
pub const DESFASE_MAX: f64 = 4.0;

/// El desfase de toda la letra: en que corrimiento la red oye mejor los versos, cada uno pegado a su hora.
pub fn desfase(lp: &[f32], v: &[Verso]) -> f64 {
    let seqs: Vec<Vec<usize>> = v.iter().map(|x| x.secuencia().0).collect();
    let prueba = |d: f64| -> f64 {
        let mut suma = 0.0;
        for (x, s) in v.iter().zip(&seqs) {
            if s.is_empty() { continue; }
            let t = x.ini + d;
            let p = alinea::viterbi(lp, s, t - 1.0, x.fin + d + 0.6, &[Ancla { j: 0, t }], D0_DESFASE).map_or(-8.0, |c| (c.puntos / s.len() as f64).max(-8.0));
            suma += p;
        }
        suma
    };
    let cero = prueba(0.0);
    let mut todos: Vec<(f64, f64)> = (-(DESFASE_MAX * 10.0) as i32..=(DESFASE_MAX * 10.0) as i32).map(|k| (k as f64 / 10.0, 0.0)).collect();
    for x in todos.iter_mut() { x.1 = if x.0 == 0.0 { cero } else { prueba(x.0) }; }
    let p = todos.iter().fold(cero, |m, x| m.max(x.1));
    // de los que casi empatan con el mejor, el del medio
    let casi: Vec<f64> = todos.iter().filter(|x| p - x.1 <= 0.002 * p.abs()).map(|x| x.0).collect();
    let d = casi.get(casi.len() / 2).copied().unwrap_or(0.0);
    // solo se mueve la letra si gana con claridad (por verso)
    let n = seqs.iter().filter(|s| !s.is_empty()).count().max(1) as f64;
    if (p - cero) / n < 0.03 { 0.0 } else { d }
}

pub struct Oido {
    /// inicio de cada palabra del verso (las que no se cantan, en NaN)
    pub t: Vec<f64>,
    /// ultimo cuadro del ultimo sonido
    pub ultimo: usize,
    /// que tanto oye la red las palabras donde quedaron (0: clarisimo)
    pub fr: f64,
    /// el verso contra los sonidos de otros versos en el mismo sitio: cuanto le gana al mejor
    pub gana: f64,
}

const RIVALES: usize = 8;

/// Alinea el verso `i` (con sus vecinos pegados) y lo compara con trozos de la misma letra de otros versos.
pub fn oye(lp: &[f32], v: &[Verso], i: usize, todo: &[usize], donde: usize) -> Option<Oido> {
    let n = v.len();
    let (mut i0, mut i1) = (i, i);
    if i > 0 && v[i].ini - v[i - 1].fin < 3.0 { i0 = i - 1; }
    if i + 1 < n && v[i + 1].ini - v[i].fin < 3.0 { i1 = i + 1; }
    let (mut seq, mut anclas, mut mias, mut propia) = (Vec::new(), Vec::new(), Vec::new(), Vec::new());
    for q in i0..=i1 {
        let (s, ix) = v[q].secuencia();
        if s.is_empty() { continue; }
        if !seq.is_empty() { seq.push(ESP); }
        let base = seq.len();
        anclas.push(Ancla { j: base, t: v[q].ini });
        if q == i {
            mias = ix.iter().map(|&(k, a, z)| (k, base + a, base + z)).collect();
            propia = s.clone();
        }
        seq.extend(s);
    }
    if propia.is_empty() { return None; }
    let c = alinea::viterbi(lp, &seq, v[i0].ini - 0.6, v[i1].fin + 0.6, &anclas, D0)?;
    let mut t = vec![f64::NAN; v[i].palabras.len()];
    let mut fr = 0.0;
    for &(k, a, z) in &mias {
        t[k] = c.st[a] as f64 * RES;
        fr += alinea::oido(lp, &seq, &c, a, z);
    }
    fr /= mias.len() as f64;
    let ultimo = c.en[mias[mias.len() - 1].2 - 1];
    // los rivales: otros pedazos de la letra, del mismo largo, sin pegarlos a ninguna hora
    let (largo, m) = (propia.len(), todo.len());
    let (de, hasta) = (v[i].ini - 0.3, v[i].fin + 0.3);
    let mide = |s: &[usize]| alinea::viterbi(lp, s, de, hasta, &[], D0).map(|c| c.puntos / s.len() as f64);
    let mio = mide(&propia).unwrap_or(-9.0);
    let mut mejor = f64::MIN;
    if m >= 2 * largo {
        for k in 0..RIVALES {
            let p = (donde + largo + k * (m - largo) / RIVALES) % m;
            let r: Vec<usize> = (0..largo).map(|j| todo[(p + j) % m]).collect();
            // un coro repetido no es rival de si mismo
            if r.iter().zip(&propia).filter(|(a, b)| a == b).count() * 10 > largo * 6 { continue; }
            if let Some(x) = mide(&r) { mejor = mejor.max(x); }
        }
    }
    // sin rivales (letra muy corta o toda igual) no se puede comparar: se deja a las otras reglas
    let gana = if mejor == f64::MIN { 1.0 } else { mio - mejor };
    Some(Oido { t, ultimo, fr, gana })
}

/// toda la letra seguida (para sacar los rivales) y donde empieza cada verso en ella
pub fn seguida(v: &[Verso]) -> (Vec<usize>, Vec<usize>) {
    let (mut s, mut d) = (Vec::new(), Vec::new());
    for x in v {
        d.push(s.len());
        let q = x.secuencia().0;
        if !q.is_empty() {
            s.extend(q);
            s.push(ESP);
        }
    }
    (s, d)
}

/// Donde deja de oirse el ultimo sonido del verso: mientras la voz siga, hasta `tope` (s).
pub fn acaba(voz: &[f32], primero: f64, ultimo: usize, tope: f64) -> f64 {
    let porc = (RES * 22050.0).round() as usize;
    let rms = |u: usize| {
        let x = &voz[(u * porc).min(voz.len())..((u + 1) * porc).min(voz.len())];
        if x.is_empty() { 0.0 } else { (x.iter().map(|&s| (s * s) as f64).sum::<f64>() / x.len() as f64).sqrt() }
    };
    let mut nivel: Vec<f64> = ((primero / RES) as usize..=ultimo).map(rms).collect();
    nivel.sort_by(|a, b| a.total_cmp(b));
    let nivel = if nivel.is_empty() { 0.0 } else { nivel[nivel.len() * 3 / 4] };
    let piso = (nivel * 0.25).max(0.004);
    let mut u = ultimo + 1;
    let tope_u = ((tope / RES) as usize).min(ultimo + (6.0 / RES) as usize);
    while u < tope_u && rms(u) > piso { u += 1; }
    (u as f64 * RES).min(tope)
}
