// El reloj de la pared movido, para prueba.sh: suma a CLOCK_REALTIME (y a time y gettimeofday) los segundos que diga el archivo $SALTO_RELOJ, leido cada vez
// (como cuando la placa sin pila prende en 1970 y llega la hora de internet). Los relojes que no saltan (MONOTONIC) quedan igual.
#define _GNU_SOURCE
#include <dlfcn.h>
#include <fcntl.h>
#include <stdlib.h>
#include <sys/syscall.h>
#include <sys/time.h>
#include <time.h>
#include <unistd.h>
static long mueve(void)
{
    static const char *f; if (!f) { f = getenv("SALTO_RELOJ"); if (!f) f = ""; }
    if (!*f) return 0;
    int d = open(f, O_RDONLY | O_CLOEXEC); if (d < 0) return 0;
    char b[32]; ssize_t n = read(d, b, sizeof b - 1); close(d);
    if (n <= 0) return 0;
    b[n] = 0; return atol(b);
}
int clock_gettime(clockid_t c, struct timespec *t)
{
    int r = (int)syscall(SYS_clock_gettime, c, t);
    if (r == 0 && (c == CLOCK_REALTIME || c == CLOCK_REALTIME_COARSE)) t->tv_sec += mueve();
    return r;
}
int gettimeofday(struct timeval *restrict t, void *restrict z)
{
    struct timespec x; clock_gettime(CLOCK_REALTIME, &x); if (t) { t->tv_sec = x.tv_sec; t->tv_usec = x.tv_nsec / 1000; } (void)z; return 0;
}
time_t time(time_t *t) { struct timespec x; clock_gettime(CLOCK_REALTIME, &x); if (t) *t = x.tv_sec; return x.tv_sec; }
