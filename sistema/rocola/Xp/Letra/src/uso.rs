// El tope de uso: despues de cada pedazo de trabajo se duerme lo que haga falta para no pasar de USO % de un nucleo.
use std::sync::atomic::{AtomicU32, AtomicU64, Ordering::Relaxed};

#[repr(C)] struct Tiempo { s: i64, ns: i64 }
extern "C" { fn clock_gettime(c: i32, t: *mut Tiempo) -> i32; }
/// procesador gastado por este proceso, en ns
pub fn cpu_ns() -> u64 { let mut t = Tiempo { s: 0, ns: 0 }; unsafe { clock_gettime(2, &mut t) }; t.s as u64 * 1_000_000_000 + t.ns as u64 }
pub fn cpu() -> f64 { cpu_ns() as f64 * 1e-9 }

static USO: AtomicU32 = AtomicU32::new(100);
static MARCA: AtomicU64 = AtomicU64::new(0);
/// pedazo de trabajo entre dos descansos: nunca trabaja mucho mas que esto seguido
const PEDAZO: u64 = 200_000_000;

pub fn fija(uso: u32) { USO.store(uso.clamp(1, 100), Relaxed); MARCA.store(cpu_ns(), Relaxed); }
/// se llama a menudo (en cada multiplicacion de matrices y en cada verso alineado)
pub fn respira() {
    let u = USO.load(Relaxed) as u64;
    if u >= 100 { return; }
    let t = cpu_ns();
    let hecho = t.saturating_sub(MARCA.load(Relaxed));
    if hecho < PEDAZO { return; }
    std::thread::sleep(std::time::Duration::from_nanos((hecho * (100 - u) / u).min(60_000_000_000)));
    MARCA.store(cpu_ns(), Relaxed);
}

extern "C" { fn madvise(p: *mut u8, n: usize, que: i32) -> i32; }
/// devuelve al sistema las paginas enteras de `x`: ya no se va a leer (quedan ceros)
pub fn suelta(x: &mut [f32]) {
    let r = x.as_mut_ptr_range();
    let (a, z) = ((r.start as usize).next_multiple_of(4096), r.end as usize / 4096 * 4096);
    if z > a { unsafe { madvise(a as *mut u8, z - a, 4); } } // MADV_DONTNEED
}
