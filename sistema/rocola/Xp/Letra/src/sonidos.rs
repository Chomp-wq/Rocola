// Letra -> sonidos del modelo: espanol por regla (hecha de cero sobre la ortografia) e ingles con el diccionario CMU.
pub const SON: &str = "a|aɪ|aʊ|b|d|dʒ|e|ee|eɪ|eː|f|h|i|iː|j|k|l|m|n|o|oʊ|oː|p|r|s|ss|t|ts|tʃ|tː|u|uː|v|w|x|y|z|æ|ç|ð|ŋ|ɐ|ɑː|ɑːɹ|ɑ̃|ɔ|ɔː|ɔ̃|ə|ɚ|ɛ|ɛ̃|ɜ|ɜː|ɡ|ɣ|ɪ|ɲ|ɹ|ɾ|ʁ|ʃ|ʊ|ʊɹ|ʌ|ʒ|ʝ|β|θ| ";
pub fn id(s: &str) -> usize { SON.split('|').position(|x| x == s).unwrap_or(70) }
fn acento(c: char) -> char { match c { 'á' => 'a', 'é' => 'e', 'í' => 'i', 'ó' => 'o', 'ú' => 'u', x => x } }
fn vo(c: char) -> bool { "aeiou".contains(c) }
pub fn es(pal: &str) -> Vec<&'static str> {
    let w: Vec<char> = pal.to_lowercase().chars().filter(|c| c.is_alphabetic())
        .map(|c| match c { 'à' => 'a', 'è' => 'e', 'ì' => 'i', 'ò' => 'o', 'ù' => 'u', 'â' => 'a', 'ê' => 'e', 'î' => 'i', 'ô' => 'o', 'û' => 'u', 'ç' => 's', x => x }).collect();
    if w.is_empty() { return vec![]; }
    if w == ['y'] { return vec!["i"]; }
    if w == ['m', 'u', 'y'] { return vec!["m", "u", "j"]; }
    let n = w.len();
    let mut o: Vec<&'static str> = Vec::new();
    let mut i = 0;
    while i < n {
        let c = w[i];
        let d = if i + 1 < n { w[i + 1] } else { '\0' };
        let e = if i + 2 < n { w[i + 2] } else { '\0' };
        let fuerte = i == 0 || matches!(o.last(), Some(&"n") | Some(&"m"));
        let dd = acento(d);
        let blanda = dd == 'e' || dd == 'i';
        match c {
            'c' => {
                if d == 'h' { o.push("tʃ"); i += 2; continue; }
                if (d == 'c' || d == 'k') && !matches!(acento(e), 'e' | 'i') { i += 1; continue; }
                o.push(if blanda { "θ" } else { "k" });
            }
            'l' if d == 'l' => { o.push("ʎ"); i += 2; continue; }
            'r' => {
                if d == 'r' { o.push("r"); i += 2; continue; }
                o.push(if i == 0 || matches!(o.last(), Some(&"n") | Some(&"l") | Some(&"s")) { "r" } else { "ɾ" });
            }
            'q' => { o.push("k"); i += if d == 'u' { 2 } else { 1 }; continue; }
            'g' => {
                if d == 'u' && e != '\0' && matches!(acento(e), 'e' | 'i') { o.push(if fuerte { "ɡ" } else { "ɣ" }); i += 2; continue; }
                o.push(if blanda { "x" } else if fuerte { "ɡ" } else { "ɣ" });
            }
            'h' => {}
            'b' | 'v' => o.push(if fuerte { "b" } else { "β" }),
            'd' => o.push(if fuerte || i == n - 1 { "d" } else { "ð" }),
            'j' => o.push("x"),
            'ñ' => o.push("ɲ"),
            'z' => o.push("θ"),
            'x' => { o.push("k"); o.push("s"); }
            'y' => o.push(if d != '\0' && vo(dd) { "ʝ" } else { "i" }),
            'w' => o.push("w"),
            'ü' => o.push("u"),
            's' if d == 'h' => { o.push("ʃ"); i += 2; continue; }
            'í' => o.push("I"),
            'ú' => o.push("U"),
            'á' | 'a' => o.push("a"),
            'é' | 'e' => o.push("e"),
            'ó' | 'o' => o.push("o"),
            'p' if d == 'h' => { o.push("f"); i += 2; continue; }
            'i' => o.push("i"), 'u' => o.push("u"), 'k' => o.push("k"), 'l' => o.push("l"), 'm' => o.push("m"), 'n' => o.push("n"),
            'p' => o.push("p"), 's' => o.push("s"), 't' => o.push("t"), 'f' => o.push("f"),
            _ => {}
        }
        i += 1;
    }
    if o.is_empty() { return vec![]; }
    let vv = |s: &str| matches!(s, "a" | "e" | "o" | "I" | "U" | "i" | "u");
    let mut r: Vec<&'static str> = Vec::new();
    let mut i = 0;
    while i < o.len() {
        let c = o[i];
        let d = if i + 1 < o.len() { o[i + 1] } else { "" };
        let tras = i > 0 && (o[i - 1] == "r" || (matches!(o[i - 1], "ɾ" | "l") && i > 1 && matches!(o[i - 2], "p" | "b" | "β" | "t" | "d" | "ð" | "k" | "ɡ" | "ɣ" | "f")));
        let libre = !(i + 2 < o.len() && vv(o[i + 2]));
        if (c == "i" || c == "u") && vv(d) && d != c && !tras && (i == 0 || !matches!(o[i - 1], "a" | "e" | "o")) { r.push(if c == "i" { "j" } else { "w" }); }
        else if matches!(c, "a" | "e" | "o") && d == "i" && libre { r.push(match c { "a" => "aɪ", "e" => "eɪ", _ => "oɪ" }); i += 2; continue; }
        else if c == "a" && d == "u" && libre { r.push("aʊ"); i += 2; continue; }
        else if c == "n" && (d == "ɡ" || d == "x") { r.push("ŋ"); }
        else if c == "n" && (d == "b" || d == "p") { r.push("m"); }
        else { r.push(c); }
        i += 1;
    }
    for c in r.iter_mut() { if *c == "I" { *c = "i"; } if *c == "U" { *c = "u"; } }
    let vs: Vec<usize> = (0..r.len()).filter(|&k| "aeiou".contains(r[k].chars().next().unwrap())).collect();
    if vs.len() >= 2 && r[vs[vs.len() - 2]] == "e" && matches!(*r.last().unwrap(), "a" | "e" | "o" | "n" | "s") && !w.iter().any(|&c| "áéíóú".contains(c)) {
        let k = vs[vs.len() - 2];
        if k + 2 < r.len() && matches!(r[k + 1], "n" | "ŋ") && !(r[k + 2].len() == 1 && vo(r[k + 2].chars().next().unwrap())) && r[k + 2] != "j" && r[k + 2] != "w" { r[k] = "ɛ"; }
    }
    r
}
fn arpa(a: &str) -> &'static str {
    match a { "AA" => "ɑː", "AE" => "æ", "AH" => "ʌ", "AO" => "ɔː", "AW" => "aʊ", "AY" => "aɪ", "B" => "b", "CH" => "tʃ", "D" => "d", "DH" => "ð", "EH" => "ɛ", "ER" => "ɜː", "EY" => "eɪ", "F" => "f", "G" => "ɡ", "HH" => "h", "IH" => "ɪ", "IY" => "iː", "JH" => "dʒ", "K" => "k", "L" => "l", "M" => "m", "N" => "n", "NG" => "ŋ", "OW" => "oʊ", "OY" => "ɔɪ", "P" => "p", "R" => "ɹ", "S" => "s", "SH" => "ʃ", "T" => "t", "TH" => "θ", "UH" => "ʊ", "UW" => "uː", "V" => "v", "W" => "w", "Y" => "j", "Z" => "z", "ZH" => "ʒ", _ => "?" }
}
fn pasa(p: &[String]) -> Vec<String> {
    let tono = |s: &str| s.ends_with(['0', '1', '2']);
    let mut r: Vec<String> = Vec::new();
    for (i, x) in p.iter().enumerate() {
        let a = x.trim_end_matches(['0', '1', '2']);
        let s = if tono(x) { &x[x.len() - 1..] } else { "" };
        let mut q = arpa(a);
        if a == "AH" && s == "0" { q = "ə"; }
        if a == "ER" && s == "0" { q = "ɚ"; }
        if a == "IY" && s == "0" { q = "i"; }
        if a == "T" && i > 0 && i + 1 < p.len() && tono(&p[i - 1]) && p[i + 1].ends_with('0') { q = "ɾ"; }
        if a == "R" {
            if let Some(l) = r.last_mut() {
                if matches!(l.as_str(), "ɑː" | "ʊ" | "ɔː" | "ɛ" | "ɪ") { l.push('ɹ'); continue; }
            }
        }
        r.push(q.to_string());
    }
    r
}
/// renglones «palabra <un byte por sonido>», en orden: se busca partiendo a la mitad, sin armar nada en memoria
static DIC: &[u8] = include_bytes!("../pesos/dic.bin");
const FONOS: &str = "AA AE AH AO AW AY B CH D DH EH ER EY F G HH IH IY JH K L M N NG OW OY P R S SH T TH UH UW V W Y Z ZH";
pub fn busca(w: &str) -> Option<Vec<String>> {
    let w = w.as_bytes();
    let (mut a, mut z) = (0, DIC.len());
    while a < z {
        let mut i = (a + z) / 2;
        while i > a && DIC[i - 1] != b'\n' { i -= 1; }
        let fin = i + DIC[i..].iter().position(|&c| c == b'\n')?;
        let sep = i + DIC[i..fin].iter().position(|&c| c == b' ')?;
        match DIC[i..sep].cmp(w) {
            std::cmp::Ordering::Less => a = fin + 1,
            std::cmp::Ordering::Greater => z = i,
            std::cmp::Ordering::Equal => {
                let nom: Vec<&str> = FONOS.split(' ').collect();
                return Some(DIC[sep + 1..fin].iter().map(|&c| {
                    let k = (c - 128) as usize;
                    let f = nom[k / 3];
                    // tono solo en las vocales
                    if "AEIOU".contains(&f[..1]) { format!("{f}{}", k % 3) } else { f.to_string() }
                }).collect());
            }
        }
    }
    None
}
pub struct Ingles;
impl Ingles {
    fn regla(w: &str) -> Vec<String> {
        let c: Vec<char> = w.chars().collect();
        let mut n = c.len();
        if n > 3 && c[n - 1] == 'e' && !"aeiou".contains(c[n - 2]) { n -= 1; }
        let c = &c[..n];
        let dig = |s: &str| match s { "ch" => "CH", "sh" => "SH", "th" => "TH", "ph" => "F", "ng" => "NG", "ck" => "K", "ee" => "IY1", "ea" => "IY1", "oo" => "UW1", "ou" => "AW1", "ow" => "OW1", "ai" => "EY1", "ay" => "EY1", "oa" => "OW1", "qu" => "K W", "wh" => "W", "kn" => "N", "igh" => "AY1", _ => "" };
        let le = |l: char| match l { 'a' => "AE1", 'b' => "B", 'c' => "K", 'd' => "D", 'e' => "EH1", 'f' => "F", 'g' => "G", 'h' => "HH", 'i' => "IH1", 'j' => "JH", 'k' => "K", 'l' => "L", 'm' => "M", 'n' => "N", 'o' => "AA1", 'p' => "P", 'q' => "K", 'r' => "R", 's' => "S", 't' => "T", 'u' => "AH1", 'v' => "V", 'w' => "W", 'x' => "K S", 'y' => "IY0", 'z' => "Z", _ => "" };
        let mut o = Vec::new();
        let mut i = 0;
        'f: while i < n {
            for k in [3, 2] {
                if i + k <= n {
                    let s: String = c[i..i + k].iter().collect();
                    let d = dig(&s);
                    if !d.is_empty() { o.extend(d.split(' ').map(String::from)); i += k; continue 'f; }
                }
            }
            if !(i > 0 && c[i] == c[i - 1] && !"aeiou".contains(c[i])) { o.extend(le(c[i]).split_whitespace().map(String::from)); }
            i += 1;
        }
        o
    }
    pub fn en(pal: &str) -> Vec<String> {
        let w: String = pal.to_lowercase().replace('’', "'").chars().filter(|&c| c.is_ascii_lowercase() || c == '\'').collect();
        let fun = match w.as_str() { "a" => "ɐ", "the" => "ð ə", "of" => "ʌ v", "and" => "æ n d", "to" => "t uː", "i" => "aɪ", "i'm" => "aɪ m", _ => "" };
        if !fun.is_empty() { return fun.split(' ').map(String::from).collect(); }
        for v in [w.clone(), w.trim_matches('\'').to_string(), w.replace('\'', "")] { if let Some(p) = busca(&v) { return pasa(&p); } }
        if w.ends_with("in'") { if let Some(p) = busca(&format!("{}g", &w[..w.len() - 1])) { let mut r = pasa(&p); r.pop(); r.push("n".into()); return r; } }
        for suf in ["'s", "s"] { if w.ends_with(suf) { if let Some(p) = busca(&w[..w.len() - suf.len()]) { let mut r = pasa(&p); r.push("z".into()); return r; } } }
        pasa(&Self::regla(&w.replace('\'', "")))
    }
}
/// silabas a ojo (la estimacion de siempre)
pub fn sil(p: &str) -> usize {
    let (mut n, mut en) = (0, false);
    for c in p.to_lowercase().chars() {
        let v = "aeiouáéíóúü".contains(c);
        if !(v || c.is_ascii_lowercase() || c == 'ñ') { continue; }
        if v { if !en { n += 1; } en = true; } else { en = false; }
    }
    n.max(1)
}
