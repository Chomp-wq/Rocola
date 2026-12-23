// (cel-1, cel-2 y cel-4) UN DISCO QUE TARDA, solo para el hilo de la pantalla (el primero del programa). Mientras exista el archivo de ROCOLA_LENTO («MARCA\tMS»), la
// primera vez que ese hilo pregunta por un archivo cuya ruta lleva la MARCA se espera MS y el archivo de control se borra (asi la prueba sabe que paso por ahi).
//   gcc -shared -fPIC -O2 -o lento.so lento.c -ldl      LD_PRELOAD=lento.so ROCOLA_LENTO=/ruta/lento.txt
#define _GNU_SOURCE
#include <dlfcn.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/stat.h>
#include <sys/syscall.h>
#include <time.h>
#include <unistd.h>
static int (*st)(const char *, struct stat *), (*st64)(const char *, struct stat64 *), (*lst)(const char *, struct stat *), (*lst64)(const char *, struct stat64 *);
static void mira(const char *p) {
  const char *c = getenv("ROCOLA_LENTO"); char l[512]; FILE *f; char *t; long ms; struct timespec e;
  if (!c || !p || syscall(SYS_gettid) != getpid()) return;
  if (access(c, F_OK) != 0 || !(f = fopen(c, "r"))) return;
  t = fgets(l, sizeof l, f) ? strchr(l, '\t') : 0; fclose(f);
  if (!t) return;
  *t = 0; ms = atol(t + 1);
  if (!strstr(p, l)) return;
  unlink(c); e.tv_sec = ms / 1000; e.tv_nsec = ms % 1000 * 1000000L; nanosleep(&e, 0);
}
#define DE(v, n) if (!v) v = dlsym(RTLD_NEXT, n)
int stat(const char *p, struct stat *s) { DE(st, "stat"); mira(p); return st(p, s); }
int stat64(const char *p, struct stat64 *s) { DE(st64, "stat64"); mira(p); return st64(p, s); }
int lstat(const char *p, struct stat *s) { DE(lst, "lstat"); mira(p); return lst(p, s); }
// (.NET pregunta por aqui)
static int (*xst)(int, const char *, struct stat64 *), (*lxst)(int, const char *, struct stat64 *);
int __xstat64(int v, const char *p, struct stat64 *s) { DE(xst, "__xstat64"); mira(p); return xst(v, p, s); }
int __lxstat64(int v, const char *p, struct stat64 *s) { DE(lxst, "__lxstat64"); mira(p); return lxst(v, p, s); }
int lstat64(const char *p, struct stat64 *s) { DE(lst64, "lstat64"); mira(p); return lst64(p, s); }
