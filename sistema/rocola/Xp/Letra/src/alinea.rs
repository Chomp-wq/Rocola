// El alineador: Viterbi de una secuencia de sonidos sobre una ventana de las probabilidades de la red
pub const RES: f64 = 256.0 / 22050.0 * 3.0;
pub const NC: usize = 72;
const INF: f64 = -1e18;
pub const ESP: usize = 69;
pub const BL: usize = 71;

pub struct Camino {
    /// cuadros (contados desde el principio de la cancion) en que empieza y acaba cada sonido
    pub st: Vec<usize>, pub en: Vec<usize>,
    /// puntaje del camino menos el maximo de cada cuadro
    pub puntos: f64,
}

/// Alinea `seq` entre los segundos `de` y `hasta`.
pub fn viterbi(lp: &[f32], seq: &[usize], de: f64, hasta: f64) -> Option<Camino> {
    let tl = lp.len() / NC;
    let a = ((de / RES) as i64).max(0) as usize;
    let z = tl.min(((hasta / RES) as i64 + 1).max(0) as usize);
    let ns = seq.len();
    if ns == 0 || z < a + ns + 2 { return None; }
    let tm = z - a;
    let s_ = 2 * ns + 1;
    if tm * s_ > 40_000_000 { return None; }
    crate::uso::respira();
    let at = |t: usize, c: usize| lp[(a + t) * NC + c] as f64;
    let mut v = vec![INF; s_];
    let mut nv = vec![0f64; s_];
    let mut opt = vec![0u8; tm * s_];
    v[0] = at(0, BL);
    v[1] = at(0, seq[0]);
    opt[1] = 1;
    for u in 1..tm {
        for s in 0..s_ {
            let mut m = v[s];
            let mut o = 0;
            let e;
            if s & 1 == 1 {
                let j = s >> 1;
                let c = v[s - 1];
                if c > m { m = c; o = 1; }
                if s > 1 { let c = v[s - 2]; if c > m { m = c; o = 2; } }
                e = at(u, seq[j]);
            } else {
                if s > 0 && v[s - 1] > m { m = v[s - 1]; o = 1; }
                e = at(u, BL);
            }
            nv[s] = if m > INF / 2.0 { m + e } else { INF };
            opt[u * s_ + s] = o;
        }
        v.copy_from_slice(&nv);
    }
    let mut s = if v[s_ - 1] >= v[s_ - 2] { s_ - 1 } else { s_ - 2 } as isize;
    let fin = v[s as usize];
    if fin < INF / 2.0 { return None; }
    let (mut st, mut en) = (vec![usize::MAX; ns], vec![usize::MAX; ns]);
    for u in (0..tm).rev() {
        if s & 1 == 1 {
            let j = (s >> 1) as usize;
            if en[j] == usize::MAX { en[j] = a + u; }
            st[j] = a + u;
        }
        s -= opt[u * s_ + s as usize] as isize;
        if s < 0 { break; }
    }
    if st[0] == usize::MAX { return None; }
    let mx: f64 = (0..tm).map(|u| (0..NC).fold(f64::MIN, |m, c| m.max(at(u, c)))).sum();
    Some(Camino { st, en, puntos: fin - mx })
}

/// que tanto «oye» la red los sonidos `j0..j1` donde quedaron (0: clarisimo)
pub fn oido(lp: &[f32], seq: &[usize], c: &Camino, j0: usize, j1: usize) -> f64 {
    let (mut sum, mut cnt) = (0.0, 0);
    for j in j0..j1 {
        for w in c.st[j]..=c.en[j] {
            let f = &lp[w * NC..(w + 1) * NC];
            sum += (f[seq[j]] - f.iter().fold(f32::MIN, |m, &x| m.max(x))) as f64;
            cnt += 1;
        }
    }
    if cnt == 0 { -9.0 } else { sum / cnt as f64 }
}

/// lo que se pide a `toda`: los sonidos de la cancion entera, en que cuadros puede sonar cada uno, donde deberia empezar cada verso
pub struct Pedido {
    pub seq: Vec<usize>,
    /// cuadros (incluidos) en que puede sonar cada sonido
    pub lo: Vec<usize>, pub hi: Vec<usize>,
    /// segundo en que deberia empezar (NaN: no se sabe)
    pub ancla: Vec<f64>,
    /// el espacio entre dos versos: ahi puede sonar cualquier cosa
    pub entre: Vec<bool>,
    pub d0: f64,
}
/// castigo por segundo de empezar un verso lejos de su hora
const K_TODA: f64 = 16.0;
/// cuanto cuesta por cuadro lo que suena entre versos (o antes del primero y despues del ultimo) y no esta en la letra
const COMODIN: f64 = 0.5;
/// cuanto cuesta pegar dos palabras sin espacio
const PEGADAS: f64 = 1.0;
/// cuanto cuesta por cuadro estar dentro de un verso: que las palabras no se estiren hasta el siguiente
const ESTIRA: f64 = 0.1;

/// el mejor sonido de cada cuadro
pub fn maximos(lp: &[f32]) -> Vec<f32> { lp.chunks_exact(NC).map(|f| f.iter().fold(f32::MIN, |m, &x| m.max(x))).collect() }

/// Viterbi de TODA la letra sobre toda la cancion, solo dentro de la banda que dejan `lo` y `hi`. Cuadro en que empieza y acaba cada sonido.
pub fn toda(lp: &[f32], mx: &[f32], p: &Pedido) -> Option<(Vec<usize>, Vec<usize>)> {
    let (tl, ns) = (lp.len() / NC, p.seq.len());
    if ns == 0 || tl < 2 { return None; }
    crate::uso::respira();
    let s_ = 2 * ns + 1;
    // la banda: estados [a, b) de cada cuadro (2j: blanco antes del sonido j; 2j+1: el sonido j)
    let (mut a, mut b, mut de) = (vec![0usize; tl], vec![0usize; tl], vec![0usize; tl + 1]);
    let (mut i, mut k) = (0, 0);
    for t in 0..tl {
        while i < ns - 1 && p.hi[i] < t { i += 1; }
        while k < ns - 1 && p.lo[k + 1] <= t { k += 1; }
        a[t] = 2 * i;
        b[t] = if k < ns - 1 { 2 * k + 3 } else { s_ };
        if t > 0 { a[t] = a[t].max(a[t - 1]); b[t] = b[t].max(b[t - 1]); }
        b[t] = b[t].max(a[t] + 1);
        de[t + 1] = de[t] + b[t] - a[t];
    }
    if de[tl] > 80_000_000 { return None; }
    let mut opt = vec![0u8; de[tl]];
    // con 4 lugares de mas a cada lado: los estados de fuera de la banda siempre valen INF
    let mut v = vec![INF; s_ + 8];
    let mut nv = vec![INF; s_ + 8];
    let cas = |j: usize, t: usize| if p.ancla[j].is_nan() { 0.0 } else { -K_TODA * ((t as f64 * RES - p.ancla[j]).abs() - p.d0).max(0.0) };
    for t in 0..tl {
        if t % 512 == 0 { crate::uso::respira(); }
        let f = &lp[t * NC..(t + 1) * NC];
        let (aa, bb) = (a[t], b[t]);
        let bl = f[BL] as f64;
        for s in aa..bb {
            let j = s >> 1;
            let (mut m, mut o) = (INF, 0u8);
            if t == 0 {
                if s == 0 { m = 0.0; } else if s == 1 { m = cas(0, 0); o = 1; }
            } else {
                m = v[s + 4];
                if s & 1 == 1 {
                    let cj = cas(j, t);
                    let c = v[s + 3] + cj;
                    if c > m { m = c; o = 1; }
                    if s > 1 { let c = v[s + 2] + cj; if c > m { m = c; o = 2; } }
                    if s > 3 && p.seq[j - 1] == ESP && !p.entre[j - 1] {
                        let c = v[s] + cj - PEGADAS;
                        if c > m { m = c; o = 4; }
                        let c = v[s + 1] + cj - PEGADAS;
                        if c > m { m = c; o = 3; }
                    }
                } else if s > 0 && v[s + 3] > m { m = v[s + 3]; o = 1; }
            }
            let e = if s & 1 == 1 {
                let x = f[p.seq[j]] as f64;
                if p.entre[j] { x.max(mx[t] as f64 - COMODIN) } else { x - ESTIRA }
            } else if s == 0 || s == s_ - 1 {
                // antes del primer verso y despues del ultimo tambien puede sonar voz que no esta en la letra
                bl.max(mx[t] as f64 - COMODIN)
            } else if !p.entre[j] && !p.entre[j - 1] { bl - ESTIRA } else { bl };
            nv[s + 4] = if m > INF / 2.0 { m + e } else { INF };
            opt[de[t] + s - aa] = o;
        }
        for x in 0..4 { nv[aa + x] = INF; nv[bb + 4 + x] = INF; }
        if t > 0 { for s in a[t - 1]..aa { nv[s + 4] = INF; } }
        std::mem::swap(&mut v, &mut nv);
    }
    let mut s = if v[s_ + 3] >= v[s_ + 2] { s_ - 1 } else { s_ - 2 };
    if v[s + 4] < INF / 2.0 { return None; }
    let (mut st, mut en) = (vec![usize::MAX; ns], vec![usize::MAX; ns]);
    for t in (0..tl).rev() {
        if s & 1 == 1 {
            let j = s >> 1;
            if en[j] == usize::MAX { en[j] = t; }
            st[j] = t;
        }
        let o = opt[de[t] + s - a[t]] as usize;
        if o > s { break; }
        s -= o;
    }
    Some((st, en))
}
