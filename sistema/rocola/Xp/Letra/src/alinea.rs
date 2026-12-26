// El alineador: Viterbi de una secuencia de sonidos sobre una ventana de las probabilidades de la red
pub const RES: f64 = 256.0 / 22050.0 * 3.0;
pub const NC: usize = 72;
const INF: f64 = -1e18;
pub const ESP: usize = 69;
const BL: usize = 71;

/// un ancla: el sonido `j` de la secuencia deberia empezar en el segundo `t`
pub struct Ancla { pub j: usize, pub t: f64 }
pub struct Camino {
    /// cuadros (contados desde el principio de la cancion) en que empieza y acaba cada sonido
    pub st: Vec<usize>, pub en: Vec<usize>,
    /// puntaje del camino menos el maximo de cada cuadro
    pub puntos: f64,
}

/// Alinea `seq` entre los segundos `de` y `hasta`. Cada ancla castiga empezar a mas de `d0` segundos de su tiempo.
pub fn viterbi(lp: &[f32], seq: &[usize], de: f64, hasta: f64, anclas: &[Ancla], d0: f64) -> Option<Camino> {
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
    let mut ancla = vec![None; ns];
    for x in anclas { ancla[x.j] = Some(x.t); }
    const K: f64 = 8.0;
    let cas = |j: usize, u: usize| ancla[j].map_or(0.0, |t| -K * (((a + u) as f64 * RES - t).abs() - d0).max(0.0));
    let mut v = vec![INF; s_];
    let mut nv = vec![0f64; s_];
    let mut opt = vec![0u8; tm * s_];
    v[0] = at(0, BL);
    v[1] = at(0, seq[0]) + cas(0, 0);
    opt[1] = 1;
    for u in 1..tm {
        for s in 0..s_ {
            let mut m = v[s];
            let mut o = 0;
            let e;
            if s & 1 == 1 {
                let j = s >> 1;
                let cj = cas(j, u);
                let c = v[s - 1] + cj;
                if c > m { m = c; o = 1; }
                if s > 1 { let c = v[s - 2] + cj; if c > m { m = c; o = 2; } }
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
