// rocola-xp FALSO para probar el lanzador y los guiones del sistema: apunta en /tmp/falso.log como lo llamaron (con la hora, en
// milesimas desde que prendio la maquina: para medir las esperas), su entorno y la senal que lo cierra.
//   --version              la linea de rocola-xp («rocola-xp programa 0 (local) compilado 1700000000») y sale con 0
//   --importa-xp ARCHIVO   el importador: apunta «importa ...» y, con /tmp/falso.importa = «CODIGO SEGUNDOS», tarda esos segundos y sale
//                          con ese codigo (sin el archivo: 0 enseguida). No atiende senales (SIGTERM o SIGUSR1 lo cortan).
//   (sin nada)             la rocola: /tmp/falso.sale = «CODIGO SEGUNDOS» (sin el archivo: 600 s y 0); /tmp/falso.cierra = CODIGO la
//                          cierra en ese momento con ese codigo (como Alt+F4 o una caida, cuando la prueba quiere). SIGUSR1 (los reinicios
//                          propios de Rocola OS), como rocola-xp: cierre ordenado que conserva el estado, sale con 0; con /tmp/falso.usr1
//                          = «muere» le llega antes de atenderla (el arranque): lo corta, 138; «sordo» = no se cierra (lo cortan a los
//                          20 s). SIGTERM (el apagado): sale con 0 («borra el estado»).
//                          (2-12-2026) Cada arranque apunta ademas su ROCOLA_OS (una linea, vacia si va sin Rocola OS) en /tmp/falso.os, y con
//                          /tmp/falso.escribe = «KB» escribe por su salida estandar (la del lanzador: rocola.txt) esos KB cada 100 ms, en
//                          lineas «linea N» de 1 KB, para probar el recorte del registro.
//                          (7-12-2026, version 53) COMO rocola-xp, LATE: cada segundo escribe «PID N» al principio de /run/rocola-latido
//                          (encima, sin truncarlo; lo crea si no esta). /tmp/falso.latido = «no»: no late nunca; «para S»: deja de latir a
//                          los S s y se queda viva (un cuelgue). /tmp/falso.come = «MB»: al arrancar pide y toca esos MB (su VmRSS).
//                          (la 55, B8) --version dice la linea del archivo «version» de la carpeta del programa; cada arranque apunta su ruta en /tmp/falso.exe.
//                          /tmp/falso.term = «sordo»: no atiende SIGTERM (para el boton que corta a la que no acaba).
//                          (la 59, 24-12-2026) /tmp/falso.latido, para el corte de la que se queda PARADA al abrir un sistema en prueba: «quieta» (el hilo
//                          principal espera para siempre, como en un abrazo mortal), «fondo» (lo mismo con un hilo de fondo que despierta cada 10 ms, como el
//                          del sonido), «gira S» (espera S s a un hilo que gasta procesador y despues late), «lee S» (a uno que solo lee del disco: sube el pgpgin de /tmp/vmstat, ROCOLA_VMSTAT), «disco S» (a uno en estado D, como el que espera a un disco lento, sin gastar nada) y «tarda S» (da
//                          vueltas S s sin latir y despues late). /tmp/falso.manda: una orden de sh que corre a los 5 s, como la rocola lanza «Apagar».
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <signal.h>
#include <time.h>
#include <unistd.h>
#include <fcntl.h>
#include <pthread.h>
static const char *yo; static volatile int term, usr1;
static long ms(void) { struct timespec t; clock_gettime(CLOCK_MONOTONIC, &t); return t.tv_sec * 1000L + t.tv_nsec / 1000000L; }
static void apunta(const char *t) { FILE *f = fopen("/tmp/falso.log", "a"); if (f) { fprintf(f, "%s: [%ld] %s\n", yo, ms(), t); fclose(f); } }
static void alterm(int s) { term = 1; }
static void alusr1(int s) { usr1 = 1; }
static volatile int fin;
static void *gira(void *x) { volatile long k = 0; while (!fin) k++; return 0; }
static void *lee(void *x) { long k = 1000; while (!fin) { FILE *f = fopen("/tmp/vmstat.n", "w"); if (f) { fprintf(f, "nr_free_pages 1\npgpgin %ld\npgpgout 5\n", k += 64); fclose(f); rename("/tmp/vmstat.n", "/tmp/vmstat"); } usleep(100000); } return 0; }   // (lo que diria /proc/vmstat)
static void *disco(void *x) { if (vfork() == 0) { struct timespec t = { *(int *)x, 0 }; nanosleep(&t, 0); _exit(0); } return 0; }   // (el padre de un vfork espera en D hasta que el hijo acaba)
static void *late_poco(void *x) { for (;;) usleep(10000); return 0; }
static void *cuenta(void *x) { sleep(*(int *)x); fin = 1; return 0; }
static const char *env(const char *n) { const char *v = getenv(n); return v ? v : "-"; }
int main(int c, char **v)
{
	char b[3000];
	yo = strrchr(v[0], '/'); yo = yo ? yo + 1 : v[0];
	if (c > 1 && !strcmp(v[1], "--version")) {
		// (la 55, B8) como el de verdad dice la linea de su «version» (la que trae su carpeta, que es la del programa del sistema o la del bajado)
		char ex[1024], vf[1100], l[300]; ssize_t k = readlink("/proc/self/exe", ex, sizeof ex - 1);
		if (k > 0) { ex[k] = 0; char *b = strrchr(ex, '/'); if (b) { *b = 0; snprintf(vf, sizeof vf, "%s/version", ex); FILE *f = fopen(vf, "r"); if (f) { if (fgets(l, sizeof l, f)) { fputs(l, stdout); fclose(f); return 0; } fclose(f); } } }
		printf("%s programa 0 (local) compilado 1700000000\n", yo); return 0; }
	if (c > 1 && !strcmp(v[1], "--importa-xp")) {
		snprintf(b, sizeof b, "importa args=[%s %s] DATOS=%s IA=%s", v[1], c > 2 ? v[2] : "", env("ROCOLA_DATOS"), env("ROCOLA_IA_DATOS"));
		apunta(b);
		FILE *f = fopen("/tmp/falso.importa", "r"); int sale = 0, dura = 0;
		if (f) { fscanf(f, "%d %d", &sale, &dura); fclose(f); }
		sleep(dura);
		snprintf(b, sizeof b, "importa sale con %d", sale); apunta(b);
		return sale;
	}
	{ char m[20] = ""; FILE *u = fopen("/tmp/falso.term", "r"); if (u) { fscanf(u, "%19s", m); fclose(u); }   // (7-12-2026) «sordo»: no se cierra con SIGTERM (el boton la corta a los 20 s)
	  signal(SIGTERM, strcmp(m, "sordo") ? alterm : SIG_IGN); }
	{ char m[20] = ""; FILE *u = fopen("/tmp/falso.usr1", "r"); if (u) { fscanf(u, "%19s", m); fclose(u); }
	  if (!strcmp(m, "sordo")) signal(SIGUSR1, SIG_IGN); else if (strcmp(m, "muere")) signal(SIGUSR1, alusr1); }
	snprintf(b, sizeof b, "arranca args=[%s] DATOS=%s LETRAS=%s ALSA=%s PANTALLA=%s IA=%s", c > 1 ? v[1] : "", env("ROCOLA_DATOS"),
		env("ROCOLA_LETRAS_XP"), env("ROCOLA_ALSA"), env("ROCOLA_PANTALLA"), env("ROCOLA_IA_DATOS"));
	apunta(b);
	{ FILE *o = fopen("/tmp/falso.exe", "a"); if (o) { char ex[1024]; ssize_t k = readlink("/proc/self/exe", ex, sizeof ex - 1); if (k > 0) { ex[k] = 0; fprintf(o, "%s\n", ex); } fclose(o); } }   // (la 55, B8) cual programa se abrio
	{ FILE *o = fopen("/tmp/falso.os", "a"); if (o) { const char *w = getenv("ROCOLA_OS"); fprintf(o, "%s\n", w ? w : ""); fclose(o); } }
	{ FILE *o = fopen("/tmp/falso.lanzador", "a"); if (o) { const char *w = getenv("ROCOLA_LANZADOR"); fprintf(o, "%s\n", w ? w : ""); fclose(o); } }   // (2-12-2026) lo que le dijo el lanzador: ROCOLA_LANZADOR
	{ FILE *o = fopen("/tmp/falso.gc", "a"); if (o) { const char *a = getenv("DOTNET_GCgen0size"), *b = getenv("DOTNET_GCConserveMemory"), *c = getenv("DOTNET_GCHeapCount"), *d = getenv("DOTNET_GCGen0MaxBudget"), *e = getenv("DOTNET_GCGen1MaxBudget"); fprintf(o, "%s %s %s %s %s\n", a ? a : "-", b ? b : "-", c ? c : "-", d ? d : "-", e ? e : "-"); fclose(o); } }   // (la 55, SF2) los ajustes de la limpieza de memoria
	{ FILE *o = fopen("/tmp/falso.glthread", "a"); if (o) { const char *g = getenv("mesa_glthread"); fprintf(o, "%s\n", g ? g : "-"); fclose(o); } }   // (la 55, SF3) mesa_glthread que le dio el lanzador
	{ FILE *o = fopen("/tmp/falso.radeon", "a"); if (o) { const char *g = getenv("RADEON_THREAD"); fprintf(o, "%s\n", g ? g : "-"); fclose(o); } }   // (la 69) RADEON_THREAD que le dio el lanzador (radeon_hilo)
	{ FILE *o = fopen("/tmp/falso.mesa", "a"); if (o) { const char *d = getenv("MESA_SHADER_CACHE_DIR"), *m = getenv("MESA_SHADER_CACHE_MAX_SIZE"); fprintf(o, "%s %s\n", d ? d : "-", m ? m : "-"); fclose(o); } }   // (la 53, I, Q4) la cache de sombreadores de Mesa que le dio el lanzador
	FILE *f = fopen("/tmp/falso.sale", "r"); int sale = 0, dura = 600, cierra = -1;
	if (f) { fscanf(f, "%d %d", &sale, &dura); fclose(f); }
	int kb = 0, linea = 0;
	{ FILE *e = fopen("/tmp/falso.escribe", "r"); if (e) { fscanf(e, "%d", &kb); fclose(e); } }
	int late = 1, para = -1; long latidos = 0;
	{ char m[20] = ""; FILE *e = fopen("/tmp/falso.latido", "r"); if (e) { fscanf(e, "%19s %d", m, &para); fclose(e); }
	  pthread_t h, r;
	  if (!strcmp(m, "fondo")) pthread_create(&h, 0, late_poco, 0);
	  if (!strcmp(m, "fondo") || !strcmp(m, "quieta")) { pthread_mutex_t c = PTHREAD_MUTEX_INITIALIZER; pthread_mutex_lock(&c); pthread_mutex_lock(&c); }
	  if (!strcmp(m, "gira") || !strcmp(m, "lee")) { pthread_create(&r, 0, cuenta, &para); pthread_create(&h, 0, m[0] == 'g' ? gira : lee, 0); pthread_join(h, 0); }
	  if (!strcmp(m, "disco")) { pthread_create(&h, 0, disco, &para); pthread_join(h, 0); }
	  if (!strcmp(m, "tarda")) for (int i = 0; i < para * 10; i++) usleep(100000);
	  if (!strcmp(m, "no")) late = 0; else if (strcmp(m, "para")) para = -1; }
	char manda[600] = ""; { FILE *e = fopen("/tmp/falso.manda", "r"); if (e) { fgets(manda, sizeof manda, e); fclose(e); } }
	{ int mb = 0; FILE *e = fopen("/tmp/falso.come", "r"); if (e) { fscanf(e, "%d", &mb); fclose(e); }
	  if (mb > 0) { char *q = malloc((size_t)mb << 20); if (q) { memset(q, 7, (size_t)mb << 20); snprintf(b, sizeof b, "come %d MB", mb); apunta(b); } } }
	for (int i = 0; i < dura * 10 && !term && !usr1; i++) {
		if (late && i % 10 == 0 && (para < 0 || i < para * 10)) {
			int fd = open("/run/rocola-latido", O_WRONLY | O_CREAT, 0644);
			if (fd >= 0) { char l[33]; snprintf(l, sizeof l, "%-31s\n", ""); int n = snprintf(l, sizeof l, "%d %ld", (int)getpid(), ++latidos); l[n] = ' '; pwrite(fd, l, 32, 0); close(fd); }
		}
		usleep(100000);
		if (manda[0] && i == 50) { system(manda); manda[0] = 0; }
		for (int k = 0; k < kb; k++) printf("linea %d %0990d\n", ++linea, 0);
		if (kb) fflush(stdout);
		FILE *k = fopen("/tmp/falso.cierra", "r");
		if (k) { fscanf(k, "%d", &cierra); fclose(k); unlink("/tmp/falso.cierra"); break; }
	}
	if (usr1) { apunta("SIGUSR1 (cierre ordenado: conserva el estado), sale con 0"); return 0; }
	if (term) { apunta("SIGTERM (cierre a proposito: borra el estado)"); return 0; }
	if (cierra >= 0) sale = cierra;
	snprintf(b, sizeof b, "sale con %d", sale); apunta(b);
	return sale;
}
