// LO QUE YA SE OYO DE LA ULTIMA CANCION (la 67): si la rocola vuelve a preguntar por el mismo sonido y por los mismos pedazos (otra version de la letra,
// otra duracion), las dos redes no se vuelven a correr: sus salidas se leen de un archivo en RUN (memoria) que la rocola nombra en ROCOLA_LETRA_OIDO. Sin la
// variable no se lee ni se escribe nada. La clave lleva el programa, el sonido entero y que pedazos se oyeron: si algo cambia, se oye otra vez, y lo que sale es
// bit a bit lo mismo.
use std::io::{Read, Write};

/// una cancion de unos 8 minutos; las mas largas no se guardan
const TOPE: usize = 48 << 20;

fn mete(h: &mut u64, x: u64) { *h = (*h ^ x).wrapping_mul(0x100_0000_01b3).rotate_left(29); }
fn sitio() -> Option<std::ffi::OsString> { std::env::var_os("ROCOLA_LETRA_OIDO").filter(|s| !s.is_empty()) }

/// None: no hay donde guardar
pub fn clave(audio: &[f32], voz: &[bool], letra: &[bool]) -> Option<[u64; 4]> {
    sitio()?;
    let (mut a, mut b) = (0xcbf2_9ce4_8422_2325u64, 0x9e37_79b9_7f4a_7c15u64);
    // (el programa: uno nuevo no usa lo que oyo el de antes)
    let m = std::fs::metadata("/proc/self/exe").ok()?;
    mete(&mut a, m.len());
    mete(&mut a, m.modified().ok()?.duration_since(std::time::UNIX_EPOCH).ok()?.as_nanos() as u64);
    for (i, x) in audio.iter().enumerate() { mete(if i & 1 == 0 { &mut a } else { &mut b }, x.to_bits() as u64); }
    for m in [voz, letra] {
        mete(&mut b, m.len() as u64);
        for &q in m { mete(&mut b, q as u64); }
    }
    Some([audio.len() as u64, voz.len() as u64, a, b])
}

fn cuantos(f: &mut impl Read, n: usize) -> Option<Vec<f32>> {
    let mut b = vec![0u8; n * 4];
    f.read_exact(&mut b).ok()?;
    Some(b.chunks_exact(4).map(|c| f32::from_le_bytes([c[0], c[1], c[2], c[3]])).collect())
}

/// (probabilidades, voz) si es lo mismo que la vez de antes
pub fn lee(c: &[u64; 4]) -> Option<(Vec<f32>, Vec<f32>)> {
    let mut f = std::fs::File::open(sitio()?).ok()?;
    let mut cab = [0u8; 48];
    f.read_exact(&mut cab).ok()?;
    let n = |i: usize| u64::from_le_bytes(cab[i * 8..i * 8 + 8].try_into().unwrap());
    if (0..4).any(|i| n(i) != c[i]) { return None; }
    let (nl, nv) = (n(4) as usize, n(5) as usize);
    // (los tamanos que salen de ese sonido: 72 probabilidades por cuadro y la voz a la mitad)
    if nv != c[0] as usize / 2 || nl != (nv / 256 + 1) / 3 * 72 || (nl + nv) * 4 > TOPE || f.metadata().ok()?.len() != 48 + 4 * (nl + nv) as u64 { return None; }
    Some((cuantos(&mut f, nl)?, cuantos(&mut f, nv)?))
}

/// el de paso
fn paso(s: &std::ffi::OsStr) -> std::ffi::OsString { let mut t = s.to_owned(); t.push(".t"); t }
/// no era lo mismo: lo de antes (y uno a medias, si lo cortaron al escribir) se quita ANTES de oir, para no ocupar memoria mientras corren las redes
pub fn quita() { if let Some(s) = sitio() { for f in [&paso(&s), &s] { let _ = std::fs::remove_file(f); } } }

pub fn guarda(c: &[u64; 4], lp: &[f32], voz: &[f32]) {
    let Some(s) = sitio() else { return };
    if (lp.len() + voz.len()) * 4 > TOPE { return; }
    let t = paso(&s);
    let escribe = || -> std::io::Result<()> {
        let mut f = std::io::BufWriter::with_capacity(1 << 16, std::fs::File::create(&t)?);
        for x in c.iter().copied().chain([lp.len() as u64, voz.len() as u64]) { f.write_all(&x.to_le_bytes())?; }
        for x in lp.iter().chain(voz) { f.write_all(&x.to_le_bytes())?; }
        f.flush()?;
        std::fs::rename(&t, &s)
    };
    if escribe().is_err() { let _ = std::fs::remove_file(&t); }
}
