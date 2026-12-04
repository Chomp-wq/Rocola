# Arma la pagina (index.html) y copia las imagenes a la carpeta de entrega
import os, shutil, sys, html
from PIL import Image
import fiestas, arma
from arma import guarda, OUT, CAP

DEST = sys.argv[1]
os.makedirs(DEST, exist_ok=True)

def hoy(nombre, origen):
    im = Image.open(f'{CAP}/{origen}.png').convert('RGB'); im.save(f'{DEST}/hoy-{nombre}.jpg', quality=85)
def prop(nombre, im): im.save(f'{DEST}/prop-{nombre}.jpg', quality=85)

# ---- imagenes de Navidad
for v in ('escaparate', 'reposo', 'pared'):
    hoy(f'navidad-{v}', f'{v}-navidad')
    prop(f'navidad-{v}', arma.navidad(v, 'A'))
prop('navidad-B', arma.navidad('escaparate', 'B')); prop('navidad-C', arma.navidad('escaparate', 'C'))

# ---- las demas (hoy = captura real; propuesta = dibujada)
mapa_hoy = {'anio_nuevo': 'anio_nuevo', 'reyes': 'reyes', 'candelaria': 'candelaria', 'amor': 'amor', 'bandera': 'bandera', 'mujer': 'mujer', 'nino': 'nino',
            'madres': 'madres', 'padre': 'padre', 'independencia': 'independencia', 'muertos': 'muertos', 'revolucion': 'revolucion', 'santa_cecilia': 'santa_cecilia',
            'guadalupana': 'guadalupana', 'posadas': 'posadas', 'halloween': 'halloween', 'cumple': 'cumple', 'sin': 'sinfiesta'}
for n, o in mapa_hoy.items():
    if os.path.exists(f'{CAP}/escaparate-{o}.png'): hoy(n, f'escaparate-{o}')
nuevas = ['anio_nuevo', 'reyes', 'candelaria', 'amor', 'bandera', 'mujer', 'nino', 'madres', 'padre', 'santa_cecilia', 'guadalupana', 'halloween',
          'maestro', 'cinco_mayo', 'santa_cruz', 'estudiante', 'semana_santa', 'carnaval', 'primavera', 'san_judas']
for n in nuevas: prop(n, getattr(fiestas, n)('escaparate'))
print('imagenes listas')
