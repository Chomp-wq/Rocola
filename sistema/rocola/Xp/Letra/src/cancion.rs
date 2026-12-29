// Lo que se decide de la cancion: el desfase de toda la letra, donde empieza cada palabra, que versos se usan y donde acaban.
use crate::alinea::{self, ESP, RES};
use crate::texto::{self, Idioma};

pub struct Verso {
    pub ini: f64,
    pub fin: f64,
    pub palabras: Vec<String>,
    pub sonidos: Vec<Vec<usize>>,
    pub silabas: Vec<usize>,
    pub idioma: Idioma,
}
impl Verso {
    pub fn nuevo(ini: f64, fin: f64, palabras: Vec<String>, i: Idioma) -> Verso {
        let sonidos: Vec<Vec<usize>> = palabras.iter().map(|w| texto::son(w, i)).collect();
        let silabas = palabras.iter().zip(&sonidos).map(|(w, s)| if s.is_empty() { 0 } else { texto::silabas(w, i) }).collect();
        Verso { ini, fin, palabras, sonidos, silabas, idioma: i }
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
        if i + 1 < n && v[i + 1].ini <= v[i].ini + 0.05 {
            // los que vienen a la misma hora se reparten lo que hay hasta el que sigue: sin pasarse, que si no empujan a todos los de despues
            let sig = v[i + 1..].iter().position(|q| q.ini > v[i].ini + 0.05).map(|k| i + 1 + k);
            let cabe = sig.map_or(6.0, |k| (v[k].ini - v[i].ini) * s.max(1.0) / v[i..k].iter().map(|q| q.total().max(1.0)).sum::<f64>());
            v[i + 1].ini = v[i].ini + (0.3 * s).clamp(0.3, 6.0).min(cabe.max(0.06));
        }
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

/// cuanto se puede correr toda la letra: lo que se busca a cada lado (s)
const HOLGURA: f64 = 5.0;
/// holgura de cada verso respecto de su hora, ya corrida la letra
const D0: f64 = 0.15;

/// los cuadros en que puede sonar un verso
fn banda(x: &Verso, tl: usize) -> (usize, usize) {
    (((x.ini - HOLGURA) / RES).max(0.0) as usize, (((x.fin + HOLGURA) / RES).max(0.0) as usize + 1).min(tl.saturating_sub(1)))
}

/// la letra entera seguida: que sonidos, de que verso y donde empieza y acaba cada palabra
struct Letra { seq: Vec<usize>, verso: Vec<usize>, entre: Vec<bool>, primero: Vec<(usize, usize)>, palabras: Vec<(usize, usize, usize, usize)> }
/// Los versos que no caben (la letra de una version mas larga que la cancion, o muchos a la misma hora) se quedan fuera: si no, no habria camino para ninguno.
fn letra(v: &[Verso], tl: usize, pegado: bool) -> Letra {
    let mut libre = 0; // el primer cuadro que dejan los de antes, con cada sonido en un cuadro
    let mut l = Letra { seq: Vec::new(), verso: Vec::new(), entre: Vec::new(), primero: Vec::new(), palabras: Vec::new() };
    for (i, x) in v.iter().enumerate() {
        let (s, ix) = x.secuencia();
        if s.is_empty() || (pegado && x.ini > tl as f64 * RES - 0.3) { continue; }
        let (de, hasta) = banda(x, tl);
        let acaba = libre.max(de) + s.len() + 1;
        if acaba >= hasta { continue; }
        libre = acaba;
        if !l.seq.is_empty() {
            // el espacio entre versos cuenta con el de antes
            let ant = *l.verso.last().unwrap();
            l.seq.push(ESP); l.verso.push(ant); l.entre.push(true);
        }
        let base = l.seq.len();
        l.primero.push((base, i));
        for (k, a, z) in ix { l.palabras.push((i, k, base + a, base + z)); }
        l.verso.extend(std::iter::repeat_n(i, s.len()));
        l.entre.extend(std::iter::repeat_n(false, s.len()));
        l.seq.extend(s);
    }
    l
}
fn alinea_toda(lp: &[f32], mx: &[f32], v: &[Verso], l: &Letra, pegado: bool) -> Option<(Vec<usize>, Vec<usize>)> {
    let (tl, ns) = (mx.len(), l.seq.len());
    if ns == 0 || tl < 2 { return None; }
    let mut p = alinea::Pedido { seq: l.seq.clone(), lo: vec![0; ns], hi: vec![0; ns], ancla: vec![f64::NAN; ns], entre: l.entre.clone(), d0: D0 };
    for j in 0..ns { (p.lo[j], p.hi[j]) = banda(&v[l.verso[j]], tl); }
    if pegado { for &(j, i) in &l.primero { p.ancla[j] = v[i].ini; } }
    for j in 0..ns - 1 { if p.entre[j] { p.hi[j] = p.hi[j].max(p.hi[j + 1]); } }
    for j in 1..ns { p.lo[j] = p.lo[j].max(p.lo[j - 1]); }
    for j in (0..ns - 1).rev() { p.hi[j] = p.hi[j].min(p.hi[j + 1]); }
    p.lo[0] = 0;
    alinea::toda(lp, mx, &p)
}

/// El desfase de toda la letra: se alinea entera sin pegarla a ninguna hora, y es lo que mas versos dicen a la vez.
/// Tambien que parte de los versos lo dicen (con la letra de otra cancion, cada uno dice una cosa).
pub fn desfase(lp: &[f32], mx: &[f32], v: &[Verso]) -> (f64, f64) {
    let l = letra(v, mx.len(), false);
    if l.primero.is_empty() { return (0.0, 0.0); }
    let Some((st, _)) = alinea_toda(lp, mx, v, &l, false) else { return (0.0, 0.0) };
    let x: Vec<f64> = l.primero.iter().map(|&(j, i)| st[j] as f64 * RES - v[i].ini).collect();
    const ANCHO: f64 = 0.5;
    let peso = |a: f64, b: f64| (1.0 - (a - b).abs() / ANCHO).max(0.0);
    let (mut mejor, mut c) = (-1.0, 0.0);
    for &a in &x {
        let s: f64 = x.iter().map(|&b| peso(a, b)).sum();
        if s > mejor { mejor = s; c = a; }
    }
    // con uno o dos versos que no se ponen de acuerdo no se sabe: la letra se queda en su hora
    if mejor < 1.5 { return (0.0, mejor.max(0.0) / x.len() as f64); }
    let (n, q) = x.iter().fold((0.0, 0.0), |(n, q), &b| { let w = peso(b, c); (n + w, q + w * b) });
    if n > 0.0 { (q / n, mejor / x.len() as f64) } else { (0.0, 0.0) }
}

/// Cuanto cuesta cantar `s` empezando en cada cuadro de [a, z) (0: clarisimo). Antes y despues del verso puede sonar cualquier cosa.
fn desde(lp: &[f32], mx: &[f32], s: &[usize], a: usize, z: usize) -> Vec<f32> {
    let n = s.len();
    // hacia atras: f[j], en el sonido j; b[j], en el blanco que va antes de j
    let (mut f, mut b, mut r) = (vec![-1e9f32; n], vec![-1e9f32; n], vec![-1e9f32; z - a]);
    for u in (a..z).rev() {
        let q = &lp[u * alinea::NC..(u + 1) * alinea::NC];
        let bl = q[alinea::BL] - mx[u];
        for j in 0..n {
            let x = if j + 1 < n { f[j].max(b[j + 1]).max(f[j + 1]) } else { f[j].max(0.0) };
            let nb = bl + b[j].max(f[j]);
            f[j] = q[s[j]] - mx[u] + x;
            b[j] = nb;
        }
        r[u - a] = f[0];
    }
    r
}

/// El corrimiento de cada verso, por si la letra se va corriendo o es de otra version: cada verso dice cuanto le gusta cada corrimiento, y un
/// camino por todos los versos escoge (cambiar de uno al siguiente cuesta, con tope por si es un salto).
pub fn camino(lp: &[f32], mx: &[f32], v: &[Verso]) -> Vec<f64> {
    /// los corrimientos se miran cada tantos cuadros (0,10 s), hasta tanto a cada lado (s), y el verso puede empezar a 1 s de ahi
    const PASO: usize = 3;
    const MAX: f64 = 4.5;
    const CERCA: f64 = 1.0;
    /// lo que cuesta cambiar de corrimiento por segundo de diferencia, y como mucho; lo mas que un verso puede quejarse
    const CAMBIA: f64 = 20.0;
    const SALTO: f64 = 60.0;
    const QUEJA: f32 = 25.0;
    let pas = PASO as f64 * RES;
    let nd = (MAX / pas) as i64;
    let m = (2 * nd + 1) as usize;
    let (tl, ej) = (mx.len() as i64, (CERCA / RES) as i64);
    let corre = |k: usize| (k as i64 - nd) as f64 * pas;
    let filas: Vec<Option<Vec<f32>>> = v.iter().map(|x| {
        let s = x.secuencia().0;
        let c = (x.ini / RES) as i64;
        let orilla = nd * PASO as i64 + ej;
        let a = (c - orilla).max(0);
        let z = (((x.fin + MAX + CERCA) / RES) as i64).max(c + orilla + 1).min(tl);
        if s.is_empty() || z <= a + s.len() as i64 { return None; }
        crate::uso::respira();
        let r = desde(lp, mx, &s, a as usize, z as usize);
        let mut g: Vec<f32> = (0..m).map(|k| {
            let c0 = c + (k as i64 - nd) * PASO as i64;
            (-ej..=ej).filter(|e| c0 + e >= a && c0 + e < z).map(|e| {
                let ab = (e as f64 * RES).abs();
                r[(c0 + e - a) as usize] - (8.0 * (ab - 0.3).max(0.0) + ab) as f32
            }).fold(-1e9, f32::max)
        }).collect();
        let mejor = g.iter().cloned().fold(f32::MIN, f32::max);
        for w in g.iter_mut() { *w = (*w - mejor).max(-QUEJA); }
        Some(g)
    }).collect();
    let mejor_de = |p: &[f64]| (0..m).fold(0, |b, k| if p[k] > p[b] { k } else { b });
    // casi nada por alejarse de la hora que llego, para desempatar
    let mut p: Vec<f64> = (0..m).map(|k| -0.5 * corre(k).abs()).collect();
    let mut de: Vec<Vec<u16>> = Vec::with_capacity(v.len());
    for f in &filas {
        let im = mejor_de(&p);
        let (mut q, mut d) = (vec![0.0; m], vec![0u16; m]);
        for k in 0..m {
            let (mut b, mut bi) = (p[im] - SALTO, im);
            for (l, &x) in p.iter().enumerate() {
                let y = x - CAMBIA * pas * (k as f64 - l as f64).abs();
                if y > b { b = y; bi = l; }
            }
            q[k] = b + f.as_ref().map_or(0.0, |g| g[k] as f64);
            d[k] = bi as u16;
        }
        p = q;
        de.push(d);
    }
    let mut k = mejor_de(&p);
    let mut r = vec![0.0; v.len()];
    for i in (0..v.len()).rev() { r[i] = corre(k); k = de[i][k] as usize; }
    r
}

/// la letra con cada verso corrido lo suyo; el que acababa donde empieza el que sigue, sigue igual
pub fn corridos(v: &[Verso], d: &[f64]) -> Vec<Verso> {
    let mut r: Vec<Verso> = v.iter().zip(d).map(|(q, d)| Verso { ini: q.ini + d, fin: q.fin + d, palabras: q.palabras.clone(), sonidos: q.sonidos.clone(), silabas: q.silabas.clone(), idioma: q.idioma }).collect();
    for i in 0..r.len().saturating_sub(1) {
        if d[i] != d[i + 1] && (r[i].fin > r[i + 1].ini || (v[i].fin - v[i + 1].ini).abs() < 0.02) { r[i].fin = r[i + 1].ini.max(r[i].ini + 0.3); }
    }
    r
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

/// Alinea toda la letra (ya corrida) y compara cada verso con trozos de la misma letra de otros versos.
pub fn oye_todos(lp: &[f32], mx: &[f32], v: &[Verso]) -> Vec<Option<Oido>> {
    let l = letra(v, mx.len(), true);
    let mut r: Vec<Option<Oido>> = v.iter().map(|_| None).collect();
    let Some((st, en)) = alinea_toda(lp, mx, v, &l, true) else { return r };
    let c = alinea::Camino { st, en, puntos: 0.0 };
    let (todo, donde) = seguida(v);
    let mut n = vec![0usize; v.len()];
    for &(i, k, a, z) in &l.palabras {
        let o = r[i].get_or_insert_with(|| Oido { t: vec![f64::NAN; v[i].palabras.len()], ultimo: 0, fr: 0.0, gana: 0.0 });
        o.t[k] = c.st[a] as f64 * RES - sesgo(l.seq[a], v[i].idioma);
        o.fr += alinea::oido(lp, &l.seq, &c, a, z);
        o.ultimo = c.en[z - 1];
        n[i] += 1;
    }
    for i in 0..v.len() {
        if let Some(o) = &mut r[i] {
            o.fr /= n[i] as f64;
            o.gana = gana(lp, v, i, &todo, donde[i]);
        }
    }
    r
}

/// Lo que la red marca tarde (o temprano, negativo) el principio de una palabra segun con que sonido empieza (s; medido en 20 canciones).
fn sesgo(s: usize, i: Idioma) -> f64 {
    let n = crate::sonidos::SON.split('|').nth(s).unwrap_or("?");
    let vocal = n.starts_with(['a', 'e', 'i', 'o', 'u', 'æ', 'ɐ', 'ɑ', 'ɔ', 'ə', 'ɚ', 'ɛ', 'ɜ', 'ɪ', 'ʊ', 'ʌ']);
    match i {
        Idioma::En => match n { "s" | "ʃ" => 0.070, "t" | "tʃ" => 0.040, "k" | "f" => 0.028, _ if vocal => 0.037, _ => 0.014 },
        _ => if vocal || n == "s" { 0.018 } else { -0.016 },
    }
}

/// el verso contra otros pedazos de la letra en el mismo sitio: cuanto le gana al mejor
fn gana(lp: &[f32], v: &[Verso], i: usize, todo: &[usize], donde: usize) -> f64 {
    let propia = v[i].secuencia().0;
    // los rivales: otros pedazos de la letra, del mismo largo, sin pegarlos a ninguna hora
    let (largo, m) = (propia.len(), todo.len());
    let (de, hasta) = (v[i].ini - 0.3, v[i].fin + 0.3);
    let mide = |s: &[usize]| alinea::viterbi(lp, s, de, hasta).map(|c| c.puntos / s.len() as f64);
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
    if mejor == f64::MIN { 1.0 } else { mio - mejor }
}

/// toda la letra seguida (para sacar los rivales) y donde empieza cada verso en ella
fn seguida(v: &[Verso]) -> (Vec<usize>, Vec<usize>) {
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
/// cuantas muestras de la voz (22 050) tiene cada cuadro
pub const PORC: usize = 768;
/// lo fuerte que suena la voz en cada cuadro: es lo unico que hace falta de ella despues de las redes
pub fn fuerza(voz: &[f32]) -> Vec<f64> {
    debug_assert!(PORC == (RES * 22050.0).round() as usize);
    voz.chunks(PORC).map(|x| (x.iter().map(|&s| (s * s) as f64).sum::<f64>() / x.len() as f64).sqrt()).collect()
}

/// Donde deja de oirse el ultimo sonido del verso: mientras la voz siga, hasta `tope` (s).
pub fn acaba(fuerza: &[f64], primero: f64, ultimo: usize, tope: f64) -> f64 {
    let rms = |u: usize| fuerza.get(u).copied().unwrap_or(0.0);
    let mut nivel: Vec<f64> = ((primero / RES) as usize..=ultimo).map(rms).collect();
    nivel.sort_by(|a, b| a.total_cmp(b));
    let nivel = if nivel.is_empty() { 0.0 } else { nivel[nivel.len() * 3 / 4] };
    let piso = (nivel * 0.25).max(0.004);
    let mut u = ultimo + 1;
    let tope_u = ((tope / RES) as usize).min(ultimo + (6.0 / RES) as usize);
    while u < tope_u && rms(u) > piso { u += 1; }
    (u as f64 * RES).min(tope)
}
