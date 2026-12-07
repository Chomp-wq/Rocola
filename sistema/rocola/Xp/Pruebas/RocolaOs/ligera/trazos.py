#!/usr/bin/env python3
# LO QUE DIBUJA UN CUADRO MEDIO DE UNA CINTA DE LA TARJETA (ROCOLA_CINTA), para comparar la calidad «Ligera» con las demas (la 53, encargo O): por cada llamada de dibujo con
# mallas (DrawStars: estrellas y resplandores; DrawMesh y DrawMeshAdd: adornos, lluvia, aurora; DrawQuads: nebulosas y via lactea con textura) el promedio por cuadro de los
# vertices que manda y de las llamadas, y el total. Con la maquina cargada los cuadros de dos corridas no son los mismos (el reloj manda): se comparan promedios.
#   trazos.py CINTA                    -> una linea JSON
#   trazos.py mas CINTA_A CINTA_B [R]  -> sale con 0 si en B se mandan menos vertices por cuadro que en A (con R: B <= R * A)
import sys, os, struct, json, collections
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'cielo'))
import cinta as C


def trazos(ruta):
    cuadros = collections.defaultdict(list)
    actual = {}
    for tipo, datos in C.lee(ruta):
        if tipo != 2:
            continue
        disp, metodo = struct.unpack_from('<iB', datos, 0)
        args = datos[13:]
        if metodo == 5:
            actual[disp] = collections.Counter()
            continue
        if metodo == 6:
            if disp in actual:
                cuadros[disp].append(actual.pop(disp))
            continue
        if disp not in actual or metodo == 9:
            continue
        if metodo in (8, 14):
            o = 12
            if len(args) >= o + 8:
                actual[disp]['v:' + C.NOMBRES[metodo]] += struct.unpack_from('<i', args, o)[0]
                actual[disp]['llamadas:' + C.NOMBRES[metodo]] += 1
        elif metodo in (10, 11):
            if len(args) >= 4:
                actual[disp]['v:' + C.NOMBRES[metodo]] += struct.unpack_from('<i', args, 0)[0]
                actual[disp]['llamadas:' + C.NOMBRES[metodo]] += 1
    if not cuadros:
        return {'cuadros': 0}
    disp = max(cuadros, key=lambda k: len(cuadros[k]))
    cs = cuadros[disp]
    tot = collections.Counter()
    for c in cs:
        tot.update(c)
    r = {k: round(v / len(cs), 1) for k, v in sorted(tot.items())}
    r['cuadros'] = len(cs)
    r['vertices_por_cuadro'] = round(sum(v for k, v in tot.items() if k.startswith('v:')) / len(cs), 1)
    return r


if __name__ == '__main__':
    if sys.argv[1] == 'mas':
        a, b = trazos(sys.argv[2]), trazos(sys.argv[3])
        ratio = float(sys.argv[4]) if len(sys.argv) > 4 else 1.0
        print('A: %s vertices por cuadro (%d cuadros); B: %s (%d cuadros)' % (a.get('vertices_por_cuadro'), a['cuadros'], b.get('vertices_por_cuadro'), b['cuadros']))
        sys.exit(0 if b.get('vertices_por_cuadro', 0) <= ratio * a.get('vertices_por_cuadro', 0) else 1)
    print(json.dumps(trazos(sys.argv[1])))
