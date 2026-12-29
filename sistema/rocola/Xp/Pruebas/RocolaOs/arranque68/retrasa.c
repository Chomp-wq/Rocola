// (pruebas) LD_PRELOAD: abrir un archivo cuyo nombre lleve SUBCADENA tarda SEGUNDOS mas, como en un disco lento. RETRASA="SEGUNDOS:SUBCADENA;@AVISO:SUBCADENA"
// (@AVISO: no abre hasta que exista el archivo AVISO, 60 s como mucho). LEER=SEGUNDOS:SUBCADENA: cada lectura de ese archivo tarda eso, tambien la del final.
#define _GNU_SOURCE
#include <dlfcn.h>
#include <fcntl.h>
#include <stdarg.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>
static void espera(const char *p) {
    const char *v = getenv("RETRASA"); char t[512];
    if (!v || !p) return;
    snprintf(t, sizeof t, "%s", v);
    for (char *q = t, *x; (x = strsep(&q, ";")) != NULL;) {
        char *d = strchr(x, ':');
        if (!d || !strstr(p, d + 1)) continue;
        if (*x != '@') { usleep((useconds_t)(atof(x) * 1e6)); continue; }
        *d = 0;
        for (int i = 0; i < 600 && access(x + 1, F_OK) != 0; i++) usleep(100000);
    }
}
#define ABRE(N) int N(const char *p, int f, ...) { static int (*o)(const char *, int, ...); if (!o) o = dlsym(RTLD_NEXT, #N); \
    va_list a; va_start(a, f); int m = va_arg(a, int); va_end(a); espera(p); return o(p, f, m); }
ABRE(open)
ABRE(open64)
static void lee_lento(int fd) {
    const char *v = getenv("LEER"), *d; char l[64], p[1024];
    if (!v || !(d = strchr(v, ':'))) return;
    snprintf(l, sizeof l, "/proc/self/fd/%d", fd);
    ssize_t n = readlink(l, p, sizeof p - 1);
    if (n <= 0) return;
    p[n] = 0;
    if (strstr(p, d + 1)) usleep((useconds_t)(atof(v) * 1e6));
}
#define LEE(N) ssize_t N(int fd, void *b, size_t n, off_t o) { static ssize_t (*r)(int, void *, size_t, off_t); if (!r) r = dlsym(RTLD_NEXT, #N); \
    lee_lento(fd); return r(fd, b, n, o); }
LEE(pread)
LEE(pread64)
ssize_t read(int fd, void *b, size_t n) { static ssize_t (*r)(int, void *, size_t); if (!r) r = dlsym(RTLD_NEXT, "read"); lee_lento(fd); return r(fd, b, n); }
