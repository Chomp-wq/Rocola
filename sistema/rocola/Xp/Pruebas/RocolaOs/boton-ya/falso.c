// libdrm, libgbm, libEGL y libGLESv2 de mentira (un solo .so con cuatro nombres): un barrido de 60 Hz, una tarjeta que tarda 2,4 a 4,9 ms por cuadro (como la
// del bar) y la cuenta de los buffers de GBM. F_FLIP=N: el cambio N no se acepta; F_AVISO=N: el aviso del cambio N se pierde.
#define _GNU_SOURCE
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <stdint.h>
#include <unistd.h>
#include <pthread.h>
#include <errno.h>
#include <time.h>
typedef struct { uint32_t clock; uint16_t a[10]; uint32_t vr, fl, ty; char name[32]; } Modo;
typedef struct { int nfb; uint32_t *fb; int ncr; uint32_t *cr; int nco; uint32_t *co; int nen; uint32_t *en; uint32_t a, b, c, d; } Res;
typedef struct { uint32_t id, enc, ty, tid; int con; uint32_t mw, mh; int sp; int nm; Modo *m; int np; uint32_t *p; uint64_t *pv; int ne; uint32_t *e; } Con;
typedef struct { uint32_t id, ty, crtc, pc, pcl; } Enc;
#define P 16667
static int64_t ah(void) { struct timespec t; clock_gettime(1, &t); return t.tv_sec * 1000000LL + t.tv_nsec / 1000; }
// ---- buffers: 0 libre, 1 frente (entregado por SwapBuffers), 2 tomado (lock) ----
static struct Bo { int estado; int cont; int64_t lista; } bo[4]; static int64_t gpuLibre; static unsigned semilla = 7;
static int detras = -1, frente = -1; static int enPantalla = -1, pedido = -1; static pthread_mutex_t mx = PTHREAD_MUTEX_INITIALIZER;
int f_violaciones, f_flips, f_vistos, f_tirados, f_ultimo_cont = -1, f_max_tomados;
static uint32_t fbDe[16]; static int nfb = 1;
static void viola(const char *que) { f_violaciones++; fprintf(stderr, "VIOLACION: %s\n", que); }
void (*f_al_ver)(int cont, int64_t us);
void f_pon_al_ver(void *f) { f_al_ver = f; }
int f_cont;   // lo que "se dibujo" en el cuadro (lo pone el programa antes de SwapBuffers)
void f_dibuja(int v) { f_cont = v; }
int f_cuenta(int q) { return q == 0 ? f_violaciones : q == 1 ? f_flips : q == 2 ? f_vistos : f_max_tomados; }
static void muestra(int i, int64_t us) { if (bo[i].cont < f_ultimo_cont) viola("se vio un cuadro mas viejo que el anterior"); f_ultimo_cont = bo[i].cont; f_vistos++; enPantalla = i; if (f_al_ver) f_al_ver(bo[i].cont, us); }
Res *drmModeGetResources(int fd) { static uint32_t cr = 5, co = 7; static Res r; r.ncr = 1; r.cr = &cr; r.nco = 1; r.co = &co; return &r; }
void drmModeFreeResources(void *r) {}
Con *drmModeGetConnector(int fd, uint32_t id) { static uint32_t e = 9; static Con c; c.id = 7; c.con = 2; c.ne = 1; c.e = &e; return &c; }
void drmModeFreeConnector(void *c) {}
Enc *drmModeGetEncoder(int fd, uint32_t id) { static Enc e = { 9, 0, 0, 1, 0 }; return &e; }
void drmModeFreeEncoder(void *e) {}
void *drmModeGetCrtc(int fd, uint32_t id) { return 0; }
void *drmGetVersion(int fd) { return 0; }
int drmModeSetCrtc(int fd, uint32_t c, uint32_t fb, uint32_t x, uint32_t y, uint32_t *con, int n, Modo *m) { pthread_mutex_lock(&mx); muestra(fbDe[fb], ah()); pthread_mutex_unlock(&mx); return 0; }
int drmModeAddFB(int fd, uint32_t w, uint32_t h, uint8_t p, uint8_t b, uint32_t paso, uint32_t asa, uint32_t *fb) { *fb = nfb; fbDe[nfb++] = asa; return 0; }
int drmModeRmFB(int fd, uint32_t fb) { return 0; }
int drmDropMaster(int fd) { return 0; } int drmSetMaster(int fd) { return 0; }
static int efd_; static int64_t sale; static int nflip, fallaFlip=-1, fallaAviso=-1; static void lee(void){ static int l; if(l) return; l=1; char*a=getenv("F_FLIP"),*b=getenv("F_AVISO"); if(a) fallaFlip=atoi(a); if(b) fallaAviso=atoi(b); }
static void *barrido(void *x) {
    int64_t s = sale; struct timespec t = { s / 1000000, s % 1000000 * 1000 }; clock_nanosleep(1, 1, &t, 0);
    pthread_mutex_lock(&mx); muestra(pedido, s); pedido = -1;
    struct { uint32_t tipo, largo; uint64_t dato; uint32_t sec, usec, n, crtc; } ev = { 2, 32, 0, s / 1000000, s % 1000000, 0, 5 };
    if (nflip == fallaAviso) fprintf(stderr, "(aviso %d perdido)\n", nflip); else if (write(efd_, &ev, 32) != 32) viola("no se pudo escribir el aviso");
    pthread_mutex_unlock(&mx); return 0;
}
int drmModePageFlip(int fd, uint32_t crtc, uint32_t fb, uint32_t banderas, void *dato) {
    lee(); pthread_mutex_lock(&mx); if (++nflip == fallaFlip) { fprintf(stderr, "(cambio %d no aceptado)\n", nflip); muestra(fbDe[fb], ah()); pthread_mutex_unlock(&mx); return -EINVAL; }
    int i = fbDe[fb];
    if (pedido >= 0) { viola("cambio pedido con otro en camino (EBUSY)"); pthread_mutex_unlock(&mx); return -EBUSY; }
    if (bo[i].estado != 2) viola("cambio de un buffer que no esta tomado");
    pedido = i; efd_ = fd; f_flips++;
    int64_t a = ah(); if (bo[i].lista > a) a = bo[i].lista; a += 300; sale = (a / P + 1) * P;
    pthread_mutex_unlock(&mx);
    pthread_t h; pthread_create(&h, 0, barrido, 0); pthread_detach(h); return 0;
}
void *gbm_create_device(int fd) { return (void *)1; }
void gbm_device_destroy(void *d) {}
void *gbm_surface_create(void *d, uint32_t w, uint32_t h, uint32_t f, uint32_t u) { return (void *)2; }
void gbm_surface_destroy(void *s) {}
int eglSwapBuffers(void *d, void *s) {
    int i; for (i = 0; i < 4 && bo[i].estado; i++);
    if (i == 4) { viola("sin buffer libre para dibujar"); return 0; }
    bo[i].estado = 1; bo[i].cont = f_cont; { int64_t a = ah(); if (gpuLibre < a) gpuLibre = a; gpuLibre += 2400 + rand_r(&semilla) % 2500; bo[i].lista = gpuLibre; } frente = i; return 1;
}
void *gbm_surface_lock_front_buffer(void *s) {
    if (frente < 0) return 0; int i = frente; frente = -1; bo[i].estado = 2;
    int n = 0; for (int k = 0; k < 4; k++) n += bo[k].estado == 2; if (n > f_max_tomados) f_max_tomados = n;
    return &bo[i];
}
void gbm_surface_release_buffer(void *s, void *b) {
    pthread_mutex_lock(&mx); int i = (struct Bo *)b - bo;
    if (bo[i].estado != 2) viola("se suelta un buffer que no esta tomado");
    if (i == pedido) viola("se suelta el buffer en pantalla o pedido");
    bo[i].estado = 0; pthread_mutex_unlock(&mx);
}
uint64_t gbm_bo_get_handle(void *b) { return (struct Bo *)b - bo; }
uint32_t gbm_bo_get_stride(void *b) { return 4096; }
void *eglGetPlatformDisplay(int a, void *b, void *c) { return (void *)1; }
int eglInitialize(void *d, int *a, int *b) { return 1; }
int eglBindAPI(int a) { return 1; }
int eglChooseConfig(void *d, int *at, void **c, int max, int *n) { c[0] = (void *)3; *n = 1; return 1; }
int eglGetConfigAttrib(void *d, void *c, int a, int *v) { *v = 0x34325258; return 1; }
void *eglCreateContext(void *d, void *c, void *s, int *a) { return (void *)4; }
void *eglCreateWindowSurface(void *d, void *c, void *w, int *a) { return (void *)5; }
int eglMakeCurrent(void *d, void *a, void *b, void *c) { return 1; }
int eglDestroySurface(void *d, void *s) { return 1; } int eglDestroyContext(void *d, void *s) { return 1; } int eglTerminate(void *d) { return 1; }
int eglGetError(void) { return 0x3000; }
const char *glGetString(unsigned n) { return "falsa"; }
