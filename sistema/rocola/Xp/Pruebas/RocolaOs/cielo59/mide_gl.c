// MIDE_GL (la 59, cielo): contadores de la tarjeta por LD_PRELOAD (sin tocar ni recompilar el programa). Cuenta, por cuadro (de un glFinish al siguiente:
// fuera de pantalla Presenta = glFinish): dibujos, millones de puntos que rellenan los triangulos (cada vertice recortado a la vista, como el banco de la 55),
// cambios de destino y ms de procesador del hilo de la pantalla. Escribe en MIDE_GL_SALIDA una linea por cuadro: t_s dibujos mpx fbos cpu_ms.
// MIDE_GL_AREA=0: no mide el area (para los tiempos). Funciona porque .NET busca glDrawArrays y demas con dlsym: aqui se intercepta dlsym.
#define _GNU_SOURCE
#include <dlfcn.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <time.h>
#include <math.h>
typedef void *(*dlsym_t)(void *, const char *);
static dlsym_t dlsym_r;
static void real_dlsym_init(void) { if (!dlsym_r) { dlsym_r = (dlsym_t)dlvsym(RTLD_NEXT, "dlsym", "GLIBC_2.34"); if (!dlsym_r) dlsym_r = (dlsym_t)dlvsym(RTLD_NEXT, "dlsym", "GLIBC_2.2.5"); } }

static void (*r_DrawArrays)(unsigned, int, int);
static void (*r_DrawElements)(unsigned, int, unsigned, const void *);
static void (*r_Viewport)(int, int, int, int);
static void (*r_BindBuffer)(unsigned, unsigned);
static void (*r_BufferData)(unsigned, long, const void *, unsigned);
static void (*r_BufferSubData)(unsigned, long, long, const void *);
static void (*r_Attrib)(unsigned, int, unsigned, unsigned char, int, const void *);
static void (*r_BindFb)(unsigned, unsigned);
static void (*r_Finish)(void);

static int vw = 1280, vh = 1024, area = -1;
static unsigned buf, elem;
static const unsigned char *a0p; static int a0paso, a0n; static unsigned a0tipo, a0buf;
#define NB 4096
static unsigned char *sombra[NB]; static long largo_[NB];
static int d_cuadro, f_cuadro; static double px_cuadro, cpu_antes = -1, t0 = -1;
static FILE *sal;
static double ahora(clockid_t c) { struct timespec t; clock_gettime(c, &t); return t.tv_sec + t.tv_nsec * 1e-9; }

static void vBufferData(unsigned d, long n, const void *p, unsigned u)
{
    if (d == 0x8892 && buf && buf < NB && n > 0 && n < (256L << 20)) { if (largo_[buf] != n) { sombra[buf] = realloc(sombra[buf], n); largo_[buf] = n; } if (p) memcpy(sombra[buf], p, n); }
    r_BufferData(d, n, p, u);
}
static void vBufferSubData(unsigned d, long o, long n, const void *p)
{
    if (d == 0x8892 && buf && buf < NB && p && o >= 0 && n >= 0 && o + n <= largo_[buf]) memcpy(sombra[buf] + o, p, n);
    r_BufferSubData(d, o, n, p);
}
static void vBindBuffer(unsigned d, unsigned b) { if (d == 0x8892) buf = b; else if (d == 0x8893) elem = b; r_BindBuffer(d, b); }
static void vAttrib(unsigned i, int n, unsigned t, unsigned char no, int paso, const void *p)
{ if (i == 0) { a0p = p; a0n = n; a0tipo = t; a0buf = buf; a0paso = paso ? paso : n * 4; } r_Attrib(i, n, t, no, paso, p); }
static void vViewport(int x, int y, int w, int h) { vw = w; vh = h; r_Viewport(x, y, w, h); }
static void vBindFb(unsigned d, unsigned f) { f_cuadro++; r_BindFb(d, f); }

// el triangulo recortado de verdad a la vista (Sutherland-Hodgman contra los cuatro lados): el area que la tarjeta rellena
static double recorta(float *x, float *y)
{
    float ax[9], ay[9], bx[9], by[9]; int n = 3, i, l;
    for (i = 0; i < 3; i++) { ax[i] = x[i]; ay[i] = y[i]; }
    for (l = 0; l < 4 && n; l++)
    {
        int m = 0;
        for (i = 0; i < n; i++)
        {
            float x1 = ax[i], y1 = ay[i], x2 = ax[(i + 1) % n], y2 = ay[(i + 1) % n];
            float d1 = l == 0 ? x1 : l == 1 ? vw - x1 : l == 2 ? y1 : vh - y1, d2 = l == 0 ? x2 : l == 1 ? vw - x2 : l == 2 ? y2 : vh - y2;
            if (d1 >= 0) { bx[m] = x1; by[m] = y1; m++; }
            if ((d1 >= 0) != (d2 >= 0)) { float t = d1 / (d1 - d2); bx[m] = x1 + (x2 - x1) * t; by[m] = y1 + (y2 - y1) * t; m++; }
        }
        n = m; memcpy(ax, bx, sizeof(float) * n); memcpy(ay, by, sizeof(float) * n);
    }
    double s = 0; for (i = 0; i < n; i++) s += (double)ax[i] * ay[(i + 1) % n] - (double)ax[(i + 1) % n] * ay[i];
    return fabs(s) * 0.5;
}
static void cuenta(unsigned modo, int primero, int n, unsigned tipo, const void *ix)
{
    if (modo < 4 || modo > 6) return;   // triangulos, tira y abanico
    d_cuadro++;
    if (area < 0) { const char *v = getenv("MIDE_GL_AREA"); area = !(v && v[0] == '0'); }
    if (!area || a0tipo != 0x1406 || a0n < 2 || n < 3 || (tipo && (elem || !ix))) return;
    const unsigned char *base; long lim = -1;
    if (a0buf) { if (a0buf >= NB || !sombra[a0buf]) return; base = sombra[a0buf] + (long)a0p; lim = largo_[a0buf] - (long)a0p; }
    else base = a0p;
    int tris = modo == 4 ? n / 3 : n - 2;
    for (int t = 0; t < tris; t++)
    {
        float x[3], y[3]; int k, ok = 1;
        for (k = 0; k < 3; k++)
        {
            int i = primero + (modo == 4 ? t * 3 + k : modo == 5 ? t + k : (k == 0 ? 0 : t + k));
            if (tipo) i = tipo == 0x1403 ? ((const unsigned short *)ix)[i] : tipo == 0x1405 ? (int)((const unsigned *)ix)[i] : ((const unsigned char *)ix)[i];
            long o = (long)i * a0paso; if (lim >= 0 && (o < 0 || o + 8 > lim)) { ok = 0; break; }
            const float *p = (const float *)(base + o); x[k] = p[0]; y[k] = p[1];
            if (!(x[k] > -1e6f && x[k] < 1e6f && y[k] > -1e6f && y[k] < 1e6f)) { ok = 0; break; }
        }
        if (ok) px_cuadro += recorta(x, y);
    }
}
static void vDrawArrays(unsigned m, int p, int n) { cuenta(m, p, n, 0, 0); r_DrawArrays(m, p, n); }
static void vDrawElements(unsigned m, int n, unsigned t, const void *ix) { cuenta(m, 0, n, t, ix); r_DrawElements(m, n, t, ix); }
static void vFinish(void)
{
    r_Finish();
    double cpu = ahora(CLOCK_THREAD_CPUTIME_ID), t = ahora(CLOCK_MONOTONIC);
    if (!sal) { const char *r = getenv("MIDE_GL_SALIDA"); if (r) sal = fopen(r, "w"); if (t0 < 0) t0 = t; }
    if (sal && cpu_antes >= 0) { fprintf(sal, "%.3f %d %.4f %d %.3f\n", t - t0, d_cuadro, px_cuadro / 1e6, f_cuadro, (cpu - cpu_antes) * 1000); fflush(sal); }
    cpu_antes = cpu; d_cuadro = 0; px_cuadro = 0; f_cuadro = 0;
}
#define V(nombre, real, mia) if (strcmp(s, nombre) == 0) { void *p = dlsym_r(h, s); if (p) { real = p; return (void *)mia; } return p; }
void *dlsym(void *h, const char *s)
{
    real_dlsym_init();
    if (s && s[0] == 'g' && s[1] == 'l')
    {
        V("glDrawArrays", r_DrawArrays, vDrawArrays)
        V("glDrawElements", r_DrawElements, vDrawElements)
        V("glViewport", r_Viewport, vViewport)
        V("glBindBuffer", r_BindBuffer, vBindBuffer)
        V("glBufferData", r_BufferData, vBufferData)
        V("glBufferSubData", r_BufferSubData, vBufferSubData)
        V("glVertexAttribPointer", r_Attrib, vAttrib)
        V("glBindFramebuffer", r_BindFb, vBindFb)
        V("glFinish", r_Finish, vFinish)
    }
    return dlsym_r(h, s);
}
