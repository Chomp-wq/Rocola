#!/usr/bin/env python3
# envuelve_gl.py ARCHIVO: en una COPIA de Consola/Pantalla/Gl.cs o de Nativo/GlMas.cs, cada llamada a OpenGL que cuenta el banco (BancoMide/Contador.cs)
# se renombra NOMBRE_R y se agrega, al lado, una envoltura con el nombre de antes que primero llama a Rocola.Pantalla.Banco.NOMBRE y despues a la
# de verdad. Nunca se corre sobre el repositorio: compila.sh lo hace en su copia de trabajo.
import re, sys
archivo = sys.argv[1]
NOMBRES = {"Clear", "DrawArrays", "DrawElements", "TexImage2D", "TexSubImage2D", "VertexAttribPointer", "BindBuffer", "BufferData", "BufferSubData", "BindFramebuffer", "Viewport", "ReadPixels"}   # (DrawElements: la 55, PG, la malla G con indices)
pat = re.compile(r'^(\s*\[DllImport\([^\]]*\)\])\s*internal static extern (\w+\*?) (\w+)\((.*)\);\s*$')
sal = []; n = 0
for l in open(archivo, encoding="utf-8").read().split("\n"):
    m = pat.match(l)
    if m and m.group(3) in NOMBRES:
        dll, ret, nom, args = m.groups()
        nombres = [a.strip().split()[-1] for a in args.split(",")] if args.strip() else []
        sal.append("%s internal static extern %s %s_R(%s);" % (dll, ret, nom, args))
        llamada = "%s_R(%s)" % (nom, ", ".join(nombres))
        sal.append("        internal static %s %s(%s) { Rocola.Pantalla.Banco.%s(%s); %s%s; }" % (ret, nom, args, nom, ", ".join(nombres), "" if ret == "void" else "return ", llamada))
        n += 1
    else:
        sal.append(l)
open(archivo, "w", encoding="utf-8").write("\n".join(sal))
print("%s: %d llamadas envueltas" % (archivo, n))
