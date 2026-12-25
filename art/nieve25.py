"""Corta el arte de raw/nieve25 (mapa nevado, estructuras y pantallas del menú). Solo necesita Pillow.
Uso: python3 art/nieve25.py [carpeta_de_muestra]  ->  art/nieve25.json {nombre: dataURI}"""
import base64, io, json, os, sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter
D = os.path.dirname(os.path.abspath(__file__)); R = D + '/raw/nieve25/'
OUT = {}; MU = {}
def abre(n): return Image.open(R + n).convert('RGB')
def uri(im, fmt, q):
    b = io.BytesIO(); im.save(b, fmt, quality=q, **({'method': 4} if fmt == 'WEBP' else {'optimize': True} if fmt == 'JPEG' else {}))
    return 'data:image/%s;base64,%s' % (fmt.lower(), base64.b64encode(b.getvalue()).decode())
def pon(n, im, q=82, fmt='WEBP'): OUT[n] = uri(im, fmt, q); MU[n] = im
def recorta(im, caja, ancho=None, poli=None):
    """quita el fondo blanco que toca el borde y ajusta la caja"""
    c = im.crop(caja); w, h = c.size
    g = Image.new('RGB', (w + 2, h + 2), (255, 255, 255)); g.paste(c, (1, 1))
    m = g.convert('L').point(lambda v: 255 if v > 246 else 0)
    ImageDraw.floodfill(m, (0, 0), 128)
    a = m.point(lambda v: 0 if v == 128 else 255).crop((1, 1, w + 1, h + 1)).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.8))
    c = c.convert('RGBA')
    if poli:
        p = Image.new('L', (w, h), 0); d = ImageDraw.Draw(p)
        for q in poli: d.polygon([(x - caja[0], y - caja[1]) for x, y in q], fill=255)
        a = ImageChops.multiply(a, p)
    c.putalpha(a)
    if ancho: c = c.resize((ancho, round(h * ancho / w)), Image.LANCZOS)
    return c
def ajusta(im):
    b = im.getchannel('A').point(lambda v: 255 if v > 40 else 0).getbbox(); return im.crop(b)
# ---- árboles, rocas y objetos
A, B, E, O = abre('arboles_rocas.jpeg'), abre('edificios.jpeg'), abre('estructuras.webp'), abre('objetos.jpeg')
for n, c in {'pino0': (408, 68, 536, 272), 'pino1': (156, 98, 268, 270), 'pino2': (280, 46, 390, 270), 'seco0': (38, 312, 188, 502), 'seco1': (376, 316, 532, 502),
             'roca0': (46, 686, 200, 820), 'roca1': (362, 694, 516, 820), 'roca2': (680, 710, 826, 816), 'mata0': (165, 995, 296, 1100), 'mata1': (300, 990, 430, 1098), 'mata2': (584, 1000, 692, 1100), 'piedra': (144, 866, 250, 944), 'tocon': (690, 402, 818, 506)}.items(): pon(n, ajusta(recorta(A, c)))
for n, c in {'fuego': (54, 60, 170, 154), 'olla': (530, 36, 646, 156), 'carro0': (234, 164, 424, 312), 'carro1': (646, 180, 806, 300), 'barriles': (180, 326, 296, 428), 'cofre': (374, 440, 494, 556), 'estacas': (600, 756, 694, 852), 'estand': (60, 576, 138, 720), 'valla': (42, 742, 174, 856)}.items(): pon(n, ajusta(recorta(O, c)))
pon('casa0', ajusta(recorta(B, (24, 256, 304, 512))).resize((190, 172), Image.LANCZOS)); pon('casa1', ajusta(recorta(B, (560, 270, 836, 512))).resize((190, 167), Image.LANCZOS))
# ---- estructuras (la caja se conserva: el juego usa sus coordenadas)
pon('puerta', recorta(E, (436, 50, 856, 440))); pon('rota', recorta(E, (36, 390, 460, 780)))
pon('esquina', recorta(abre('murallas.webp'), (70, 392, 806, 752))); pon('torre', recorta(E, (466, 464, 826, 770)))
FF = [(60, 950), (80, 936), (100, 990), (130, 1000), (165, 1004), (215, 1008), (262, 998), (272, 955), (292, 950), (296, 1040), (300, 1100), (60, 1100)]   # empalizada de delante
F2 = [(330, 940), (352, 925), (372, 930), (392, 895), (440, 1000), (400, 1060), (345, 1030)]
HF = [(462, 960), (548, 975), (552, 1035), (520, 1030), (462, 1010)], [(570, 1000), (582, 1005), (640, 1040), (740, 990), (808, 950), (830, 955), (830, 1040), (740, 1060), (640, 1100), (572, 1060)]
c = (30, 810, 440, 1100); pon('fortin', recorta(E, c)); pon('fortinF', recorta(E, c, poli=[FF, F2]))
c = (440, 800, 850, 1100); pon('salud', recorta(E, c)); pon('saludF', recorta(E, c, poli=HF))
# ---- suelos
s = abre('suelos.jpeg'); W, H = s.size
def losa(cx, cy, w, h, sal):
    """losa que se repite sin espejo: se mezcla con ella misma corrida media losa, así los bordes coinciden"""
    t = s.crop((cx, cy, cx + w, cy + h)).resize((sal, sal), Image.LANCZOS); c = ImageChops.offset(t, sal // 2, sal // 2)
    m = Image.new('L', (sal, sal)); q = m.load()
    for y in range(sal):
        for x in range(sal):
            d = min(x, y, sal - 1 - x, sal - 1 - y) / (sal * 0.22); q[x, y] = round(255 * min(1, d) ** 1.5)
    return Image.composite(t, c, m)
pon('sNieve', losa(12, 12, 400, 360, 384), 72, 'JPEG'); pon('sTierra', losa(130, 395, 170, 170, 170), 78, 'JPEG'); pon('sHielo', losa(445, 395, 400, 360, 320), 76, 'JPEG'); pon('sPiedra', losa(12, 780, 400, 360, 288), 76, 'JPEG')
# ---- pantallas del menú
M, Z = abre('menu.webp'), abre('raza.webp')
def entre(im, x0, y0, x1, y1):
    """rellena un hueco de cielo mezclando sus dos lados, fila a fila"""
    px = im.load()
    for y in range(y0, y1):
        a = [sum(px[x0 - k, y][i] for k in range(1, 7)) / 6 for i in range(3)]; b = [sum(px[x1 + k, y][i] for k in range(0, 6)) / 6 for i in range(3)]
        for x in range(x0, x1):
            f = (x - x0) / (x1 - x0); px[x, y] = tuple(round(a[i] + (b[i] - a[i]) * f) for i in range(3))
fm = M.copy(); parche = Z.crop((0, 150, 204, 525)); mk = Image.new('L', parche.size, 255)
for x in range(150, 204): ImageDraw.Draw(mk).line((x, 0, x, 375), fill=round(255 * (203 - x) / 53))
fm.paste(parche, (0, 150), mk)
entre(fm, 644, 176, 738, 294)
orig = fm.copy(); px = fm.load()   # borra el botón JUGAR pintado: nieve de arriba abajo
for x in range(96, 662):
    a, b = [[sum(px[min(661, max(96, x + k)), y][i] for k in range(-14, 15, 4)) / 8 for i in range(3)] for y in (1006, 1160)]
    for y in range(1007, 1160):
        f = (y - 1006) / 154; px[x, y] = tuple(round(a[i] + (b[i] - a[i]) * f) for i in range(3))
mk = Image.new('L', fm.size, 0); ImageDraw.Draw(mk).rectangle((104, 1010, 654, 1152), fill=255); fm = Image.composite(fm, orig, mk.filter(ImageFilter.GaussianBlur(3)))
# el letrero CAMBIAR RAZA venía pintado: se borran las letras (el botón de verdad va encima)
px = fm.load()
for x in range(252, 504):
    a = [sum(px[x + d, 913 + e][i] for d in (-2, 0, 2) for e in (0, 1)) / 6 for i in range(3)]; b = [sum(px[x + d, 967 + e][i] for d in (-2, 0, 2) for e in (0, 1)) / 6 for i in range(3)]
    for y in range(915, 967): f = (y - 914) / 53; px[x, y] = tuple(round(a[i] + (b[i] - a[i]) * f) for i in range(3))
pon('mFondo', fm.crop((0, 162, 756, 1197)), 80, 'JPEG')
def pieza(im, caja, pol, q=86):
    c = im.crop(caja).convert('RGBA'); a = Image.new('L', (c.width * 3, c.height * 3), 0); d = ImageDraw.Draw(a)
    if pol == 'o': d.ellipse((3, 3, a.width - 4, a.height - 4), fill=255)
    else: d.polygon([((x - caja[0]) * 3, (y - caja[1]) * 3) for x, y in pol], fill=255)
    c.putalpha(a.resize(c.size, Image.LANCZOS)); return c
cab = Z.crop((0, 0, 756, 162)); t = M.crop((372, 0, 520, 112)); g = Image.new('RGB', (296, 112)); g.paste(t, (0, 0)); g.paste(t.transpose(Image.FLIP_LEFT_RIGHT), (148, 0))
for x in (0, 296, 592): cab.paste(g, (x, 0))
BOR = [(0, 0), (756, 0), (756, 158), (650, 158), (606, 128), (148, 128), (104, 158), (0, 158)]
def barra(im): return pieza(im, (0, 0, 756, 162), BOR)
cab.paste(cab.crop((378, 0, 756, 162)).transpose(Image.FLIP_LEFT_RIGHT), (0, 0)); pon('mCab', barra(cab))
# ---- kit de interfaz
K = abre('interfaz.webp')
for n, c in {'bJugar': (36, 68, 428, 230), 'bMadera': (48, 260, 288, 360), 'bOscuro': (312, 262, 552, 360), 'bCadena': (576, 254, 818, 366), 'pCurvo': (48, 396, 302, 510), 'pSimple': (324, 402, 540, 502),
             'cMadera': (48, 546, 284, 844), 'cOro': (312, 544, 552, 848), 'cHierro': (580, 546, 816, 844)}.items(): pon(n, ajusta(recorta(K, c)), 88)
x = K.copy(); x.paste(K.crop((740, 444, 780, 465)).resize((143, 21)), (637, 444)); pon('bNivel', ajusta(recorta(x, (558, 406, 818, 500))), 88)
for i, n in enumerate(('iMisiones', 'iProgreso', 'iAjustes', 'iMoneda', 'iHeroe', 'iTienda')): pon(n, ajusta(recorta(K, (44 + i * 131 - (i > 3), 880, 168 + i * 131 - (i > 3), 998))), 88)
K2 = abre('iconos2.webp')
for n, x in (('iJugar', 116), ('iAspecto', 600), ('iVolver', 1082)): q = ajusta(recorta(K2, (x, 62, x + 402, 472))); pon(n, q.resize((124, round(124 * q.height / q.width)), Image.LANCZOS), 88)
# ---- limpieza: sin halo blanco alrededor del dibujo, sin huecos blancos y con la nieve del suelo difuminada
def limpia(n, huecos=None, fuego=False, suelo=0.55, q=84):
    im = MU[n].convert('RGBA'); w, h = im.size; p = im.load()
    if fuego:   # solo queda la llama, no el humo cortado
        for y in range(h):
            for x in range(w):
                r, g, b, a = p[x, y]; k = max(0, min(1, (y / h - 0.5) / 0.14)); f = max(0, min(1, (r - b - 28) / 45)) * min(1, y / 5) if r > 150 or y > h * 0.5 else 0; p[x, y] = (r, g, b, round(a * max(f, k)))
    if huecos:   # fondo blanco que quedó encerrado entre ramas, palos o el arco de la puerta
        X0, Y0, X1, Y1 = (round(v * e) for v, e in zip(huecos, (w, h, w, h)))
        ok = lambda x, y: X0 <= x < X1 and Y0 <= y < Y1 and p[x, y][3] > 200 and min(p[x, y][:3]) >= 232 and max(p[x, y][:3]) - min(p[x, y][:3]) < 16
        vis = set(); fuera = []
        for y0 in range(Y0, Y1):
            for x0 in range(X0, X1):
                if (x0, y0) in vis or not ok(x0, y0): continue
                C = [(x0, y0)]; vis.add((x0, y0))
                for x, y in C:
                    for t in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                        if t not in vis and ok(*t): vis.add(t); C.append(t)
                if len(C) > 5: fuera += C
        for x, y in fuera: p[x, y] = p[x, y][:3] + (0,)
    # halo: un píxel claro del borde junto a una línea oscura es esa línea mezclada con el papel blanco
    for paso in range(1):
        o = im.copy().load()
        for y in range(h):
            for x in range(w):
                r, g, b, a = o[x, y]
                if not a: continue
                L = min(r, g, b); borde = False; m = None; ml = 999
                for dx in range(-2, 3):
                    for dy in range(-2, 3):
                        u, v = x + dx, y + dy
                        if not (0 <= u < w and 0 <= v < h) or o[u, v][3] < 70: borde = borde or max(abs(dx), abs(dy)) < 2 or a < 250
                        else:
                            c = o[u, v]; l = c[0] + c[1] + c[2]
                            if l < ml: ml = l; m = c
                if not borde or m is None: continue
                lm = min(m[:3])
                if L - lm > 26 and L > 90: p[x, y] = tuple(round((c + 2 * d) / 3) if L < 150 else d for c, d in zip((r, g, b), m[:3])) + (round(a * min(1, max(0, 262 - L) / (255 - lm))),)
    sv = im.getchannel('A').filter(ImageFilter.GaussianBlur(0.7)).load()   # contorno suave
    for y in range(h):
        for x in range(w):
            a = p[x, y][3]
            if a: p[x, y] = p[x, y][:3] + (min(a, round(sv[x, y] * 1.3)),)
    # nieve y barro del suelo: el borde se desvanece en vez de cortarse
    F = 5 if w < 220 else 8
    A = Image.new('L', (w + 2 * F, h + 2 * F), 0); A.paste(im.getchannel('A'), (F, F))
    A = A.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(F * 0.55)).crop((F, F, F + w, F + h)).load()
    for y in range(int(h * suelo), h):
        for x in range(w):
            r, g, b, a = p[x, y]
            if a and min(r, g, b) > 125: p[x, y] = (r, g, b, min(a, round(A[x, y] * 1.0)))
    pon(n, im, q)
T = (0, 0, 1, 1)
for n in ('casa0', 'carro0', 'carro1', 'barriles', 'cofre', 'estand', 'tocon', 'mata0', 'piedra', 'pino0', 'pino1', 'pino2', 'roca0', 'roca1', 'roca2', 'puerta', 'esquina', 'torre', 'fortin', 'salud'): limpia(n)
for n in ('fortinF', 'saludF'): limpia(n, suelo=0.7)
for n in ('olla', 'estacas', 'mata1', 'mata2', 'seco0', 'seco1', 'valla'): limpia(n, huecos=T)
limpia('casa1', huecos=(0.62, 0.62, 0.9, 0.72)); limpia('rota', huecos=(0.44, 0.48, 0.6, 0.7)); limpia('fuego', fuego=True)
# ---- premios de nivel: capa y corona, recortadas de los iconos por su color
def color(caja, ok, ancho, sem):
    c = K2.crop(caja).convert('RGBA'); m = Image.new('L', c.size, 0); a, b = c.load(), m.load()
    for y in range(c.height):
        for x in range(c.width):
            if ok(*a[x, y][:3]): b[x, y] = 255
    m = m.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MinFilter(9)).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(5)); ImageDraw.floodfill(m, (sem[0] - caja[0], sem[1] - caja[1]), 200); m = m.point(lambda v: 255 if v == 200 else 0).filter(ImageFilter.GaussianBlur(0.8))
    c.putalpha(m); c = ajusta(c); return c.resize((ancho, round(ancho * c.height / c.width)), Image.LANCZOS)
pon('capa', color((684, 146, 922, 384), lambda r, g, b: r > 45 and r > g * 2.6 and r > b * 1.9, 110, (800, 300)), 88)
pon('corona', color((258, 132, 374, 212), lambda r, g, b: (r > 165 and g > 105 and r > b * 1.7) or r + g + b < 130, 70, (316, 190)), 90)
json.dump(OUT, open(D + '/nieve25.json', 'w'), separators=(',', ':'))
print(sum(map(len, OUT.values())) // 1024, 'KB', {k: MU[k].size for k in MU})
if len(sys.argv) > 1:
    json.dump({k: uri(MU[k], 'PNG', 90) for k in MU}, open(sys.argv[1] + '/nieve25_png.json', 'w'))   # node-canvas no lee WebP: tests/shot25.js usa esta copia
    for n, L, w in (('mu_mapa', [k for k in MU if k[:2] not in ('mC', 'mF', 'mP', 'mB') and not (k[0] in 'bpci' and k[1].isupper())], 1700), ('mu_menu', [k for k in MU if k[:2] in ('mC', 'mF', 'mP', 'mB') or (k[0] in 'bpci' and k[1].isupper())], 1700)):
        im = Image.new('RGB', (w, 2600), (120, 150, 190)); x = y = h = 0
        for k in L:
            q = MU[k].convert('RGBA')
            if x + q.width > w: x = 0; y += h + 6; h = 0
            im.paste(q, (x, y), q); x += q.width + 6; h = max(h, q.height)
        im.crop((0, 0, w, y + h)).save(sys.argv[1] + '/' + n + '.png')
