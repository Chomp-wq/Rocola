#!/bin/bash
# EL BANCO, PASO 1 (la 55, encargo B): compila.sh ETIQUETA FUENTE [aot|jit|ambos]
#   FUENTE: un commit o una rama del repositorio (se saca con git archive) o una carpeta «sistema/rocola/Xp» (se copia).
#   Arma una COPIA de trabajo (nunca toca el repositorio): el programa tal cual + BancoMide/Mide.cs (la funcion «banco-medir») y Contador.cs (los
#   contadores de la tarjeta) + las llamadas a OpenGL de Gl.cs y GlMas.cs envueltas (envuelve_gl.py). Lo compila como va en la rocola (RocolaXp.csproj,
#   -p:RocolaPerfil=a4; el GC de servidor y todo lo demas del csproj) en $T/bin/ETIQUETA-aot (NativeAOT) y/o ETIQUETA-jit.
#   T (la carpeta de trabajo; /root/rocola-trabajo/v55/B de fabrica).
set -u
E="${1:?uso: compila.sh ETIQUETA FUENTE [aot|jit|ambos]}"; F="${2:?falta la FUENTE}"; Q="${3:-aot}"
G=$(cd "$(dirname "$0")" && pwd); T=${T:-/root/rocola-trabajo/v55/B}
S="$T/src-$E"; rm -rf "$S"; mkdir -p "$S" "$T/bin"
if [ -d "$F" ]; then
  X=$(cd "$F" && pwd); mkdir -p "$S/sistema/rocola"; cp -r "$X" "$S/sistema/rocola/Xp"; cp -r "$X/../Consola" "$S/sistema/rocola/Consola"; cp -r "$X/../Motor" "$S/sistema/rocola/Motor"
  com=carpeta
else
  RAIZ=$(cd "$G" && git rev-parse --show-toplevel)
  ( cd "$RAIZ" && git archive "$F" sistema/rocola/Xp sistema/rocola/Consola sistema/rocola/Motor ) | tar -x -C "$S" || exit 1
  com=$( cd "$G" && git rev-parse --short "$F" )
fi
XP="$S/sistema/rocola/Xp"; rm -rf "$XP/Pruebas" "$XP/OBRA_49" "$XP/VIDEOS_SIN_SOPORTE" "$XP/bin" "$XP/obj"
mkdir -p "$XP/BancoMide"; cp "$G/BancoMide/Mide.cs" "$G/BancoMide/Contador.cs" "$XP/BancoMide/"
python3 "$G/envuelve_gl.py" "$S/sistema/rocola/Consola/Pantalla/Gl.cs" || exit 1
python3 "$G/envuelve_gl.py" "$XP/Nativo/GlMas.cs" || exit 1
cd "$XP" || exit 1
if [ "$Q" != aot ]; then
  rm -rf "$T/bin/$E-jit"; dotnet build RocolaXp.csproj -c Release -nologo -v q -p:RocolaPerfil=a4 -p:RocolaCommit=$com -o "$T/bin/$E-jit" 2>&1 | grep -E ' error |rror\(s\)|arning\(s\)'
fi
if [ "$Q" != jit ]; then
  for intento in 1 2; do   # (una vez fallo con un obj sin crear: se vuelve a intentar con obj limpio)
    rm -rf "$T/bin/$E-aot" obj; dotnet publish RocolaXp.csproj -c Release -r linux-x64 -nologo -v q -p:RocolaPerfil=a4 -p:RocolaCommit=$com -o "$T/bin/$E-aot" 2>&1 | grep -E 'error|rror\(s\)|arning|IL[0-9]'
    [ -f "$T/bin/$E-aot/rocola-xp" ] && break
  done
  [ -f "$T/bin/$E-aot/rocola-xp" ] || { echo "NO SE COMPILO $E (aot)"; exit 1; }
  rm -f "$T/bin/$E-aot"/*.dbg
fi
ls -la "$T/bin/$E-aot/rocola-xp" "$T/bin/$E-jit/rocola-xp.dll" 2>&1 | grep -v "No such"
rm -rf "$S"
