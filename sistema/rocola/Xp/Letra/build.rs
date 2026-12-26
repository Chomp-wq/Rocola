fn main() {
    // si alguien compila desde otra carpeta (sin .cargo/config.toml) o para otro procesador, que se note
    let f = std::env::var("CARGO_CFG_TARGET_FEATURE").unwrap_or_default();
    let f: Vec<&str> = f.split(',').collect();
    let de_mas = ["avx2", "bmi2", "tbm", "fma4", "avx512f"];
    if !f.contains(&"avx") || !f.contains(&"fma") || de_mas.iter().any(|x| f.contains(x)) {
        panic!("rocola-letra se compila con AVX+FMA y sin AVX2: compila desde sistema/rocola/Xp/Letra (lee .cargo/config.toml)");
    }
    println!("cargo:rerun-if-changed=build.rs");
}
