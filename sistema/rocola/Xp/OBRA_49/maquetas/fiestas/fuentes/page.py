# escribe index.html en la carpeta que se le pase
import sys, os, html
DEST = sys.argv[1]
def e(s): return html.escape(s, quote=False)

def par(img_hoy, img_prop, tit_hoy='Hoy', tit_prop='Propuesta', alt=''):
    h = f'<figure><img loading="lazy" src="{img_hoy}" alt="{e(alt)} (hoy)"><figcaption>{tit_hoy}</figcaption></figure>' if img_hoy else ''
    p = f'<figure class="prop"><img loading="lazy" src="{img_prop}" alt="{e(alt)} (propuesta)"><figcaption>{tit_prop}</figcaption></figure>' if img_prop else ''
    return f'<div class="par">{h}{p}</div>'

def tabla(filas):
    out = '<div class="tabla">'
    for et, h, p in filas:
        hh = f'<div class="c hoy"><i>Hoy</i> {e(h)}</div>' if h and h != '—' else '<div class="c hoy"></div>'
        out += f'<div class="fila"><b>{e(et)}</b>{hh}<div class="c pro"><i>Propuesta</i> {e(p)}</div></div>'
    return out + '</div>'

def tarjeta(id_, nombre, cuando, im_hoy, im_prop, filas, nota='', rec=None, se_queda=False):
    etq = ''
    if rec is True: etq = '<span class="rec si">Recomendada</span>'
    elif rec is False: etq = '<span class="rec no">No la recomiendo</span>'
    elif rec == 'a': etq = '<span class="rec med">Como quieras</span>'
    cuerpo = par(im_hoy, im_prop if not se_queda else None, alt=nombre)
    if se_queda: cuerpo = f'<div class="par uno">' + f'<figure><img loading="lazy" src="{im_hoy}" alt="{e(nombre)} (hoy)"><figcaption>Hoy, y se queda así</figcaption></figure></div>'
    return f'<section class="tarjeta" id="{id_}"><h3>{e(nombre)} {etq}</h3><p class="cuando">{e(cuando)}</p>{cuerpo}{tabla(filas) if filas else ""}{"<p class=nota>"+e(nota)+"</p>" if nota else ""}</section>'

H = []
H.append('''<!doctype html>
<html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Las fiestas del cielo</title>
<style>
:root{--bg:#f4f1ea;--tx:#1d2230;--mut:#5a6275;--card:#ffffff;--bd:#d9d3c6;--ac:#b3261e;--ac2:#1f6f43;--prop:#1f6f43;--hoy:#7a6a3a;--chip:#e9e3d3}
@media (prefers-color-scheme:dark){:root:not([data-theme="light"]){--bg:#10131c;--tx:#e8eaf2;--mut:#9aa3b8;--card:#181c29;--bd:#2c3347;--ac:#ff8a80;--ac2:#7fd6a0;--prop:#7fd6a0;--hoy:#d7c47a;--chip:#232940}}
:root[data-theme="dark"]{--bg:#10131c;--tx:#e8eaf2;--mut:#9aa3b8;--card:#181c29;--bd:#2c3347;--ac:#ff8a80;--ac2:#7fd6a0;--prop:#7fd6a0;--hoy:#d7c47a;--chip:#232940}
*{box-sizing:border-box}
html{-webkit-text-size-adjust:100%}
body{margin:0;background:var(--bg);color:var(--tx);font:17px/1.5 "Segoe UI",system-ui,-apple-system,Roboto,sans-serif}
main{max-width:1100px;margin:0 auto;padding:20px 16px 80px}
h1{font-size:2rem;margin:.4em 0 .2em}h2{font-size:1.5rem;margin:2em 0 .4em;border-bottom:2px solid var(--bd);padding-bottom:.2em}h3{font-size:1.25rem;margin:.2em 0}
p{margin:.5em 0}.mut{color:var(--mut)}
.reglas{background:var(--card);border:1px solid var(--bd);border-radius:12px;padding:12px 16px}.reglas li{margin:.3em 0}
.tarjeta{background:var(--card);border:1px solid var(--bd);border-radius:14px;padding:14px;margin:18px 0}
.cuando{color:var(--mut);margin:.1em 0 .6em}
.par{display:grid;grid-template-columns:1fr 1fr;gap:10px}.par.uno{grid-template-columns:1fr;max-width:520px}
figure{margin:0}figure img{display:block;width:100%;height:auto;border-radius:8px;border:2px solid var(--bd)}
figure.prop img{border-color:var(--prop)}
figcaption{font-weight:600;margin:.3em 0 0;color:var(--hoy)}figure.prop figcaption{color:var(--prop)}
.tabla{margin-top:12px;display:grid;gap:8px}.fila{display:grid;grid-template-columns:130px 1fr 1fr;gap:8px;align-items:start;border-top:1px solid var(--bd);padding-top:8px}
.fila b{color:var(--mut)}.c i{font-style:normal;font-size:.78em;text-transform:uppercase;letter-spacing:.04em;margin-right:.4em;color:var(--mut)}
.c.pro i{color:var(--prop)}
.nota{background:var(--chip);border-radius:8px;padding:8px 12px;margin-top:10px}
.rec{font-size:.72rem;border-radius:99px;padding:2px 10px;vertical-align:middle;margin-left:.4em;font-weight:700}
.rec.si{background:#1f6f43;color:#fff}.rec.no{background:#8a2b2b;color:#fff}.rec.med{background:var(--chip);color:var(--tx)}
.var3{display:grid;grid-template-columns:repeat(3,1fr);gap:10px}.var3 figure img{border-color:var(--bd)}
.grande .par{grid-template-columns:1fr 1fr}
ol.dec li{margin:.5em 0}ol.dec{background:var(--card);border:1px solid var(--bd);border-radius:12px;padding:14px 14px 14px 36px}
@media (max-width:760px){.par,.var3{grid-template-columns:1fr}.fila{grid-template-columns:1fr}}
nav a{color:var(--ac2);margin-right:.7em;white-space:nowrap}
</style></head><body><main>
<h1>Las fiestas del cielo</h1>
<p class="mut">Maqueta para que decidas cómo se verá cada fecha antes de programar nada. En cada tarjeta, a la izquierda la captura REAL de hoy (de noche, en el escaparate) y a la derecha la PROPUESTA, dibujada encima en el mismo estilo del programa. Nada de esto está programado todavía.</p>
<nav><a href="#navidad">Navidad</a><a href="#calendario">Las 16 fechas</a><a href="#nuevas">Fiestas nuevas</a><a href="#tus">Tus fechas</a><a href="#decisiones">Decisiones</a></nav>
<div class="reglas"><b>Lo que pediste, y cómo lo cumple la propuesta</b><ul>
<li><b>La Navidad deja de parecer noche mexicana:</b> sin papel picado, con guirnalda de pino, esferas, moños, foquitos cálidos, estrellas doradas y copos, en rojo, verde, dorado y blanco.</li>
<li><b>Fuera las nochebuenas</b> (la flor roja): solo estaban en la Navidad; se quitan.</li>
<li><b>El papel picado solo donde es de la fiesta:</b> Independencia, Revolución, Muertos y Posadas. Las demás fechas cuelgan lo suyo (estrellas, corazones, flores, notas, banderitas…).</li>
<li><b>Más fiestas de México:</b> Halloween seguro, y una lista de candidatas para que elijas.</li>
<li><b>Lo de siempre se respeta:</b> todo va detrás de portadas y textos (la letra se sigue leyendo), la calma baja todo al 35 % mientras alguien elige, nada cambia de lugar, y con todo apagado la rocola es la de siempre. La aurora toma los colores de la fecha solo cuando no suena música (decisión del 4 de diciembre); con música vuelve a los colores de la canción.</li></ul></div>
''')

# ============================================================ NAVIDAD
H.append('<h2 id="navidad">Navidad (del 1 al 11, del 13 al 15 y del 24 al 31 de diciembre)</h2><div class="tarjeta grande">')
H.append('<h3>Escaparate (la pantalla de espera)</h3>' + par('hoy-navidad-escaparate.jpg', 'prop-navidad-escaparate.jpg', alt='Navidad, escaparate'))
H.append('<h3>Reposo con música (la letra de la canción)</h3>' + par('hoy-navidad-reposo.jpg', 'prop-navidad-reposo.jpg', alt='Navidad, reposo'))
H.append('<p class="mut">En el reposo con música la aurora lleva los colores de la canción, no los de la fecha.</p>')
H.append('<h3>La pared de discos (tenue)</h3>' + par('hoy-navidad-pared.jpg', 'prop-navidad-pared.jpg', alt='Navidad, pared'))
H.append('<p class="mut">En la pared no hay guirnalda (arriba van los botones): solo la fila del horizonte, un poco de nieve y las estrellas, más suaves.</p>')
H.append(tabla([
    ('Cuelga', 'Papel picado rojo, verde y dorado con esferas: parece noche mexicana.', 'Guirnalda de pino verde con esferas rojas, doradas y blancas, moños rojos y foquitos cálidos; de ella cuelgan estrellas doradas, esferas y copos. Sin papel picado.'),
    ('Flota', 'Copos, nieve fina y nochebuenas (la flor roja).', 'Copos de seis brazos, nieve fina y estrellitas doradas con un poco de brillo. Sin nochebuenas.'),
    ('Fila del horizonte', 'Cadena de foquitos de colores.', 'Arbolitos de Navidad con foquitos y estrella, con algún regalo entre ellos, y un resplandor cálido sobre la raya.'),
    ('Colores', 'Rojo, verde y dorado muy saturados, como de feria.', 'Rojo, verde, dorado y blanco; el verde del pino y el rojo de los moños mandan.'),
    ('Aurora (sin música)', 'Rojo, verde y dorado.', 'Rojo, verde, dorado y blanco.'),
]))
H.append('<h3>¿Cuántos foquitos? (tres versiones de la guirnalda)</h3><div class="var3"><figure><img loading="lazy" src="prop-navidad-B.jpg" alt="Pocos foquitos"><figcaption>B · Pocos foquitos</figcaption></figure><figure class="prop"><img loading="lazy" src="prop-navidad-escaparate.jpg" alt="Foquitos medios"><figcaption>A · Medios (recomendada)</figcaption></figure><figure><img loading="lazy" src="prop-navidad-C.jpg" alt="Muchos foquitos"><figcaption>C · Muchos foquitos</figcaption></figure></div>')
H.append('<p class="nota">Diciembre sigue igual que hoy: la Guadalupana solo el 12, las Posadas del 16 al 23 (con su papel picado, que es de ellas), y Navidad el resto. El 24 ya es Navidad.</p></div>')

# ============================================================ LAS 16 FECHAS
H.append('<h2 id="calendario">Las fechas del calendario</h2><p class="mut">Las de papel picado (Independencia, Revolución, Muertos y Posadas) se quedan como están. Las demás cambian el papel picado por algo propio de su fiesta. Los fuegos de Año Nuevo y del Grito no cambian.</p>')
T = []
T.append(tarjeta('anio_nuevo', 'Año Nuevo', '1 de enero (los fuegos y la cuenta de 10 segundos empiezan a las 23:59:50 del 31 y no cambian)', 'hoy-anio_nuevo.jpg', 'prop-anio_nuevo.jpg', [
    ('Cuelga', 'Papel picado dorado y plata.', 'Banderines lisos en triángulo, dorados y plateados, con estrellas y globos plateados colgando.'),
    ('Flota', 'Confeti, serpentinas y chispas.', 'Igual: confeti dorado y plata, serpentinas, chispas de cuatro puntas.'),
    ('Fila del horizonte', 'Estrellas que titilan.', 'Igual (chispas doradas y plateadas).'),
    ('Colores / aurora', 'Oro y plata.', 'Oro y plata.')]))
T.append(tarjeta('reyes', 'Día de Reyes', '6 de enero', 'hoy-reyes.jpg', 'prop-reyes.jpg', [
    ('Cuelga', 'Papel picado oro y azul.', 'Banderines en triángulo azul rey y oro; de algunos cuelgan coronas y estrellas.'),
    ('Flota', 'La estrella guía grande, coronas y chispas.', 'Igual: la estrella guía grande con sus rayos, coronas y chispas doradas.'),
    ('Fila del horizonte', 'Estrellas que titilan.', 'Estrellas doradas y azul claro.'),
    ('Colores / aurora', 'Oro y azul.', 'Oro y azul rey.')]))
T.append(tarjeta('candelaria', 'Día de la Candelaria', '2 de febrero', 'hoy-candelaria.jpg', 'prop-candelaria.jpg', [
    ('Cuelga', 'Papel picado rojo y blanco con farolitos.', 'Una cuerda de farolitos rojos y blancos de distinta altura. Sin papel picado.'),
    ('Flota', 'Farolitos que suben.', 'Igual, con algunas chispas de luz de vela.'),
    ('Fila del horizonte', 'Farolitos.', 'Velas y farolitos, alternados.'),
    ('Colores / aurora', 'Rojo y blanco.', 'Rojo y blanco, con un toque cálido de vela.')]))
T.append(tarjeta('amor', 'Amor y amistad', '14 de febrero', 'hoy-amor.jpg', 'prop-amor.jpg', [
    ('Cuelga', 'Papel picado rosa y rojo con calado de flor.', 'Corazones rosas y rojos colgando de la cuerda. Sin papel picado.'),
    ('Flota', 'Corazones que suben y pétalos.', 'Igual (corazones de varios tamaños con un halo suave, pétalos).'),
    ('Fila del horizonte', 'Corazones.', 'Igual.'),
    ('Colores / aurora', 'Rosa y rojo.', 'Rosa y rojo.')]))
T.append(tarjeta('bandera', 'Día de la Bandera', '24 de febrero', 'hoy-bandera.jpg', 'prop-bandera.jpg', [
    ('Cuelga', 'Papel picado tricolor.', 'Banderitas mexicanas en una cuerda, verde, blanco y rojo, lisas. Sin papel picado (eso es de Independencia).'),
    ('Flota', 'La bandera grande ondeando, banderitas y confeti.', 'La bandera grande ondeando y confeti tricolor.'),
    ('Fila del horizonte', 'Banderitas.', 'Banderitas.'),
    ('Colores / aurora', 'Verde, blanco y rojo.', 'Verde, blanco y rojo.')]))
T.append(tarjeta('mujer', 'Día de la Mujer', '8 de marzo', 'hoy-mujer.jpg', 'prop-mujer.jpg', [
    ('Cuelga', 'Papel picado morado con calado de flor.', 'Guirnalda de flores moradas y lilas con hojitas. Sin papel picado.'),
    ('Flota', 'Flores moradas y pétalos que caen.', 'Igual.'),
    ('Fila del horizonte', 'Flores moradas con tallo.', 'Igual.'),
    ('Colores / aurora', 'Morado y lila.', 'Morado y lila.')]))
T.append(tarjeta('nino', 'Día del Niño', '30 de abril', 'hoy-nino.jpg', 'prop-nino.jpg', [
    ('Cuelga', 'Papel picado de colores.', 'Banderines lisos de feria en triángulo, con globos colgando. Sin papel picado.'),
    ('Flota', 'Globos, confeti y serpentinas.', 'Igual.'),
    ('Fila del horizonte', 'Globitos amarrados.', 'Igual.'),
    ('Colores / aurora', 'Rosa, amarillo, celeste y verde.', 'Igual.')]))
T.append(tarjeta('madres', 'Día de las Madres', '10 de mayo', 'hoy-madres.jpg', 'prop-madres.jpg', [
    ('Cuelga', 'Papel picado rosa y blanco con calado de flor.', 'Guirnalda de rosas con hojas. Sin papel picado.'),
    ('Flota', 'Pétalos de rosa cayendo.', 'Igual, con unas pocas rosas.'),
    ('Fila del horizonte', 'Rosas con hojas.', 'Igual.'),
    ('Colores / aurora', 'Rosa y blanco.', 'Rosa y blanco.')]))
T.append(tarjeta('padre', 'Día del Padre', 'Tercer domingo de junio', 'hoy-padre.jpg', 'prop-padre.jpg', [
    ('Cuelga', 'Papel picado azul y oro.', 'Banderines en triángulo azul y oro, con globos colgando. Sin papel picado.'),
    ('Flota', 'Globos azules y oro, confeti y chispas.', 'Igual.'),
    ('Fila del horizonte', 'Estrellas que titilan.', 'Estrellas azules y doradas.'),
    ('Colores / aurora', 'Azul y oro.', 'Azul y oro.')]))
T.append(tarjeta('independencia', 'Independencia', '15 y 16 de septiembre (los fuegos del Grito, a las 23:00 del 15, no cambian)', 'hoy-independencia.jpg', None, [
    ('Cuelga', 'Papel picado tricolor y banderitas.', 'Se queda: es la fiesta del papel picado.'),
    ('Fila del horizonte', 'Cadena de foquitos tricolor.', 'Se queda.')], se_queda=True))
T.append(tarjeta('muertos', 'Día de Muertos', '1 y 2 de noviembre (hoy empieza el 31 de octubre; el 31 pasaría a ser de Halloween)', 'hoy-muertos.jpg', None, [
    ('Cuelga', 'Papel picado naranja y morado con calaveras.', 'Se queda: papel picado, cempasuchil, veladoras y calaveritas.'),
    ('Cambio de fechas', 'Del 31 de octubre al 2 de noviembre.', 'Solo el 1 y el 2 de noviembre.')], se_queda=True))
T.append(tarjeta('revolucion', 'Revolución', '20 de noviembre', 'hoy-revolucion.jpg', None, [
    ('Cuelga', 'Papel picado tricolor.', 'Se queda: es fiesta patria, como la Independencia.'),
    ('Fila del horizonte', 'Cadena de foquitos tricolor.', 'Se queda.')], se_queda=True))
T.append(tarjeta('santa_cecilia', 'Santa Cecilia (día del músico)', '22 de noviembre', 'hoy-santa_cecilia.jpg', 'prop-santa_cecilia.jpg', [
    ('Cuelga', 'Papel picado oro y rojo.', 'Notas musicales doradas y rojas colgando de la cuerda. Sin papel picado.'),
    ('Flota', 'Notas y chispas que suben.', 'Igual, notas de varios tamaños con halo.'),
    ('Fila del horizonte', 'Notas que suben.', 'Igual.'),
    ('Colores / aurora', 'Oro y rojo.', 'Oro y rojo.')]))
T.append(tarjeta('guadalupana', 'Guadalupana', 'Solo el 12 de diciembre', 'hoy-guadalupana.jpg', 'prop-guadalupana.jpg', [
    ('Cuelga', 'Papel picado azul y rosa con calado de flor.', 'Guirnalda de rosas rosas y blancas con hojas y estrellitas doradas. Sin papel picado.'),
    ('Flota', 'Rosas y pétalos azul, rosa y blanco; estrellitas doradas.', 'Igual.'),
    ('Fila del horizonte', 'Rosas con hojas.', 'Igual.'),
    ('Colores / aurora', 'Azul y rosa.', 'Azul, rosa y blanco (el manto).')]))
T.append(tarjeta('posadas', 'Posadas', 'Del 16 al 23 de diciembre', 'hoy-posadas.jpg', None, [
    ('Cuelga', 'Papel picado naranja y oro con piñatas y farolitos.', 'Se queda: son las nueve noches de las Posadas y el papel picado es suyo.'),
    ('Fila del horizonte', 'Farolitos y velas.', 'Se queda.')], se_queda=True, nota='El 24 de diciembre ya es Navidad (con la nueva decoración de pino): las Posadas no alternan con ella.'))
H.extend(T)

# ============================================================ NUEVAS
H.append('<h2 id="nuevas">Fiestas nuevas</h2>')
H.append(tarjeta('halloween', 'Halloween (seguro)', '31 de octubre', 'hoy-halloween.jpg', 'prop-halloween.jpg', [
    ('Hoy', 'El 31 de octubre ya cuelga el papel picado de Muertos.', 'El 31 es de Halloween y Muertos empieza el 1 de noviembre, así no se mezclan.'),
    ('Cuelga', '—', 'Banderines en triángulo naranja, morado y verde ácido; telarañas en las dos esquinas; de la cuerda cuelgan murciélagos y arañitas. Sin papel picado.'),
    ('Flota', '—', 'Murciélagos, fantasmitas y chispas verdes.'),
    ('Fila del horizonte', '—', 'Calabazas con luz adentro y lápidas.'),
    ('Colores / aurora', '—', 'Naranja, morado y verde ácido.')],
    nota='Opción: en lugar de solo el 31, del 28 al 31 de octubre (la semana de Halloween). Recomiendo solo el 31.', rec=True))
H.append('<h3 style="margin-top:1.5em">Candidatas (elige cuáles)</h3><p class="mut">La imagen de la izquierda es el cielo sin decoración de fiesta (hoy no hay nada en esas fechas).</p>')
C = []
def cand(id_, nombre, cuando, rec, filas, nota=''):
    C.append(tarjeta(id_, nombre, cuando, 'hoy-sin.jpg', f'prop-{id_}.jpg', filas, nota, rec))
cand('maestro', 'Día del Maestro', '15 de mayo', True, [('Cuelga', '', 'Banderines amarillos, azules, rojos y verdes, con lápices y libros colgando.'), ('Flota', '', 'Lápices, manzanas y chispas.'), ('Fila del horizonte', '', 'Lápices y libros.'), ('Colores / aurora', '', 'Azul y amarillo.')], 'Es fiesta de verdad en México (los maestros no dan clase).')
cand('cinco_mayo', '5 de mayo', '5 de mayo', 'a', [('Cuelga', '', 'Banderitas tricolor y azulejos de talavera azul y blanco.'), ('Flota', '', 'Azulejos y confeti tricolor.'), ('Fila del horizonte', '', 'Azulejos y banderitas.'), ('Colores / aurora', '', 'Verde, blanco y rojo.')], 'Se parece mucho a la Bandera; en México no es feriado nacional (sí en Puebla).')
cand('santa_cruz', 'Día de la Santa Cruz (de los albañiles)', '3 de mayo', True, [('Cuelga', '', 'Banderines de colores y cruces adornadas con flores.'), ('Flota', '', 'Cohetes, flores y confeti.'), ('Fila del horizonte', '', 'Cruces con flores y flores sueltas.'), ('Colores / aurora', '', 'Rosa, amarillo, celeste y blanco.')], 'Muy celebrada en barrios y obras: tu clientela de billar seguramente la conoce.')
cand('estudiante', 'Día del Estudiante', '23 de mayo', False, [('Cuelga', '', 'Banderines azules y amarillos con birretes y libros.'), ('Flota', '', 'Birretes, lápices y chispas.'), ('Fila del horizonte', '', 'Birretes y libros.'), ('Colores / aurora', '', 'Azul y amarillo.')], 'Casi nadie lo festeja en un bar y se parece al del Maestro.')
cand('semana_santa', 'Semana Santa', 'Del Domingo de Ramos al Domingo de Resurrección (cambia cada año)', False, [('Cuelga', '', 'Nada: sobria.'), ('Flota', '', 'Palmas y unos pocos pétalos.'), ('Fila del horizonte', '', 'Velas y cruces moradas.'), ('Colores / aurora', '', 'Morado y blanco, muy suaves.')], 'Es una semana de respeto y casi no se festeja en un billar: mejor sin decoración.')
cand('carnaval', 'Carnaval', 'De sábado a martes antes del Miércoles de Ceniza (cambia cada año)', True, [('Cuelga', '', 'Banderines de colores con antifaces colgando.'), ('Flota', '', 'Plumas, antifaces, confeti y serpentinas.'), ('Fila del horizonte', '', 'Plumas de colores.'), ('Colores / aurora', '', 'Rosa fuerte, verde, dorado y azul.')], 'Se celebra en Veracruz, Mazatlán y muchas ciudades; es alegre y no choca con nada.')
C.append(tarjeta('inocentes', 'Día de los Inocentes', '28 de diciembre', 'hoy-navidad-escaparate.jpg', None, [('Hoy', '', 'Ya es Navidad, con la decoración de pino.'), ('Propuesta', '', 'Seguir con la Navidad: es una fecha de bromas, no de decoración, y quitar la Navidad el 28 sería raro.')], rec=False, se_queda=True))
cand('primavera', 'Primavera', '21 de marzo', True, [('Cuelga', '', 'Guirnalda de flores y ramitas de jacaranda.'), ('Flota', '', 'Mariposas monarca y pétalos de jacaranda.'), ('Fila del horizonte', '', 'Flores con tallo.'), ('Colores / aurora', '', 'Verde, rosa, amarillo y lila.')], 'Es la época de las jacarandas; un solo día, sin chocar con nada.')
cand('san_judas', 'San Judas Tadeo', '28 de octubre', 'a', [('Cuelga', '', 'Banderines verdes y blancos con florecitas.'), ('Flota', '', 'Pétalos blancos y chispas de vela.'), ('Fila del horizonte', '', 'Veladoras blancas.'), ('Colores / aurora', '', 'Verde y blanco.')], 'Muy popular en barrios de varias ciudades; es la víspera de Halloween.')
H.extend(C)

# ============================================================ TUS FECHAS
H.append('<h2 id="tus">Tus fechas</h2><p class="mut">Las que tú pones en la lista de fechas. Se quedan como están (no cambian con esta revisión).</p>')
H.append(tarjeta('cumple', 'Cumpleaños y aniversarios', 'El día que pongas', 'hoy-cumple.jpg', None, [('Cuelga / flota', 'Globos, confeti y serpentinas de feria, y «¡Feliz cumpleaños, NOMBRE!» en el escaparate.', 'Se queda.')], se_queda=True))
H.append('<section class="tarjeta"><h3>Luna de sangre</h3><p class="cuando">La noche que elijas, de 19:00 a 6:00</p><p>La luna se pone roja y tiñe un poco el cielo. No tiene decoración propia ni cambia con esta revisión.</p></section>')

# ============================================================ DECISIONES
H.append('''<h2 id="decisiones">Lo que necesito que decidas</h2><p class="mut">Contesta con los números (por ejemplo: «1 sí, 2 A, 3 arbolitos…»).</p><ol class="dec">
<li><b>La Navidad</b> con pino, esferas, moños, foquitos, estrellas y copos en rojo, verde, dorado y blanco, y sin papel picado ni nochebuenas: ¿así, o qué le cambias?</li>
<li><b>Los foquitos de la guirnalda:</b> A medios (recomendada), B pocos o C muchos.</li>
<li><b>La fila del horizonte de Navidad:</b> arbolitos con regalos (recomendada) o la cadena de foquitos de hoy.</li>
<li><b>Quitar el papel picado</b> de Año Nuevo, Reyes, Candelaria, Amor, Bandera, Mujer, Niño, Madres, Padre, Santa Cecilia y Guadalupana y poner lo propio de cada una: ¿todas, o cuáles no?</li>
<li><b>Independencia, Revolución, Muertos y Posadas</b> se quedan con su papel picado: ¿bien?</li>
<li><b>Halloween:</b> solo el 31 de octubre (recomendado) o del 28 al 31. Y Día de Muertos queda solo el 1 y 2 de noviembre: ¿bien?</li>
<li><b>Fiestas candidatas</b> (di las letras que quieras): a) Maestro 15-5 (recomendada), b) 5 de mayo, c) Santa Cruz 3-5 (recomendada), d) Estudiante 23-5, e) Semana Santa, f) Carnaval (recomendada), g) Inocentes 28-12, h) Primavera 21-3 (recomendada), i) San Judas 28-10.</li>
<li><b>Las Posadas</b> del 16 al 23 como hoy, o más cortas (por ejemplo del 16 al 22)?</li>
<li><b>¿Quieres otra fiesta</b> que se celebre en tu zona y no esté aquí, o quitar alguna de las de hoy?</li></ol>
</main></body></html>''')

# las tarjetas de las 16 fechas van en el orden en que se armaron arriba; no hace falta mas
open(f'{DEST}/index.html', 'w', encoding='utf-8').write('\n'.join(H))
print('index.html', sum(len(x) for x in H))
