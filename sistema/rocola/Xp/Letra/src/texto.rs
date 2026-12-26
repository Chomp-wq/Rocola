// De la letra como llega (LRCLIB o la del MP3) a las palabras que suenan: marcas que no se cantan, numeros en palabras e idioma.
use crate::sonidos;

#[derive(Clone, Copy, PartialEq, Debug)]
pub enum Idioma { Es, En, Otro }
impl Idioma {
    pub fn nombre(self) -> &'static str { match self { Idioma::Es => "es", Idioma::En => "en", Idioma::Otro => "otro" } }
}

/// marcas que dicen como va la cancion; solo cuentan dentro de parentesis o corchetes
const MARCAS: [&str; 16] = ["coro", "chorus", "estribillo", "verso", "verse", "intro", "outro", "puente", "bridge", "instrumental", "solo", "refrain", "hook", "precoro", "prechorus", "bis"];

fn limpia(t: &str) -> String { t.to_lowercase().replace(['’', '`', '´'], "'").chars().filter(|c| c.is_alphanumeric() || *c == '\'').collect() }

/// una por cada palabra del renglon (partido por espacios): lo que se canta de ella, o nada (marcas, signos, «x2», «♪»)
pub fn palabras(verso: &str) -> Vec<String> {
    let mut r = Vec::new();
    let (mut hondo, mut callado) = (0i32, false);
    for t in verso.split_whitespace() {
        let abre = t.matches(['(', '[', '{']).count() as i32;
        let cierra = t.matches([')', ']', '}']).count() as i32;
        let w = limpia(t);
        if hondo == 0 && abre > 0 { callado = MARCAS.contains(&w.as_str()) || w.starts_with('x') && w[1..].parse::<u32>().is_ok(); }
        let dentro = hondo > 0 || abre > 0;
        hondo = (hondo + abre - cierra).max(0);
        let veces = w.len() > 1 && (w.strip_prefix('x').or_else(|| w.strip_suffix('x'))).is_some_and(|n| !n.is_empty() && n.bytes().all(|c| c.is_ascii_digit()));
        r.push(if veces || (dentro && callado) || !w.chars().any(|c| c.is_alphanumeric()) { String::new() } else { w });
        if hondo == 0 { callado = false; }
    }
    r
}

const ES: &str = "que de la el en y los se del las un por con para una su al lo como más mas pero sus le ya o este sí si porque esta entre cuando muy sin sobre también me hasta hay donde quien desde todo nos todos uno les ni otros ese eso ellos esto mí antes qué yo otro otra él tanto esa estos mucho nada cual poco ella estar algo nosotros mi mis tú tu tus te ti amor quiero corazón corazon vida estoy eres soy tengo nunca siempre noche bien voy vas va así asi ay hoy aunque sólo solo contigo conmigo dime quiere puedo sé fue era ser está estás";
const EN: &str = "the and you i to a me my it in is that of your for on be with we so don't dont all love just like know what can but when no i'm im oh now get got up out if she he they her this not are was do have from one time baby can't cant yeah feel never want wanna gonna it's you're there here how our his him will would let see take go make down way been who why where been am then more some day night heart";
const FR: &str = "je tu il elle nous vous ils le la les un une des et est que qui ne pas dans pour sur avec mon ma mes ton ta c'est j'ai moi toi au ce cette mais comme tout suis plus où ça j'suis d'un d'une l'amour jamais toujours rien quand bien sans aux du de en se on y t'es j'me qu'on";
const DE: &str = "ich du er sie es wir ihr der die das und ist nicht ein eine mit zu den dem auf für von mein dein mich dich auch aber wenn wie so noch nur ja nein bin bist war mir dir uns kein keine immer mehr doch schon hier alles nichts im am was wo man hat habe sind";
const PT: &str = "não eu você voce uma um com para que meu minha seu sua mais mas ela ele isso esse nos na no do da dos das é são tô pra tem muito também quando em os as o e se por coração amor vou nunca sempre tudo nada quero";
const IT: &str = "che non per una un il lo la gli sono mi ti ci più come ma se io tu lei lui questo quella nel della dei anche solo amore sei è perché cosa così mio mia tuo tua con di e le";

/// puntos de cada idioma; la palabra que esta en varios se reparte entre ellos. Tambien cuantas son solo de uno.
fn puntos(ws: &[String]) -> ([f64; 6], [u32; 6]) {
    let listas: Vec<std::collections::HashSet<&str>> = [ES, EN, FR, DE, PT, IT].iter().map(|l| l.split(' ').collect()).collect();
    let (mut p, mut solo) = ([0.0; 6], [0u32; 6]);
    for w in ws.iter().filter(|w| !w.is_empty()) {
        let en: Vec<usize> = (0..6).filter(|&k| listas[k].contains(w.as_str())).collect();
        for &k in &en { p[k] += 1.0 / en.len() as f64; }
        if en.len() == 1 { solo[en[0]] += 1; }
        if w.contains(['ñ', '¿', '¡']) { p[0] += 1.0; }
        if w.contains(['ã', 'õ']) { p[4] += 1.5; }
        if w.contains(['ß', 'ä', 'ö']) { p[3] += 1.0; }
        if w.contains(['ç', 'œ', 'ê', 'è']) { p[2] += 0.7; }
    }
    (p, solo)
}

/// el idioma de la cancion y el de cada verso
pub fn idiomas(versos: &[Vec<String>]) -> (Idioma, Vec<Idioma>) {
    let todo: Vec<String> = versos.concat();
    let (p, _) = puntos(&todo);
    let max = p.iter().fold(0.0f64, |a, &x| a.max(x));
    let cantadas = todo.iter().filter(|w| !w.is_empty()).count();
    let otra_escritura = todo.iter().flat_map(|w| w.chars()).filter(|&c| c.is_alphabetic() && c as u32 >= 0x370).count();
    let toda: usize = todo.iter().map(|w| w.chars().count()).sum();
    let cancion = if otra_escritura * 3 > toda.max(1) { Idioma::Otro }
        else if max == 0.0 || (max < 0.04 * cantadas as f64 && cantadas > 30) { if cantadas > 30 { Idioma::Otro } else { Idioma::Es } }
        else if p[0] >= max { Idioma::Es }
        else if p[1] >= max { Idioma::En }
        else { Idioma::Otro };
    let cada = versos.iter().map(|v| {
        let (_, s) = puntos(v);
        match cancion {
            Idioma::Es if s[1] >= 2 && s[0] == 0 => Idioma::En,
            Idioma::En if s[0] >= 2 && s[1] == 0 => Idioma::Es,
            x => x,
        }
    }).collect();
    (cancion, cada)
}

fn numero_es(n: u64) -> String {
    const U: [&str; 30] = ["cero", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve", "diez", "once", "doce", "trece", "catorce", "quince", "dieciséis", "diecisiete", "dieciocho", "diecinueve", "veinte", "veintiuno", "veintidós", "veintitrés", "veinticuatro", "veinticinco", "veintiséis", "veintisiete", "veintiocho", "veintinueve"];
    const D: [&str; 10] = ["", "", "", "treinta", "cuarenta", "cincuenta", "sesenta", "setenta", "ochenta", "noventa"];
    const C: [&str; 10] = ["", "ciento", "doscientos", "trescientos", "cuatrocientos", "quinientos", "seiscientos", "setecientos", "ochocientos", "novecientos"];
    match n {
        0..=29 => U[n as usize].into(),
        30..=99 => if n % 10 == 0 { D[n as usize / 10].into() } else { format!("{} y {}", D[n as usize / 10], U[n as usize % 10]) },
        100 => "cien".into(),
        101..=999 => if n % 100 == 0 { C[n as usize / 100].into() } else { format!("{} {}", C[n as usize / 100], numero_es(n % 100)) },
        _ => {
            let m = if n / 1000 == 1 { "mil".to_string() } else { format!("{} mil", numero_es(n / 1000)) };
            if n % 1000 == 0 { m } else { format!("{m} {}", numero_es(n % 1000)) }
        }
    }
}
fn numero_en(n: u64) -> String {
    const U: [&str; 20] = ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen"];
    const D: [&str; 10] = ["", "", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety"];
    let dos = |n: u64| if n < 20 { U[n as usize].to_string() } else if n % 10 == 0 { D[n as usize / 10].into() } else { format!("{} {}", D[n as usize / 10], U[n as usize % 10]) };
    match n {
        0..=99 => dos(n),
        // los años se dicen de dos en dos
        1100..=1999 | 2010..=2099 if n % 100 >= 10 => format!("{} {}", dos(n / 100), dos(n % 100)),
        100..=999 => if n % 100 == 0 { format!("{} hundred", U[n as usize / 100]) } else { format!("{} hundred {}", U[n as usize / 100], dos(n % 100)) },
        _ => if n % 1000 == 0 { format!("{} thousand", numero_en(n / 1000)) } else { format!("{} thousand {}", numero_en(n / 1000), numero_en(n % 1000)) },
    }
}
/// parte la palabra en letras y numeros, y los numeros los dice
fn dichas(w: &str, i: Idioma) -> Vec<String> {
    if !w.chars().any(|c| c.is_ascii_digit()) { return vec![w.into()]; }
    let mut r = Vec::new();
    let mut ini = 0;
    let c: Vec<char> = w.chars().collect();
    for k in 1..=c.len() {
        if k == c.len() || c[k].is_ascii_digit() != c[ini].is_ascii_digit() {
            let s: String = c[ini..k].iter().collect();
            if c[ini].is_ascii_digit() {
                match s.parse::<u64>() {
                    Ok(n) if n < 1_000_000 => r.extend((if i == Idioma::En { numero_en(n) } else { numero_es(n) }).split(' ').map(String::from)),
                    _ => {}
                }
            } else { r.push(s); }
            ini = k;
        }
    }
    r
}

/// los sonidos (numeros de la tabla del modelo) de una palabra ya limpia; vacio: no se canta
pub fn son(w: &str, i: Idioma) -> Vec<usize> {
    let mut v = Vec::new();
    for d in dichas(w, i) {
        if d.is_empty() { continue; }
        if i == Idioma::En { v.extend(sonidos::Ingles::en(&d).iter().map(|s| sonidos::id(s))); }
        else { v.extend(sonidos::es(&d).iter().map(|s| sonidos::id(s))); }
    }
    v
}
/// silabas a ojo, con los numeros ya dichos
pub fn silabas(w: &str, i: Idioma) -> usize { dichas(w, i).iter().map(|d| sonidos::sil(d)).sum::<usize>().max(1) }
