// LA PRUEBA DE LA FIRMA SIN OBJETOS POR ARCHIVO (8-12-2026, la 55, encargo PB). `rocola-xp --prueba-firma [-n VUELTAS] CARPETA...` corre aqui y acaba.
// Por cada CARPETA (una raiz de la musica: se recorre entera, como RootSigCaptured):
//   1. LA FIRMA con lo de antes (FirmaCarpeta, RocolaOsFirmaDeAntes) y con lo de ahora (RocolaOsFirmaCarpeta): IGUAL letra por letra (y la que no use
//      la memoria del recorrido, RootSig, tambien);
//   2. LA MEMORIA DEL RECORRIDO (ScanDirectoryMemo, la que llena la firma para que el escaneo no vuelva a leer las carpetas): la misma cuenta de bytes y
//      de rutas, y carpeta por carpeta las mismas rutas en el mismo orden (Take de cada carpeta en las dos);
//   3. cuantas carpetas hizo lo de ahora y cuantas paso a lo de antes;
//   4. LO QUE CUESTA (con -n VUELTAS): la mediana de lo que tarda y de lo que pide de memoria una firma entera, lo de antes y lo de ahora intercalados.
// Sale con 0 si todo es igual.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPruebaFirma() { RocolaOsOrdenes.Si("--prueba-firma", RocolaOsFirmaPrueba); }

        private static int RocolaOsFirmaPrueba(string[] a)
        {
            int vueltas = 0; List<string> raices = new List<string>();
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == "-n" && i + 1 < a.Length) { vueltas = int.Parse(a[++i], CultureInfo.InvariantCulture); continue; }
                raices.Add(a[i]);
            }
            if (raices.Count == 0) { Console.Error.WriteLine("uso: rocola-xp --prueba-firma [-n VUELTAS] CARPETA..."); return 2; }
            int bien = 0, mal = 0;
            RocolaOsFirmaDevueltasDonde = new List<string>();
            Action<bool, string> es = delegate (bool ok, string que) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que); };
            foreach (string raiz in raices)
            {
                // 1 y 2. la firma y la memoria del recorrido, con lo de antes y con lo de ahora
                ScanDirectoryMemo ma = new ScanDirectoryMemo(), mn = new ScanDirectoryMemo();
                RocolaOsFirmaDeAntes = true; string fa = RootSigCaptured(raiz, ma); string sa = RootSig(raiz);
                RocolaOsFirmaDeAntes = false; long h0 = RocolaOsFirmaHechas, d0 = RocolaOsFirmaDevueltas;
                string fn = RootSigCaptured(raiz, mn); string sn = RootSig(raiz);
                long hechas = RocolaOsFirmaHechas - h0, devueltas = RocolaOsFirmaDevueltas - d0;
                es(fa == fn && sa == sn && fa == sa, "«" + raiz + "»: la firma de ahora es la de antes (" + fn + (fa != fn ? "; antes " + fa : "") + (sa != sn ? "; sin memoria antes " + sa + " y ahora " + sn : "") + ")");
                Console.WriteLine("     ahora hizo " + (hechas / 2) + " carpetas y paso " + (devueltas / 2) + " a lo de antes");
                lock (RocolaOsFirmaDevueltasDonde) { foreach (string x in RocolaOsFirmaDevueltasDonde) Console.WriteLine("       a lo de antes: " + (x.Length > 160 ? "..." + x.Substring(x.Length - 160) : x)); RocolaOsFirmaDevueltasDonde.Clear(); }
                string dif = null; int carpetas = 0, rutas = 0;
                if (ma.Bytes != mn.Bytes || ma.Paths != mn.Paths) dif = "la memoria: antes " + ma.Bytes + " bytes y " + ma.Paths + " rutas, ahora " + mn.Bytes + " y " + mn.Paths;
                Stack<string> pila = new Stack<string>(); pila.Push(Path.GetFullPath(raiz));
                HashSet<string> vistas = new HashSet<string>(StringComparer.Ordinal);
                while (pila.Count > 0 && dif == null)
                {
                    string dir = pila.Pop();
                    if (!vistas.Add(dir)) continue;
                    string[] fa1, sa1, fn1, sn1;
                    bool ta = ma.Take(dir, out fa1, out sa1), tn = mn.Take(dir, out fn1, out sn1);
                    if (ta != tn) { dif = "«" + dir + "»: en la memoria " + (ta ? "antes si y ahora no" : "antes no y ahora si"); break; }
                    if (ta)
                    {
                        carpetas++; rutas += fa1.Length + sa1.Length;
                        if (!RocolaOsIgualesArr(fa1, fn1)) dif = "«" + dir + "»: los archivos de la memoria";
                        else if (!RocolaOsIgualesArr(sa1, sn1)) dif = "«" + dir + "»: las carpetas de la memoria";
                    }
                    string[] subs;
                    try { subs = Directory.GetDirectories(dir); } catch { continue; }
                    foreach (string s in subs) if (!EsAtajo(s) && !EsCarpetaDelSistema(s)) pila.Push(s);
                }
                if (dif == null && (ma.Paths != 0 || mn.Paths != 0)) dif = "quedan rutas en la memoria que no se recorrieron (antes " + ma.Paths + ", ahora " + mn.Paths + ")";
                es(dif == null, "«" + raiz + "»: la memoria del recorrido es la de antes (" + carpetas + " carpetas, " + rutas + " rutas)" + (dif != null ? ": " + dif : ""));
                // 4. lo que cuesta
                if (vueltas > 0)
                {
                    List<double> msA = new List<double>(), msN = new List<double>(); List<long> kbA = new List<long>(), kbN = new List<long>();
                    List<double> cpuA = new List<double>(), cpuN = new List<double>();
                    Process yo = Process.GetCurrentProcess();
                    for (int v = 0; v < vueltas; v++)
                    {
                        for (int q = 0; q < 2; q++)
                        {
                            bool antes = (v + q) % 2 == 0;   // (intercalados: una vuelta empieza lo de antes y la otra lo de ahora)
                            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                            RocolaOsFirmaDeAntes = antes;
                            ScanDirectoryMemo m = new ScanDirectoryMemo();
                            yo.Refresh(); TimeSpan c0 = yo.TotalProcessorTime;
                            long b0 = GC.GetAllocatedBytesForCurrentThread(); Stopwatch sw = Stopwatch.StartNew();
                            RootSigCaptured(raiz, m);
                            double ms = sw.Elapsed.TotalMilliseconds; long kb = (GC.GetAllocatedBytesForCurrentThread() - b0) / 1024;
                            yo.Refresh(); double cpu = (yo.TotalProcessorTime - c0).TotalMilliseconds;
                            if (antes) { msA.Add(ms); kbA.Add(kb); cpuA.Add(cpu); } else { msN.Add(ms); kbN.Add(kb); cpuN.Add(cpu); }
                        }
                    }
                    RocolaOsFirmaDeAntes = false;
                    msA.Sort(); msN.Sort(); kbA.Sort(); kbN.Sort(); cpuA.Sort(); cpuN.Sort();
                    Console.WriteLine("     lo que cuesta una firma (mediana de " + vueltas + "): antes " + msA[vueltas / 2].ToString("0", CultureInfo.InvariantCulture) + " ms ("
                        + cpuA[vueltas / 2].ToString("0", CultureInfo.InvariantCulture) + " ms de procesador) y " + kbA[vueltas / 2] + " KB pedidos; ahora "
                        + msN[vueltas / 2].ToString("0", CultureInfo.InvariantCulture) + " ms (" + cpuN[vueltas / 2].ToString("0", CultureInfo.InvariantCulture) + " ms de procesador) y " + kbN[vueltas / 2] + " KB pedidos");
                }
            }
            Console.WriteLine((mal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
        private static bool RocolaOsIgualesArr(string[] a, string[] b)
        {
            if (a == null || b == null) return a == b;
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
            return true;
        }
    }
}
