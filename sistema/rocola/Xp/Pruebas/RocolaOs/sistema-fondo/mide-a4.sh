#!/bin/sh
# (la 55, SF) GUION DE MEDIDA PARA EL A4 (BusyBox ash, sin python): lo que cuesta de procesador la rocola por minuto durante N minutos, en cada hilo, y el estado de los tres
# ajustes de arranque (cpu_gobernador, mesa_glthread, gc_*). Se corre en la consola de mantenimiento (Ctrl+Alt+F2) con la rocola abierta y SIN tocar nada
# (reposo con musica) o manejandola siempre igual:
#   sh mide-a4.sh [MINUTOS] [ETIQUETA]          (5 minutos de fabrica; deja /rocola/datos/medida-a4-ETIQUETA.txt y lo copia a la pantalla)
# Se compara lo mismo con el ajuste apagado y encendido (se cambia la clave en /rocola/datos/xp/rocola_os.txt y se reabre la rocola desde Ctrl+F3 -> Equipo):
#   mesa_glthread=1      cpu_gobernador=schedutil (u ondemand)      gc_gen0_mb=64   gc_conserve=5   gc_heaps=1
# Lo que dice: los ticks de procesador de cada hilo en el intervalo (100 por segundo = un nucleo entero), los cambios de contexto, la frecuencia del procesador y, de
# rocola-vivo.txt, las pausas de la limpieza de memoria y la RSS. Los cuadros (p50, p95, p99 y el maximo) salen del «Diagnostico completo» de Ctrl+F3 -> Equipo: correrlo
# con cada ajuste. Un ajuste solo se queda si baja el procesador o las pausas sin subir la memoria ni traer tirones o cortes del sonido.
MIN=${1:-5}; ET=${2:-sin-nombre}; SALIDA=/rocola/datos/medida-a4-$ET.txt
[ -n "$PID" ] || PID=$(cut -d' ' -f1 /run/rocola-xp.pid 2>/dev/null); [ -n "$PID" ] || PID=$(pidof rocola-xp | cut -d' ' -f1)
[ -n "$PID" ] || { echo "no encuentro rocola-xp"; exit 1; }
tick() { for t in /proc/$PID/task/*; do read -r l < $t/stat; c=${l#*) }; set -- $c; echo "$((${12} + ${13})) $(tr ' ' _ < $t/comm)"; done | sort -k2; }
{
echo "== $ET: rocola-xp $PID, $MIN minutos, $(date '+%Y-%m-%d %H:%M')"
echo "gobernador: $(cat /sys/devices/system/cpu/cpu0/cpufreq/scaling_governor 2>/dev/null) a $(cat /sys/devices/system/cpu/cpu0/cpufreq/scaling_cur_freq 2>/dev/null) kHz"
grep -E '^(cpu_gobernador|mesa_glthread|radeon_hilo|gc_gen0_mb|gc_conserve|gc_heaps)=' /rocola/datos/xp/rocola_os.txt 2>/dev/null | tr '\n' ' '; echo
tr '\0' '\n' < /proc/$PID/environ | grep -E '^(mesa_glthread|RADEON_THREAD|DOTNET_GC)' | tr '\n' ' '; echo
read -r u1 _ < /proc/uptime; tick > /tmp/mide-a4.1; read -r s1 _ < /proc/$PID/stat
sleep $((MIN * 60))   # (MIN entero)
read -r u2 _ < /proc/uptime; tick > /tmp/mide-a4.2
echo "segundos medidos: $(( ${u2%.*} - ${u1%.*} ))"
echo "ticks de procesador por hilo en el intervalo (100 ticks = 1 s de un nucleo):"
join -1 2 -2 2 -a1 /tmp/mide-a4.1 /tmp/mide-a4.2 2>/dev/null | awk '{d = $3 - $2; if (d > 0) print d, $1}' | sort -rn | head -12
awk -v s=$((MIN * 60)) 'NR==FNR {a += $1; next} {b += $1} END {printf "total: %d ticks = %.1f %% de un nucleo\n", b - a, (b - a) / s}' /tmp/mide-a4.1 /tmp/mide-a4.2
grep -E '^(mem_rss_mb|mem_gc_pausas_ms|mem_gc_pausa_max_ms|mem_gc_cuantas|mem_gc_por_min)=' /run/rocola-vivo.txt 2>/dev/null | tr '\n' ' '; echo
} | tee "$SALIDA"
rm -f /tmp/mide-a4.1 /tmp/mide-a4.2
