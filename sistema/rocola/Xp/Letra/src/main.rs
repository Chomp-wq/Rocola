// rocola-letra: pone la hora a cada palabra de la letra oyendo la cancion (todo dentro del ejecutable; el unico archivo es el de oido.rs, si la rocola lo pide).
mod alinea;
mod cancion;
mod ent16;
mod entrada;
mod fft;
mod gemm;
mod oido;
mod pesos;
mod red;
mod relleno;
mod sonidos;
mod texto;
mod uso;
mod vx;
mod wino;

use alinea::RES;
use cancion::{Oido, Verso};
use std::io::Write;
use vx::{F4, F8, Vx};

/// sube cuando cambian los resultados
const ALGORITMO: u32 = 2;

// La letra que no es: cada verso se compara, en su sitio, contra otros pedazos de la misma letra (cancion::oye). Con la letra de
// otra cancion casi ningun verso les gana; con la buena, la mayoria. Umbrales escogidos con pruebas/canciones.py.
/// parte de los versos que tienen que ganarles a sus rivales para tocar la cancion
const PARTE_GANADA: f64 = 0.32;
/// si casi todos los versos dicen el mismo desfase, la letra es la de la cancion aunque gane menos (letras con versos cambiados)
const ACUERDO: f64 = 0.50;
const PARTE_CON_ACUERDO: f64 = 0.10;
const VERSOS_ACUERDO: usize = 12;
/// y si cada verso dice una cosa, tienen que ganar muchos mas (la unica letra ajena de 1520 que pasaba: 0,15 de acuerdo y 0,43 ganados)
const SIN_ACUERDO: f64 = 0.20;
const PARTE_SIN_ACUERDO: f64 = 0.50;
/// y que la red oiga algo (mediana de «fr»; 0: clarisimo); una letra muy corta no da para comparar y se le pide mas
const FR_CANCION: f64 = -4.5;
const FR_CORTA: f64 = -2.8;
const VERSOS_CORTA: usize = 6;
/// un verso suelto no se toca si casi no se oye o si otro pedazo de la letra se oye bastante mejor en su sitio
const FR_VERSO: f64 = -8.0;
const GANA_VERSO: f64 = -3.0;
const CON_MARGEN: f64 = 5.0;
/// cuanto mas de acuerdo tienen que quedar los versos para correr cada uno lo suyo y no todos lo mismo
const MAS_ACUERDO: f64 = 0.10;
/// ningun verso se mueve mas que el desfase y esto (un poco menos que MoverMaxS de RocolaOs.LetraIa.cs, que si no tira la cancion entera)
const MOVER_MAX: f64 = 4.9;

extern "C" {
    fn setpriority(que: i32, quien: u32, prio: i32) -> i32;
    fn getpriority(que: i32, quien: u32) -> i32;
    fn prctl(op: i32, a: u64, b: u64, c: u64, d: u64) -> i32;
    fn syscall(n: i64, a: i64, b: i64, c: i64) -> i64;
    fn setrlimit(cual: i32, tope: *const [u64; 2]) -> i32;
}
const MEMORIA_MAX: u64 = 768 << 20;
fn modesto() {
    unsafe {
        // al fondo: la prioridad del hilo de la rocola que lo abre (nice_fondo, 10 desde la 67). En 19, con dos de esos hilos ocupados se quedaba sin turno
        // (hasta la 66 todos iban en 19). Si quien lo abre no es de fondo, 19
        if getpriority(0, 0) < 5 { setpriority(0, 0, 19); }
        syscall(251, 1, 0, 3 << 13); // ioprio_set: disco solo cuando nadie lo quiere
        prctl(1, 9, 0, 0, 0); // PR_SET_PDEATHSIG = SIGKILL
        // RLIMIT_AS: si algo pidiera memoria sin fin se cierra este programa, no la rocola (20 minutos de cancion usan 471 MB)
        setrlimit(9, &[MEMORIA_MAX, MEMORIA_MAX]);
    }
}
/// la memoria que mas llego a ocupar (getrusage no sirve: hereda la de quien abrio el programa)
fn memoria_mb() -> u64 {
    std::fs::read_to_string("/proc/self/status").unwrap_or_default().lines().find(|l| l.starts_with("VmHWM")).and_then(|l| l.split_whitespace().nth(1)?.parse::<u64>().ok()).unwrap_or(0) / 1024
}

struct Sale { mult: &'static str, usa: bool, porque: &'static str, idioma: texto::Idioma, desfase: f64, t: Vec<Vec<f64>>, fin: Vec<f64>, u: Vec<bool>, seg: Vec<f64> }

#[cfg(feature = "pruebas")]
fn de_prueba(n: &str) -> Option<String> { std::env::var(n).ok() }

/// ¿se oye en el segundo s? Solo donde hay letra, con margen para correrla
fn hace(v: &[Verso], s: f64) -> bool {
    (cfg!(feature = "pruebas") && std::env::var_os("ROCOLA_LETRA_TODO").is_some()) || v.iter().any(|q| s >= q.ini - CON_MARGEN && s <= q.fin + CON_MARGEN)
}
/// los cuadros de la red de la voz que hacen falta
fn cuadros_voz(n: usize, v: &[Verso]) -> Vec<bool> { (0..n / red::HOP + 1).map(|t| hace(v, t as f64 * red::HOP as f64 / 44100.0)).collect() }

/// Las dos redes: de la cancion (mono, 44 100) a las probabilidades de cada sonido, y la voz separada (22 050)
unsafe fn redes<V: Vx>(x: Vec<f32>, v: &[Verso]) -> (Vec<f32>, Vec<f32>) {
    let quiere = cuadros_voz(x.len(), v);
    let voz = {
        let p = pesos::Pesos::abre(pesos::VOZ);
        let r = red::Voz::new::<V>(&p);
        drop(p);
        r.voz::<V>(x, &quiere)
    };
    let p = pesos::Pesos::abre(pesos::LETRA);
    let r = red::Letra::new::<V>(&p);
    drop(p);
    let (lp, _) = r.corre::<V>(&voz, |t| hace(v, t as f64 * RES));
    (lp, voz)
}
#[target_feature(enable = "avx")]
unsafe fn redes8(x: Vec<f32>, v: &[Verso]) -> (Vec<f32>, Vec<f32>) { redes::<F8>(x, v) }
#[target_feature(enable = "avx")]
unsafe fn redes4(x: Vec<f32>, v: &[Verso]) -> (Vec<f32>, Vec<f32>) { redes::<F4>(x, v) }

/// en Piledriver (el A4, familia 15h) 256 bits no rinden mas que 128
fn angosto() -> bool {
    #[allow(unused_unsafe)]
    unsafe {
        let v = std::arch::x86_64::__cpuid(0);
        let f = std::arch::x86_64::__cpuid(1).eax;
        v.ebx == 0x6874_7541 && ((f >> 8) & 15) + ((f >> 20) & 255) == 0x15
    }
}

fn trabaja(p: entrada::Pedido) -> String {
    let n = p.versos.len();
    let palabras: Vec<Vec<String>> = p.versos.iter().map(|v| texto::palabras(&v.texto)).collect();
    let (idioma, cada) = texto::idiomas(&palabras);
    let mut v: Vec<Verso> = p.versos.iter().zip(palabras).zip(cada).map(|((v, w), i)| Verso::nuevo(v.ini, v.fin, w, i)).collect();
    let llego: Vec<f64> = p.versos.iter().map(|q| q.ini).collect();
    cancion::arregla(&mut v);
    let mut s = Sale { mult: "-", usa: false, porque: "bien", idioma, desfase: 0.0, t: Vec::new(), fin: Vec::new(), u: vec![false; n], seg: vec![0.0; n] };
    for q in &v {
        let (t, f) = cancion::estimado(q);
        s.t.push(t);
        s.fin.push(f);
    }
    let cantados = v.iter().filter(|q| q.sonidos.iter().any(|s| !s.is_empty())).count();
    let audio = p.audio;
    let fuerza = (audio.iter().map(|&x| (x * x) as f64).sum::<f64>() / audio.len().max(1) as f64).sqrt();
    if p.larga { s.porque = "demasiado-larga"; }
    else if cantados == 0 { s.porque = "sin-letra"; }
    else if idioma == texto::Idioma::Otro { s.porque = "otro-idioma"; }
    else if audio.len() < 44100 || fuerza < 0.001 { s.porque = "sin-sonido"; }
    else { oye_todo(audio, &v, &llego, &mut s); }
    escribe(&s, &v, cantados)
}

fn oye_todo(audio: Vec<f32>, v: &[Verso], llego: &[f64], s: &mut Sale) {
    #[allow(unused_mut)]
    let (mut lp, mut fuerza): (Vec<f32>, Vec<f64>) = (Vec::new(), Vec::new());
    #[cfg(feature = "pruebas")]
    if let Some(f) = de_prueba("ROCOLA_LETRA_LP_LEE") {
        let lee = |f: &str| std::fs::read(f).map(|b| b.chunks_exact(4).map(|c| f32::from_le_bytes(c.try_into().unwrap())).collect::<Vec<f32>>());
        lp = lee(&f).unwrap();
        fuerza = cancion::fuerza(&lee(&format!("{f}.voz")).unwrap_or_else(|_| vec![0.0; audio.len() / 2]));
    }
    if lp.is_empty() {
        #[allow(unused_mut)]
        let mut ancho4 = angosto();
        #[cfg(feature = "pruebas")]
        if let Some(a) = de_prueba("ROCOLA_LETRA_ANCHO") { ancho4 = a == "4"; }
        // (lo mismo que la vez de antes: el mismo sonido y los mismos pedazos que oirian las dos redes; no se vuelven a correr)
        let clave = oido::clave(&audio, &cuadros_voz(audio.len(), v), &red::trozos_letra(audio.len() / 2, |t| hace(v, t as f64 * RES)));
        if let Some(x) = clave.as_ref().and_then(oido::lee) {
            (lp, fuerza) = x;
        } else {
            oido::quita();
            let voz;
            s.mult = ent16::escoge();   // (solo si de verdad se hacen cuentas: con lo ya oido queda «-»)
            (lp, voz) = unsafe { if ancho4 { redes4(audio, v) } else { redes8(audio, v) } };
            fuerza = cancion::fuerza(&voz);
            if let Some(c) = &clave { oido::guarda(c, &lp, &fuerza); }
            #[cfg(feature = "pruebas")]
            if let Some(f) = de_prueba("ROCOLA_LETRA_LP_GUARDA") {
                std::fs::write(format!("{f}.voz"), voz.iter().flat_map(|x| x.to_le_bytes()).collect::<Vec<u8>>()).unwrap();
                std::fs::write(f, lp.iter().flat_map(|x| x.to_le_bytes()).collect::<Vec<u8>>()).unwrap();
            }
        }
    }
    let mx = alinea::maximos(&lp);
    let origen = v;
    let (desfase, mut acuerdo) = cancion::desfase(&lp, &mx, v);
    let mut d = vec![desfase; v.len()];
    if acuerdo < ACUERDO {
        // los versos no dicen todos lo mismo: ¿la letra se va corriendo, o es de otra version?
        let mut c = cancion::camino(&lp, &mx, v);
        let (mas, ac) = cancion::desfase(&lp, &mx, &cancion::corridos(v, &c));
        if ac > acuerdo + MAS_ACUERDO { for x in c.iter_mut() { *x += mas; } d = c; acuerdo = ac; }
    }
    let movidos = cancion::corridos(v, &d);
    d.sort_by(|a, b| a.total_cmp(b));
    s.desfase = d[d.len() / 2];
    let v: &[Verso] = &movidos;
    let o: Vec<Option<Oido>> = cancion::oye_todos(&lp, &mx, v);
    let cantado = |i: usize| v[i].sonidos.iter().any(|s| !s.is_empty());
    let mut frs: Vec<f64> = (0..v.len()).filter(|&i| cantado(i)).map(|i| o[i].as_ref().map_or(-9.0, |x| x.fr)).collect();
    frs.sort_by(|a, b| a.total_cmp(b));
    let n = frs.len();
    let mediana = (frs[(n - 1) / 2] + frs[n / 2]) * 0.5;
    let ganados = o.iter().flatten().filter(|x| x.gana > 0.0).count() as f64 / n as f64;
    let parte = if n >= VERSOS_ACUERDO && acuerdo >= ACUERDO { PARTE_CON_ACUERDO } else if n >= VERSOS_CORTA && acuerdo < SIN_ACUERDO { PARTE_SIN_ACUERDO } else { PARTE_GANADA };
    s.porque = if mediana < if n < VERSOS_CORTA { FR_CORTA } else { FR_CANCION } { "no-se-oye" } else if ganados < parte { "letra-no-coincide" } else { "bien" };
    s.usa = s.porque == "bien";
    #[cfg(feature = "pruebas")]
    if de_prueba("ROCOLA_LETRA_DATOS").is_some() {
        eprintln!("CANCION {mediana:.3} {ganados:.3} {acuerdo:.3}");
        for (i, x) in o.iter().enumerate() {
            if let Some(x) = x {
                eprintln!("DATO {i} {:.4} {:.4} {} {}", x.fr, x.gana, v[i].sonidos.iter().map(|p| p.len()).sum::<usize>(), x.t.iter().map(|t| format!("{t:.3}")).collect::<Vec<_>>().join(","));
            }
        }
    }
    for (i, x) in o.iter().enumerate() {
        let (est, fin_est) = cancion::estimado(&v[i]);
        let usa = s.usa && x.as_ref().is_some_and(|x| x.fr >= FR_VERSO && x.gana >= GANA_VERSO);
        s.u[i] = usa;
        if let Some(x) = x { s.seg[i] = x.fr.exp().clamp(0.0, 1.0); }
        match x {
            Some(x) if usa => {
                s.t[i] = x.t.clone();
                s.fin[i] = x.ultimo as f64 * RES; // se alarga despues, ya sabiendo donde empieza el siguiente
            }
            _ => { s.t[i] = est; s.fin[i] = fin_est; }
        }
    }
    let primero = |t: &[f64]| t.iter().cloned().find(|x| x.is_finite());
    // la rocola no acepta un verso que se fue mas lejos que esto (ni que empiece antes que el anterior): ese verso no se da, la cancion si
    let mut ant = 0.0f64;
    for i in 0..v.len() {
        if !s.u[i] { continue; }
        let a = primero(&s.t[i]).unwrap_or(v[i].ini);
        if (a - llego[i]).abs() > s.desfase.abs() + MOVER_MAX { s.u[i] = false; (s.t[i], s.fin[i]) = cancion::estimado(&v[i]); continue; }
        if a < ant { for x in s.t[i].iter_mut().filter(|x| x.is_finite()) { *x = x.max(ant); } }
        ant = ant.max(a);
    }
    for i in 0..v.len() {
        if !s.u[i] { continue; }
        let sig = (i + 1..v.len()).find_map(|k| primero(&s.t[k]));
        let (a, ultimo) = (primero(&s.t[i]).unwrap_or(v[i].ini), o[i].as_ref().unwrap().ultimo);
        let tope = sig.map_or(f64::MAX, |x| x);
        let mut f = cancion::acaba(&fuerza, a, ultimo, tope);
        // (el que sigue, si no se oyo, puede venir con hora de despues del final de la cancion)
        if let Some(x) = sig { if x - f < 0.3 && x > a { f = x.min(mx.len() as f64 * RES).max(f); } }
        s.fin[i] = f;
    }
    if s.usa && !s.u.iter().any(|&u| u) { s.usa = false; s.porque = "no-se-oye"; }
    // si la cancion no se toca, los estimados quedan con los tiempos que llegaron
    if !s.usa {
        for (i, q) in origen.iter().enumerate() { (s.t[i], s.fin[i]) = cancion::estimado(q); }
        s.desfase = 0.0;
    }
}

fn escribe(s: &Sale, v: &[Verso], cantados: usize) -> String {
    let usados = s.u.iter().filter(|&&u| u).count();
    let mut seg: Vec<f64> = s.seg.iter().cloned().filter(|&x| x > 0.0).collect();
    seg.sort_by(|a, b| a.total_cmp(b));
    let seguridad = if seg.is_empty() { 0.0 } else { seg[seg.len() / 2] };
    let mut r = format!("OK idioma={} usa={} seguridad={:.3} desfase={:.2} renglones={}/{} cpu={:.2} memoria={} mult={} porque={}\n",
        s.idioma.nombre(), s.usa as u8, seguridad, s.desfase, usados, cantados.max(v.len()), uso::cpu(), memoria_mb(), s.mult, s.porque);
    for i in 0..v.len() {
        // las que no se cantan toman la hora de la que sigue (o de la anterior); y que siempre vayan creciendo
        let mut t = s.t[i].clone();
        let fin = s.fin[i];
        let mut sig = f64::NAN;
        for x in t.iter_mut().rev() { if x.is_finite() { sig = *x; } else { *x = sig; } }
        let mut ant = -1.0f64;
        r += &format!("{i} {} {:.3}", s.u[i] as u8, s.seg[i]);
        for x in t.iter_mut() {
            if !x.is_finite() { *x = if ant < 0.0 { v[i].ini } else { ant }; }
            *x = x.max(0.0).max(ant + 0.01);
            ant = *x;
            r += &format!(" {x:.3}");
        }
        r += &format!(" {:.3}\n", fin.max(0.0).max(ant + 0.01));
    }
    r
}

fn main() {
    let a: Vec<String> = std::env::args().collect();
    match a.get(1).map(|s| s.as_str()) {
        Some("--version") => println!("rocola-letra {ALGORITMO}"),
        Some("--relleno") => std::process::exit(relleno::corre(a.get(2).and_then(|n| n.parse().ok()).unwrap_or(1))),
        Some("--mide") => {
            std::panic::set_hook(Box::new(|p| {
                eprintln!("rocola-letra: fallo interno: {}", p.to_string().replace('\n', " "));
                std::process::exit(1);
            }));
            modesto();
            uso::fija(100);
            let r = entrada::lee().map(|p| { uso::fija(p.uso); trabaja(p) });
            match r {
                Ok(t) => {
                    let mut o = std::io::stdout().lock();
                    if o.write_all(t.as_bytes()).and_then(|_| o.flush()).is_err() { std::process::exit(1); }
                }
                Err(e) => { eprintln!("rocola-letra: {e}"); std::process::exit(1); }
            }
        }
        _ => std::process::exit(2),
    }
}
