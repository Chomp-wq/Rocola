// EL RELLENO (la 69): `rocola-letra --relleno N` ocupa los ratos libres de N nucleos para que el consumo del equipo no suba y baje (lo que se oye en las
// bocinas; RocolaOs.ProcesadorParejo.cs). Va aqui, y no en la rocola, porque ahi la limpieza de memoria tendria que esperar a un hilo que nunca tiene prisa.
// Cada hilo va en SCHED_IDLE: solo corre si nadie mas quiere el nucleo. Con N igual a los nucleos, cada uno va clavado en el suyo; con menos, donde quepan.
// Se cierra al cerrarse su entrada (la rocola lo suelta) o al morir quien lo abrio.
use std::hint::black_box;
use std::io::Read;

extern "C" {
    fn sched_setscheduler(pid: i32, politica: i32, p: *const i32) -> i32;
    fn sched_setaffinity(pid: i32, n: usize, m: *const u64) -> i32;
    fn setpriority(que: i32, quien: u32, prio: i32) -> i32;
    fn prctl(op: i32, a: u64, b: u64, c: u64, d: u64) -> i32;
}
const SCHED_IDLE: i32 = 5;

// el trabajo: multiplicar y sumar sobre 8 KB, parecido al de medir una cancion (lo que sonaba en el bar cuando no habia ruido), sin salir de la cache chica
fn trabaja() -> ! {
    let mut a = [0f32; 2048];
    for (i, x) in a.iter_mut().enumerate() { *x = (i % 97) as f32 * 0.01; }
    let mut s = 0.5f32;
    loop {
        for x in a.iter_mut() {
            let v = *x * 0.999 + s * 0.001;
            s = s * 0.5 + v * 0.5;
            *x = v;
        }
        if !(s.abs() < 1e6) { s = 0.5; }
        black_box(&a);
    }
}

pub fn corre(n: usize) -> i32 {
    let cuantos = std::thread::available_parallelism().map(|v| v.get()).unwrap_or(1);
    let n = n.clamp(1, cuantos);
    unsafe {
        prctl(1, 9, 0, 0, 0); // si la rocola muere, este tambien
        prctl(15, b"rocola-relleno\0".as_ptr() as u64, 0, 0, 0); // (su nombre: en la bitacora no se confunde con la IA de la letra)
        setpriority(0, 0, 19); // (para las cuentas del uso del procesador: cuenta como de fondo)
        if sched_setscheduler(0, SCHED_IDLE, &0) != 0 { eprintln!("rocola-letra: no se pudo poner en SCHED_IDLE"); return 1; }
        let mut mios = [0u64; 16];
        extern "C" { fn sched_getaffinity(pid: i32, n: usize, m: *mut u64) -> i32; }
        if sched_getaffinity(0, 128, mios.as_mut_ptr()) < 0 { mios[0] = 1; }
        let lista: Vec<usize> = (0..1024).filter(|c| mios[c / 64] >> (c % 64) & 1 == 1).collect();
        for i in 0..n {
            let clavado = if n == cuantos { lista.get(i).copied() } else { None };
            // (los hilos heredan SCHED_IDLE)
            std::thread::Builder::new().stack_size(64 << 10).spawn(move || {
                if let Some(c) = clavado { let mut m = [0u64; 16]; m[c / 64] = 1 << (c % 64); sched_setaffinity(0, 128, m.as_ptr()); }
                trabaja()
            }).ok();
        }
    }
    println!("relleno {n}");
    let mut b = [0u8; 16];
    while matches!(std::io::stdin().read(&mut b), Ok(k) if k > 0) {}
    0
}
