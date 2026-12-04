# ayudas de dibujo para la maqueta de Spotify (Pillow): todo se dibuja al doble y se reduce, encima de las capturas reales de la rocola
import math
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops

FN = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
FB = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
S = 2  # sobremuestreo


def font(px, bold=False):
    return ImageFont.truetype(FB if bold else FN, int(px * S))


class Lienzo:
    """una capa transparente al doble de tamano; al final se reduce y se pone encima de la captura"""
    def __init__(self, base):
        self.base = base.convert("RGB")
        self.w, self.h = self.base.size
        self.capa = Image.new("RGBA", (self.w * S, self.h * S), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.capa)

    def rect(self, x, y, w, h, fill=None, outline=None, r=0, ancho=1):
        self.d.rounded_rectangle([x * S, y * S, (x + w) * S - 1, (y + h) * S - 1], radius=r * S,
                                 fill=fill, outline=outline, width=int(ancho * S))

    def texto(self, x, y, t, px, col, bold=False, ancla="la", alfa=255):
        c = tuple(col[:3]) + (alfa,)
        self.d.text((x * S, y * S), t, font=font(px, bold), fill=c, anchor=ancla)

    def ancho(self, t, px, bold=False):
        return font(px, bold).getlength(t) / S

    def circulo(self, cx, cy, r, fill=None, outline=None, ancho=1):
        self.d.ellipse([(cx - r) * S, (cy - r) * S, (cx + r) * S, (cy + r) * S], fill=fill, outline=outline, width=int(ancho * S))

    def arco(self, cx, cy, r, a0, a1, col, ancho=2):
        self.d.arc([(cx - r) * S, (cy - r) * S, (cx + r) * S, (cy + r) * S], a0, a1, fill=col, width=int(ancho * S))

    def linea(self, p, col, ancho=1):
        self.d.line([(x * S, y * S) for x, y in p], fill=col, width=int(ancho * S))

    def spotify(self, cx, cy, r):
        """la marquita de Spotify de la rocola: circulo verde #1DB954 y tres ondas negras"""
        self.circulo(cx, cy, r, fill=(29, 185, 84, 255))
        for k, (dy, rr, a) in enumerate(((-0.34, 0.62, 25), (0.0, 0.52, 25), (0.30, 0.40, 25))):
            ancho = max(1.3, r * 0.17)
            ycen = cy + r * dy + rr * r * 0.9
            self.arco(cx, ycen, rr * r * 1.15, 232, 308, (10, 20, 12, 255), ancho)

    def anillo(self, cx, cy, r, col, ancho=2, ang=40):
        self.arco(cx, cy, r, 0, 360, tuple(col[:3]) + (60,), ancho)
        self.arco(cx, cy, r, ang, ang + 250, tuple(col[:3]) + (255,), ancho)

    def listo(self):
        capa = self.capa.resize((self.w, self.h), Image.LANCZOS)
        return Image.alpha_composite(self.base.convert("RGBA"), capa).convert("RGB")


def apaga(img, caja, k=0.45, gris=0.55):
    """atenua una caja de la captura: menos color y menos luz (las tarjetas que no se pueden pedir)"""
    x, y, w, h = caja
    t = img.crop((x, y, x + w, y + h)).convert("RGB")
    g = t.convert("L").convert("RGB")
    t = Image.blend(t, g, gris)
    fondo = Image.new("RGB", t.size, (14, 20, 42))
    t = Image.blend(fondo, t, k)
    img.paste(t, (x, y))
    return img


def guarda(img, ruta):
    img.save(ruta, "JPEG", quality=85, optimize=True)
