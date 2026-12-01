# Prepara, con las imagenes de la NASA (dominio publico), lo que usa la maqueta: el disco de la luna (color y relieve) y la franja de la via lactea
# ya puesta sobre la pantalla. Tambien deja unas vistas para revisar.
import numpy as np, sys
from PIL import Image, ImageFilter
Image.MAX_IMAGE_PIXELS = None
S = '/tmp/claude-0/-home-user-Rocola/54b547fd-6d78-576e-968e-494088649124/scratchpad/'
N, A, O = S + 'nasa/', S + 'neb/', S + 'neb/act/'

def bil(img, x, y):   # muestreo bilineal; x da la vuelta (longitud), y se acota
    h, w = img.shape[:2]
    x = np.mod(x, w); y = np.clip(y, 0, h - 1.001)
    x0 = np.floor(x).astype(int); y0 = np.floor(y).astype(int); x1 = (x0 + 1) % w; y1 = np.minimum(y0 + 1, h - 1)
    fx = (x - x0)[..., None] if img.ndim == 3 else (x - x0); fy = (y - y0)[..., None] if img.ndim == 3 else (y - y0)
    return (img[y0, x0] * (1 - fx) + img[y0, x1] * fx) * (1 - fy) + (img[y1, x0] * (1 - fx) + img[y1, x1] * fx) * fy

# ---------------- LA LUNA ----------------
col = np.asarray(Image.open(N + 'lroc_color_poles_2k.tif').convert('RGB')).astype(np.float32) / 255
alt = np.asarray(Image.open(N + 'ldem_3_8bit.jpg').convert('L')).astype(np.float32) / 255
alt = np.asarray(Image.fromarray((alt * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.1))).astype(np.float32) / 255
D = 1536; R = D / 2                                      # se arma al triple y se reduce: el borde, sin dientes
jj, ii = np.mgrid[0:D, 0:D]
x = (ii + .5 - R) / R; y = (R - (jj + .5)) / R
ang = np.radians(-14)                                   # un poco ladeada, como se ve casi siempre
xr = x * np.cos(ang) - y * np.sin(ang); yr = x * np.sin(ang) + y * np.cos(ang)
rr = xr * xr + yr * yr; dentro = rr < 1
z = np.sqrt(np.clip(1 - rr, 0, 1))
lat = np.arcsin(np.clip(yr, -1, 1)); lon = np.arctan2(xr, np.maximum(z, 1e-6))
H, Wm = col.shape[:2]
alb = bil(col, (lon / (2 * np.pi) + .5) * Wm, (.5 - lat / np.pi) * H)
g = alb.mean(axis=2); lo, hi = np.percentile(g[dentro], 1.5), np.percentile(g[dentro], 99.5)
alb = np.clip((alb - lo) / (hi - lo), 0, 1)
alb = .30 + .70 * alb ** 1.15                           # los mares, oscuros pero no negros
# junto al borde el mapa se aprieta mucho: ahi se toma mas suave
sua = np.asarray(Image.fromarray((np.clip(alb, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(9))).astype(np.float32) / 255
qb = np.clip((z - .08) / .30, 0, 1)[..., None]; alb = sua * (1 - qb) + alb * qb
alb[~dentro] = alb[dentro].mean()
def chico(a, modo='RGB'): return np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).round().astype(np.uint8), modo).resize((512, 512), Image.LANCZOS)).astype(np.float32) / 255
albG = alb; alb = chico(alb)
Image.fromarray((alb * 255).astype(np.uint8)).save(O + 'luna-color.jpg', quality=92)
# el relieve: la normal de cada punto, torcida por la pendiente del terreno
Ha, Wa = alt.shape
def h_(lo_, la_): return bil(alt, (lo_ / (2 * np.pi) + .5) * Wa, (.5 - la_ / np.pi) * Ha)
dl = np.radians(.45)
hx = (h_(lon + dl, lat) - h_(lon - dl, lat)) / (2 * dl) / np.maximum(np.cos(lat), .15)
hy = (h_(lon, lat + dl) - h_(lon, lat - dl)) / (2 * dl)
K = 0.42                                                  # relieve exagerado: de verdad casi no se ve
p = np.dstack([np.cos(lat) * np.sin(lon), np.sin(lat), np.cos(lat) * np.cos(lon)])
el = np.dstack([np.cos(lon), np.zeros_like(lon), -np.sin(lon)])
ea = np.dstack([-np.sin(lat) * np.sin(lon), np.cos(lat), -np.sin(lat) * np.cos(lon)])
n = p - K * (hx[..., None] * el + hy[..., None] * ea); n /= np.linalg.norm(n, axis=2, keepdims=True)
# de vuelta a la pantalla (se deshace el ladeo)
nx = n[..., 0] * np.cos(-ang) - n[..., 1] * np.sin(-ang); ny = n[..., 0] * np.sin(-ang) + n[..., 1] * np.cos(-ang)
nor = np.dstack([nx, ny, n[..., 2]]); nor[~dentro] = (0, 0, 1)
nor = chico(nor * .5 + .5) * 2 - 1
Image.fromarray(((nor * .5 + .5) * 255).round().astype(np.uint8)).save(O + 'luna-relieve.png')
# la pintada: los mismos mares con trazo suave y pocos tonos
pg = Image.fromarray((np.clip(alb.mean(axis=2), 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(7))
D = 512; R = D / 2; jj, ii = np.mgrid[0:D, 0:D]; x = (ii + .5 - R) / R; y = (R - (jj + .5)) / R; dentro = x * x + y * y < 1
pa = np.asarray(pg).astype(np.float32) / 255
pa = np.clip((pa - .5) * 2.2 + .56, 0, 1); pa = .62 + .36 * (1 / (1 + np.exp(-(pa - .5) * 9)))
pa = np.asarray(Image.fromarray((pa * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.2))).astype(np.float32) / 255
pint = np.dstack([pa * 1.0, pa * .975, pa * .93]); pint[~dentro] = pint[dentro].mean()
Image.fromarray((np.clip(pint, 0, 1) * 255).astype(np.uint8)).save(O + 'luna-pintada.jpg', quality=92)

def luna(tipo, fase, tam=256):                           # la misma cuenta que hara la pagina, para revisar
    e = 2 * np.pi * fase; s = np.array([np.sin(e), 0, -np.cos(e)], np.float32)
    x0 = x; y0 = y; z0 = np.sqrt(np.clip(1 - x0 * x0 - y0 * y0, 0, 1))
    if tipo == 3:
        L = x0 * s[0] + z0 * s[2]; t = np.clip((L + .10) / .34, 0, 1); I = t * t * (3 - 2 * t) * (.82 + .18 * np.clip(L, 0, 1)); c = pint * (.5 + .5 * I)[..., None]
        a = np.clip(I / .5, 0, 1); a = a * a * (3 - 2 * a)
    else:
        mu0 = nor[..., 0] * s[0] + nor[..., 2] * s[2]; base = x0 * s[0] + z0 * s[2]
        t = np.clip((mu0 + .02) / .12, 0, 1); luz = t * t * (3 - 2 * t)
        ls = 2 * np.clip(mu0, 0, 1) / (np.clip(mu0, 0, 1) + z0 + 1e-3)
        I = luz * np.clip(.55 * ls + .45 * np.clip(mu0, 0, 1) ** .7, 0, 1.15)
        tb = np.clip((base + .03) / .16, 0, 1); a = tb * tb * (3 - 2 * tb)
        tin = np.array([1.0, .995, .975] if tipo == 1 else [1.0, .965, .90], np.float32)
        c = alb * tin * np.maximum(I, .0)[..., None] * 1.06
    a = a * (np.sqrt(x0 * x0 + y0 * y0) < 1)
    return np.clip(c, 0, 1), a

if 'luna' in sys.argv or len(sys.argv) == 1:
    fila = []
    for tipo in (1, 3):
        for f in (.12, .28, .40, .5, .72):
            c, a = luna(tipo, f); fondo = np.array([.10, .13, .30], np.float32)
            im = c * a[..., None] + fondo * (1 - a[..., None]); fila.append((np.clip(im, 0, 1) * 255).astype(np.uint8))
    arr = np.vstack([np.hstack(fila[:5]), np.hstack(fila[5:])])
    Image.fromarray(arr).resize((1280, 512), Image.LANCZOS).save(A + '_lunas.png')

# ---------------- LA VIA LACTEA ----------------
vl = np.load(N + 'vl4k.npy').astype(np.float32)          # 4096 x 2048, coordenadas de la galaxia, lineal de 0 a 1
from scipy.ndimage import gaussian_filter
vl = gaussian_filter(vl, sigma=(1.1, 1.1, 0))            # sin el grano de las estrellas sueltas (la rocola ya tiene las suyas)
W, HS = 1024, 470
Y, X = np.mgrid[0:HS, 0:W].astype(np.float32)
X0, Y0, X1, Y1 = -82, 660, 1106, 46; DX, DY = X1 - X0, Y1 - Y0; LL = np.hypot(DX, DY)
t = ((X - X0) * DX + (Y - Y0) * DY) / (LL * LL); d = ((X - X0) * (-DY) + (Y - Y0) * DX) / LL
GPP = 0.125                                               # grados del cielo por pixel de pantalla
l = (t - .36) * LL * GPP; b = d * GPP                     # el centro de la galaxia, abajo a la izquierda (se pierde en el horizonte)
ppd = 4096 / 360.0
m = bil(vl, 2048 - l * ppd, 1024 - b * ppd)
ton = (1 - np.exp(-m * 6.5)) ** (1 / 2.2)
lum = ton.mean(axis=2)
piso = .30 + .05 * np.exp(-(b / 14) ** 2)                 # el velo gris de fondo no se suma: solo lo que sobresale
luz = np.clip((ton - piso[..., None]) / (1 - .30), 0, 1)
gris = luz.mean(axis=2, keepdims=True)
frio = gris * np.array([.78, .90, 1.22], np.float32)      # hacia el azul plata del cielo de la rocola
luz = frio * .55 + luz * np.array([1.05, .98, .92], np.float32) * .45
env = np.exp(-(d / 150.0) ** 2)
capa = np.clip((luz ** .85) * env[..., None] * 1.7, 0, 1)
Image.fromarray((capa * 255).astype(np.uint8)).save(O + 'via-lactea.jpg', quality=90)

if 'cielo' in sys.argv or len(sys.argv) == 1:             # una vista sobre la captura, para revisar
    base = np.asarray(Image.open(A + 'sin.png').convert('RGB')).astype(np.float32)
    bs = base[:HS]; lumb = (.2126 * bs[..., 0] + .7152 * bs[..., 1] + .0722 * bs[..., 2]) / 255
    def sm(a_, b_, v): q = np.clip((v - a_) / (b_ - a_), 0, 1); return q * q * (3 - 2 * q)
    nub = sm(52, 34, bs[..., 2] - bs[..., 0]) * sm(.17, .22, lumb)
    mas = (1 - sm(.33, .6, lumb)) * (1 - .72 * nub) * (1 - sm(352, HS - 4, Y))
    for f in (1.0,):
        out = base.copy(); out[:HS] = np.clip(bs + capa * 255 * .30 * f * mas[..., None], 0, 255)
        Image.fromarray(out.astype(np.uint8)).save(A + '_via-%d.png' % int(f * 100))
print('hecho')
