#!/usr/bin/env python3
"""Genera el logotipo e íconos de Cromacorre (PIL).
Salidas en Assets/Cromacorre/Arte/:
  icono.png          1024x1024, fondo completo (ícono clásico)
  logo.png           1024x1024, esquinas redondeadas con transparencia (portada)
  icono_fondo.png    1024x1024, capa de fondo del ícono adaptativo de Android
  icono_frente.png   1024x1024, capa frontal (dentro de la zona segura del 66 %)
"""
import math, os
from PIL import Image, ImageDraw, ImageFilter

S = 2048  # se dibuja al doble y se reduce para suavizar bordes
OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'Cromacorre', 'Arte')

ROJO = (227, 56, 64)
AMARILLO = (255, 212, 51)
AZUL = (41, 92, 219)
NARANJA = (255, 140, 41)


def oscurecer(c, k):
    return tuple(int(v * k) for v in c[:3])


def fondo(size):
    img = Image.new('RGBA', (size, size))
    px = img.load()
    a, b = (22, 26, 52), (70, 38, 110)
    for y in range(size):
        for x in range(size):
            t = (x * 0.35 + y * 0.65) / size
            # resplandor central
            dx, dy = x / size - 0.5, y / size - 0.42
            g = max(0.0, 1 - math.hypot(dx, dy) * 2.1) ** 2 * 0.35
            px[x, y] = tuple(int(a[i] * (1 - t) + b[i] * t + 255 * g * (0.55, 0.6, 1.0)[i]) for i in range(3)) + (255,)
    return img


def figura(size, escala=1.0):
    """Cubo isométrico + corredor de cristal, sobre transparente."""
    img = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    u = size / 1024 * escala
    cx, cy = size / 2, size / 2 + 150 * u
    s = 250 * u
    c30, s30 = math.cos(math.radians(30)), 0.5

    top = [(cx, cy - s), (cx + s * c30, cy - s * s30), (cx, cy), (cx - s * c30, cy - s * s30)]
    izq = [(cx - s * c30, cy - s * s30), (cx, cy), (cx, cy + s), (cx - s * c30, cy + s * s30)]
    der = [(cx, cy), (cx + s * c30, cy - s * s30), (cx + s * c30, cy + s * s30), (cx, cy + s)]

    # sombra suave
    sombra = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    ds = ImageDraw.Draw(sombra)
    ds.ellipse([cx - s * 1.15, cy + s * 0.75, cx + s * 1.15, cy + s * 1.25], fill=(0, 0, 0, 110))
    sombra = sombra.filter(ImageFilter.GaussianBlur(30 * u))
    img.alpha_composite(sombra)

    for cara, col in ((izq, ROJO), (der, AZUL), (top, AMARILLO)):
        d.polygon(cara, fill=col + (255,))
    def linea(p, q, col, w):
        d.line([p, q], fill=col, width=int(w))
    # brillo suave en la cara superior
    luz = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    ImageDraw.Draw(luz).polygon([top[0], (cx + s * c30 * 0.5, cy - s * 0.75), (cx, cy - s * 0.5), (cx - s * c30 * 0.5, cy - s * 0.75)], fill=(255, 245, 190, 70))
    img.alpha_composite(luz)
    # aristas claras
    for p, q in ((top[0], top[1]), (top[1], top[2]), (top[2], top[3]), (top[3], top[0]), (izq[1], izq[2]), (izq[0], izq[3]), (izq[3], izq[2]), (der[1], der[2]), (der[2], der[3])):
        linea(p, q, (255, 255, 255, 150), 6 * u)

    # Estelas de velocidad (detrás, a la izquierda)
    for i, (col, dy) in enumerate(((ROJO, -40), (AMARILLO, 0), (AZUL, 40))):
        y = cy - s * 0.95 + dy * u
        x0, x1 = cx - 330 * u, cx - 120 * u
        d.rounded_rectangle([x0 + i * 30 * u, y - 9 * u, x1, y + 9 * u], radius=9 * u, fill=col + (220,))

    # Corredor: cuerpo de cristal con el líquido naranja (rojo + amarillo) dentro, con ojos
    bx, by = cx, cy - s * 0.5 - 190 * u
    w, h = 160 * u, 185 * u
    liq = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    dl = ImageDraw.Draw(liq)
    lw, lh = w * 0.74, h * 0.7
    ly = by + h * 0.14
    dl.ellipse([bx - lw, ly - lh, bx + lw, ly + lh], fill=NARANJA + (255,))
    dl.ellipse([bx - lw * 0.55, ly - lh * 0.85, bx - lw * 0.05, ly - lh * 0.45], fill=(255, 190, 120, 255))
    img.alpha_composite(liq)
    # ojos sobre el líquido
    for ex in (-48, 48):
        d.ellipse([bx + ex * u - 22 * u, ly - 62 * u, bx + ex * u + 22 * u, ly - 2 * u], fill=(255, 255, 255, 255))
        d.ellipse([bx + ex * u - 12 * u, ly - 46 * u, bx + ex * u + 12 * u, ly - 10 * u], fill=(20, 22, 40, 255))
    # vidrio por encima
    vidrio = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    dv = ImageDraw.Draw(vidrio)
    dv.ellipse([bx - w, by - h, bx + w, by + h], fill=(210, 240, 255, 60), outline=(255, 255, 255, 235), width=int(12 * u))
    dv.ellipse([bx - w * 0.66, by - h * 0.8, bx - w * 0.22, by - h * 0.42], fill=(255, 255, 255, 140))
    img.alpha_composite(vidrio)
    return img


def redondear(img, radio):
    m = Image.new('L', img.size, 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, img.size[0] - 1, img.size[1] - 1], radius=radio, fill=255)
    img.putalpha(Image.composite(img.getchannel('A'), Image.new('L', img.size, 0), m))
    return img


def main():
    os.makedirs(OUT, exist_ok=True)
    print('fondo…')
    fondo_g = fondo(S // 4).resize((S, S), Image.BICUBIC)
    fig = figura(S)
    icono = fondo_g.copy()
    icono.alpha_composite(fig)
    icono.resize((1024, 1024), Image.LANCZOS).convert('RGB').save(os.path.join(OUT, 'icono.png'))
    logo = redondear(icono.copy(), int(S * 0.2))
    logo.resize((1024, 1024), Image.LANCZOS).save(os.path.join(OUT, 'logo.png'))
    fondo_g.resize((1024, 1024), Image.LANCZOS).convert('RGB').save(os.path.join(OUT, 'icono_fondo.png'))
    figura(S, escala=0.72).resize((1024, 1024), Image.LANCZOS).save(os.path.join(OUT, 'icono_frente.png'))
    print('listo')


if __name__ == '__main__':
    main()
