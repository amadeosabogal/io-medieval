"""Reyes en grande para el menú. Uso: python3 art/reyes.py [carpeta_de_muestra] -> art/reyes.json {raza: dataURI}
Orco y elfo salen de la hoja de 12 personajes (figuras de ~200 px) ampliados; los otros cuatro, de su original de 1024."""
import base64, colorsys, glob, io, json, sys
from PIL import Image, ImageDraw, ImageFilter
from personajes import D, azul, celda
CAJA = (82, 50, 942, 860); F = .8   # recuadro común: pies en (512, 850)
def grande(n):
    im = Image.open(glob.glob(f'{D}/raw/razas_v3/{n}.*')[0]).convert('RGB'); w, h = im.size
    p = im.load(); m = Image.new('L', (w, h), 0); a = m.load()
    for y in range(h):
        for x in range(w):
            r, g, b = p[x, y]
            if min(r, g, b) > 140 and max(r, g, b) - min(r, g, b) < 18: a[x, y] = 128
    for s in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)):
        if a[s] == 128: ImageDraw.floodfill(m, s, 255)
    if n in ('rom_rey', 'ing_rey'):   # hueco entre el brazo y el escudo
        for y in list(range(478, 576, 6)) + list(range(630, 680, 3)):
            for x in range(632, 716, 3):
                if a[x, y] == 128 and min(p[x, y]) > 235: ImageDraw.floodfill(m, (x, y), 255)
    al = m.point(lambda v: 0 if v == 255 else 255).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(1))
    im = im.convert('RGBA'); im.putalpha(al); im = im.crop(CAJA); o = im.copy(); azul(im, n)
    if n == 'egi_rey':   # el tocado conserva sus franjas azules
        q, u = im.load(), o.load()
        for y in range(im.height):
            for x in range(im.width):
                r, g, b, _ = u[x, y]
                if b > r + 25 and b > 60: q[x, y] = u[x, y]
    return im.resize((round(im.width * F), round(im.height * F)), Image.LANCZOS)
def chico(n, hoja):
    im = azul(celda(hoja, n), n).convert('RGBa'); e = 1024 / 296
    im = im.resize((round(im.width * e), round(im.height * e)), Image.BICUBIC).convert('RGBA')
    q = im.load(); u = im.copy().load()   # restos rojos en el borde de la tela
    for y in range(int(im.height * .52), im.height):
        for x in range(im.width):
            r, g, b, a = q[x, y]
            if not a: continue
            H, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255); H *= 360
            if (H < 13 or H > 300) and s > .5 and r > 45 and sum(1 for dx, dy in ((9, 0), (-9, 0), (0, 9), (0, -9), (6, 6), (-6, 6), (6, -6), (-6, -6)) if 0 <= x + dx < im.width and 0 <= y + dy < im.height and u[x + dx, y + dy][3] and u[x + dx, y + dy][2] > u[x + dx, y + dy][0] + 50) > 1: r, g, b = colorsys.hsv_to_rgb(214 / 360, s * .8, v * .62); q[x, y] = (round(r * 255), round(g * 255), round(b * 255), a)
    al = im.getchannel('A').filter(ImageFilter.GaussianBlur(2.2)).point(lambda v: max(0, min(255, round((v - 96) * 3.2))))
    c = im.convert('RGB').filter(ImageFilter.MedianFilter(7)).filter(ImageFilter.GaussianBlur(1)).filter(ImageFilter.UnsharpMask(5, 170, 2)).convert('RGBA'); c.putalpha(al)
    o = Image.new('RGBA', (1024, 1024)); o.paste(c, (0, 0)); o = o.crop(CAJA); return o.resize((round(o.width * F), round(o.height * F)), Image.LANCZOS)
if __name__ == '__main__':
    hoja = Image.open(f'{D}/raw/personajes_v2.webp').convert('RGB'); L = [grande('rom_rey'), chico('elfo_rey', hoja), chico('ogro_rey', hoja), grande('egi_rey'), grande('bar_rey'), grande('ing_rey')]; R = []
    for im in L: b = io.BytesIO(); im.save(b, 'WEBP', quality=86, method=4); R.append('data:image/webp;base64,' + base64.b64encode(b.getvalue()).decode())
    json.dump(R, open(f'{D}/reyes.json', 'w')); print(sum(map(len, R)) // 1024, 'KB')
    if len(sys.argv) > 1:
        o = Image.new('RGB', (L[0].width * 3, L[0].height * 2), (150, 165, 185))
        for i, im in enumerate(L): o.paste(im, (i % 3 * im.width, i // 3 * im.height), im)
        o.save(sys.argv[1] + '/reyes.png')
