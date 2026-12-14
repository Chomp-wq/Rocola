#!/usr/bin/env python3
# muestrea.py PID SALIDA.tsv [CADA_S]: cada CADA_S segundos (2) apunta de cada hilo de PID (nombre, despertares voluntarios y no voluntarios, utime y stime en ticks)
# y del proceso (utime+stime, bytes leidos del disco). Termina cuando el proceso muere. Columnas: t tid comm vol nonvol utime stime ; y renglones «P t cpu_ticks rchar read_bytes».
import os, sys, time
pid, out = sys.argv[1], sys.argv[2]; cada = float(sys.argv[3]) if len(sys.argv) > 3 else 2.0
t0 = time.time(); tick = os.sysconf("SC_CLK_TCK")
with open(out, "w") as f:
    f.write("# tick=%d\n" % tick)
    while os.path.exists("/proc/%s" % pid):
        t = time.time() - t0; ls = []
        try:
            for tid in os.listdir("/proc/%s/task" % pid):
                b = "/proc/%s/task/%s/" % (pid, tid)
                try:
                    comm = open(b + "comm").read().strip()
                    vol = nov = 0
                    for l in open(b + "status"):
                        if l.startswith("voluntary_ctxt"): vol = int(l.split()[1])
                        elif l.startswith("nonvoluntary_ctxt"): nov = int(l.split()[1])
                    s = open(b + "stat").read(); s = s[s.rindex(")") + 2:].split()
                    ls.append("%.2f\t%s\t%s\t%d\t%d\t%s\t%s\n" % (t, tid, comm.replace("\t", " "), vol, nov, s[11], s[12]))
                except OSError: pass
            s = open("/proc/%s/stat" % pid).read(); s = s[s.rindex(")") + 2:].split()
            io = {}
            for l in open("/proc/%s/io" % pid): k, v = l.split(":"); io[k] = int(v)
            ls.append("P\t%.2f\t%d\t%d\t%d\n" % (t, int(s[11]) + int(s[12]), io.get("rchar", 0), io.get("read_bytes", 0)))
        except OSError: break
        f.write("".join(ls)); f.flush()
        time.sleep(cada)
