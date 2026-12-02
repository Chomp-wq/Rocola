# Código muerto: cómo se busca y cómo se quita (2-12-2026)

Petición del dueño: «Busca código muerto en todo el programa». Esta carpeta guarda la herramienta con la que se buscó, para repetirlo.
No es una prueba del programa: no entra en ninguna batería.

## Qué hace `Muerto.cs`

Compila el programa con el mismo compilador (Roslyn, el del SDK) y los MISMOS argumentos que la compilación de verdad, y marca todo lo que
se alcanza desde las raíces: `Main`, los `[ModuleInitializer]`, los `[UnmanagedCallersOnly]` y lo que nombran los atributos. Sigue las
referencias por símbolo (no por texto); para lo virtual y las interfaces cuenta solo los tipos que alguien crea (RTA), y da por llamado lo
que el entorno llama en un tipo creado (`ToString`, `Dispose`, `Equals`, los operadores, lo que implementa una interfaz de .NET). Lo que
no se alcanza es candidato a muerto.

Escribe en la carpeta de salida:

- `muerto.tsv`: todo lo inalcanzable (archivo, líneas, clase de símbolo, nombre).
- `quitar.tsv`: lo que se puede quitar borrando LÍNEAS ENTERAS sin tocar nada más (lo que usa `aplica.py`).
- `dejar.tsv`: lo inalcanzable que NO se quita, con el motivo (campo que solo se escribe, constante de una tabla de una API, enlace
  P/Invoke, dato de una estructura que se pasa a C, miembro que comparte declaración con otro vivo, archivo enlazado del programa
  retirado, lo de los videos…).
- `nunca_se_crea.tsv`: clases que nadie crea. `metodos.tsv`: cada método, vivo o muerto (para `cruza.py`). `avisos.tsv`, `apagado.tsv`.

## Los pasos

Desde `sistema/rocola/Xp` (lo pesado, con `nice` y sin baterías a la vez):

1. **Los argumentos del compilador:**
   `dotnet build RocolaXp.csproj -c Release -o /tmp/muerto-bin --disable-build-servers -v:detailed > /tmp/muerto-build.log`
   `grep -m1 'Roslyn/bincore/csc /noconfig' /tmp/muerto-build.log | sed 's/^ *//' > /tmp/csc.args`
2. **La herramienta:** `dotnet build Pruebas/CodigoMuerto/Muerto.csproj -c Release -o /tmp/muerto-herr`
   `dotnet /tmp/muerto-herr/Muerto.dll /tmp/csc.args "$PWD" /tmp/muerto-sal`
3. **Comprobar contra el binario de verdad (NativeAOT):** publicar con `-p:IlcGenerateMapFile=true` y sacar los métodos del mapa:
   `grep -o '<MethodCode Name="rocola_xp_[^"]*"' obj/Release/net10.0/linux-x64/native/rocola-xp.map.xml | sed 's/.*Name="//; s/"$//' > /tmp/mapa-metodos.txt`
   `python3 Pruebas/CodigoMuerto/cruza.py /tmp/muerto-sal/metodos.tsv /tmp/mapa-metodos.txt`
   Nada de lo que la herramienta da por muerto debe estar en el binario (el 2-12-2026: 490 ausentes, 25 con una sobrecarga viva del mismo
   nombre y 16 «conflictos» que eran el `Invoke` de un delegado).
4. **Mirar la lista antes de quitar.** Un miembro «sin uso» de `Codigo/` puede ser una función de XP que falta conectar (regla del
   7-11-2026): mirar si en `Rocola/` se usa. Los VIDEOS no se tocan (sin soporte: ni se quitan).
5. **Quitar:** `python3 Pruebas/CodigoMuerto/aplica.py /tmp/muerto-sal/quitar.tsv [clases…]` (borra las líneas y pone al día
   `RocolaOs/GANCHOS.tsv`). Compilar (0 errores) y repetir desde el paso 1 hasta que no salga nada nuevo (lo que solo usaba lo quitado).
6. **LAS PRUEBAS QUE SE COMPILAN APARTE (no saltarse):** los proyectos de `Pruebas/**` y `../Pruebas` meten fuentes del programa y llaman
   a miembros que el programa no usa (`RecorteLienzo.Quita`, `TextoGdi.Mide`, `Pixel.Arco`, `AtraccionSemanaDatos.ClaveDia`…). Para la
   herramienta están muertos; para esas pruebas no. Después de quitar:
   `python3 Pruebas/CodigoMuerto/arneses.py ANTES DESPUES /tmp/muerto-arneses /tmp/muerto-sal/quitar.tsv Xp/Pruebas/…/X.csproj …`
   compila cada proyecto, lee los errores y devuelve SOLO los miembros quitados que esos errores nombran (con `devuelve.py`). Las pruebas
   que compilan un solo archivo con `csc` o `dotnet run` dentro de un `prueba.sh` (p. ej. `Pruebas/RocolaOs/atraccion-semana/Prueba.cs`)
   no las ve: buscarlas con `grep -rn "RocolaOs/\|Nativo/\|Plataforma/\|Codigo/" Pruebas --include=*.sh --include=*.csproj`.
   Errores que ya estaban y no son de la limpieza: los proyectos que necesitan la referencia congelada
   (`/root/rocola-trabajo/referencia-xp`, `Rocola.NativoViejo`, `Dibujo2D.cs`), que no está en una máquina nueva.
7. **Si se tocó `Codigo/`, mover la base de los ganchos:** `Pruebas/RocolaOs/ganchos_base.py` (sus pasos, en su cabecera) y
   `python3 Pruebas/RocolaOs/ganchos.py` → `TODO BIEN`.
8. **Comprobar que nada cambió:** `--prueba-unica`, las órdenes del sonido y `hashcadena` (las 26 huellas), las huellas del cielo, y el
   binario NativeAOT: los mismos métodos y los mismos bytes de código salvo los cuerpos que llevan un número de línea
   (`[CallerLineNumber]` en `Nativo/PantallaRocola.cs` `Encola` y `Nativo/Reloj.cs`: al quitar líneas de arriba cambia esa constante).

## Lo que la herramienta NO sabe

- Las pruebas aparte (paso 6).
- La reflexión por nombre (el programa no la usa: NativeAOT) y lo que se llama desde C por puntero sin `[UnmanagedCallersOnly]`.
- Si un campo que solo se escribe hace falta (una estructura que lee el núcleo, un dato que se vuelca en el diagnóstico): por eso no los
  quita.
- Los guiones del sistema (`rootfs_overlay`): se miraron a mano (ninguna función sin uso).

## Lo que quedó sin quitar el 2-12-2026 (a sabiendas)

Campos que solo se escriben (186), constantes de tablas de API (74), enlaces P/Invoke (14), datos de estructuras (43), lo de los tres
archivos enlazados del programa retirado (`../Motor/Botones.cs`, `../Consola/Pantalla/Kms.cs`, `Gl.cs`: 26), miembros que comparten
declaración (25), lo de los videos (7) y cuatro clases que nadie crea pero que otro código nombra (`PruebaBanda`, `FuenteOriginal`,
`ListadoCarpeta` y `Botones`). Y lo que solo decide el dueño: el paquete `rocola-spotify` del sistema, las carpetas
`sistema/rocola/Consola` y `Motor`, las demos de `herramientas/` y las pruebas del port que dependen de la referencia congelada.
