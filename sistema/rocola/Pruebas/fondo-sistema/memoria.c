/* memoria: llena la memoria de a 32 MB (con datos que se comprimen como algo real: mitad al azar, mitad repetidos) y en cada paso
   cuenta MemAvailable, la presion (PSI some/full avg10), la swap usada y el peor retraso de un hilo que duerme 10 ms (como el del sonido).
   Prueba de la 55 (B23), sistema/rocola/Pruebas/fondo-sistema. Para al llegar a TOPE MB (argumento) o cuando el nucleo lo mata. */
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <pthread.h>
#include <time.h>
#include <unistd.h>
static volatile long peor_us = 0;
static long ahora_us(void){ struct timespec t; clock_gettime(CLOCK_MONOTONIC,&t); return t.tv_sec*1000000L+t.tv_nsec/1000; }
static void *sonido(void *a){ (void)a; for(;;){ long t0=ahora_us(); usleep(10000); long d=ahora_us()-t0-10000; if(d>peor_us) peor_us=d; } return 0; }
static long campo(const char *f,const char *k){ FILE *p=fopen(f,"r"); char l[256]; long v=-1; if(!p) return -1;
  while(fgets(l,sizeof l,p)) if(!strncmp(l,k,strlen(k))){ v=atol(l+strlen(k)); break; } fclose(p); return v; }
static void psi(char *s,size_t n){ FILE *p=fopen("/proc/pressure/memory","r"); char a[128]="",b[128]=""; s[0]=0; if(!p){ snprintf(s,n,"sin PSI"); return; }
  if(fgets(a,sizeof a,p)&&fgets(b,sizeof b,p)){ float x=0,y=0; sscanf(a,"some avg10=%f",&x); sscanf(b,"full avg10=%f",&y); snprintf(s,n,"some %.1f full %.1f",x,y);} fclose(p); }
int main(int c,char **v){
  long tope = c>1 ? atol(v[1]) : 4096, mb=0; unsigned x=55; pthread_t h; pthread_create(&h,0,sonido,0);
  setvbuf(stdout,0,_IOLBF,0);
  long t0=ahora_us();
  while(mb<tope){
    char *b=malloc(32<<20); if(!b){ printf("MEM malloc fallo en %ld MB\n",mb); break; }
    for(long i=0;i<(32<<20);i+=4){ unsigned w; if((i>>12)&1){ x=x*1103515245u+12345u; w=x; } else w=(unsigned)(i>>12); memcpy(b+i,&w,4); }
    mb+=32; char s[64]; psi(s,sizeof s);
    long ma=campo("/proc/meminfo","MemAvailable:"), st=campo("/proc/meminfo","SwapTotal:"), sf=campo("/proc/meminfo","SwapFree:");
    printf("MEM %5ld MB pedidos; libres %4ld MB; swap usada %4ld MB; %s; peor retraso del hilo de 10 ms %ld ms; t=%.1f s\n",
      mb, ma/1024, (st-sf)/1024, s, peor_us/1000, (ahora_us()-t0)/1e6);
    peor_us=0;
  }
  printf("MEM llego a %ld MB\n",mb);
  for(int i=0;i<12;i++){ sleep(1); char s[64]; psi(s,sizeof s); printf("MEM quieto %d s: libres %ld MB; %s; peor retraso %ld ms\n",i+1,campo("/proc/meminfo","MemAvailable:")/1024,s,peor_us/1000); peor_us=0; }
  return 0;
}
