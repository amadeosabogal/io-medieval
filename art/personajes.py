"""Corta la hoja de 12 personajes (raw/personajes_v2.webp) en piezas articuladas. Solo necesita Pillow.
Uso: python3 art/personajes.py [carpeta_de_muestra]  ->  art/personajes.json  {ch:{pieza:[png,x,y,w,h]}, m:medidas comunes}
Todas las figuras comparten plantilla, así que las coordenadas son las de cada celda de la hoja.
La tela roja (y las capuchas) pasa a azul: el juego la recolorea para cada equipo."""
import base64, colorsys, io, json, os, sys
from PIL import Image, ImageChops as X, ImageDraw, ImageFilter
D = os.path.dirname(os.path.abspath(__file__)); ESC = .8
XS, YS = (0, 301, 603, 904), (0, 301, 603); TAM = (296, 294)
CEL = {'ogro_esp': (0, 0), 'hum_esp': (1, 0), 'elfo_esp': (2, 0), 'hum_rey': (3, 0), 'hum_arc': (0, 1), 'hum_lan': (1, 1),
       'elfo_rey': (2, 1), 'elfo_arc': (3, 1), 'elfo_lan': (0, 2), 'ogro_rey': (1, 2), 'ogro_arc': (2, 2), 'ogro_lan': (3, 2)}
# medidas comunes: centro del cuerpo en x=148, cabeza en y=47, pies en y=245
X0, Y0, W, H = 48, 47, 200, 198
PIV = dict(shL=(101, 152), shR=(191, 158), hipL=(121, 208), hipR=(174, 206), neck=(150, 150), fistL=(98, 209), fistR=(206, 178))
# ---- cabezas
CAB = {
 'hum': [(85, 30), (215, 30), (212, 100), (200, 125), (199, 140), (194, 152), (180, 159), (160, 161), (145, 158), (132, 151), (122, 142), (118, 132), (110, 124), (98, 116), (90, 100)],
 'ogro': [(88, 30), (215, 30), (212, 100), (206, 128), (201, 142), (192, 154), (180, 159), (160, 163), (145, 160), (133, 153), (124, 143), (118, 130), (111, 121), (106, 115), (95, 104), (90, 84)],
 'elfo': [(86, 30), (215, 30), (206, 85), (197, 120), (195, 151), (184, 152), (175, 154), (160, 156), (147, 150), (136, 160), (127, 151), (121, 140), (110, 128), (92, 128), (99, 114), (86, 90)],
 'hum_arc': [(90, 30), (215, 30), (207, 118), (204, 130), (198, 143), (188, 154), (180, 159), (162, 162), (145, 158), (130, 150), (118, 142), (104, 140), (96, 130), (94, 116), (99, 95), (90, 86)],
 'elfo_arc': [(87, 30), (215, 30), (204, 115), (205, 133), (196, 148), (184, 153), (172, 157), (160, 158), (147, 153), (136, 160), (126, 153), (117, 142), (106, 136), (96, 135), (95, 118), (98, 112), (90, 95), (87, 84)]}
# ---- brazo del arma
BRZ = [(101, 119), (112, 124), (122, 137), (128, 152), (125, 163), (118, 169), (110, 171), (107, 176), (108, 185), (112, 190), (112, 197), (116, 203), (120, 210), (117, 217), (105, 223), (90, 223), (80, 216), (76, 200), (70, 180), (74, 160), (70, 153), (80, 135), (90, 124)]
BRZ_REY = [(88, 130), (100, 125), (110, 131), (120, 143), (119, 157), (113, 167), (106, 171), (108, 185), (112, 196), (117, 203), (119, 211), (114, 218), (100, 223), (84, 218), (79, 206), (75, 188), (75, 178), (78, 172), (74, 160), (70, 152)]
BRA = {'hum_arc': [(92, 145), (108, 152), (118, 163), (116, 172), (106, 178), (109, 188), (117, 196), (119, 206), (117, 216), (105, 223), (88, 223), (79, 213), (70, 180), (74, 163), (76, 152), (82, 146)],
 'elfo_arc': [(90, 137), (102, 133), (115, 141), (122, 152), (120, 163), (113, 171), (107, 174), (107, 182), (113, 190), (119, 205), (118, 217), (103, 223), (85, 219), (78, 206), (70, 180), (75, 160), (72, 152)],
 'hum_rey': BRZ_REY, 'elfo_rey': BRZ_REY,
 'ogro_rey': [(78, 160), (100, 158), (116, 161), (117, 172), (109, 180), (113, 188), (112, 197), (118, 206), (118, 214), (108, 224), (88, 223), (77, 206), (70, 192), (72, 175)]}
# ---- brazo libre con escudo o arco
RED = [(187, 151), (193, 145), (200, 135), (225, 133), (246, 160), (246, 195), (225, 222), (205, 220), (190, 209), (190, 165)]
HOJ = [(189, 150), (194, 146), (215, 122), (232, 122), (243, 155), (244, 185), (225, 214), (205, 224), (192, 214), (190, 195), (190, 168)]
BLA = [(188, 151), (194, 150), (197, 134), (230, 137), (246, 158), (241, 190), (225, 214), (200, 224), (191, 214), (190, 195), (190, 165)]
LIB = {'hum_esp': [RED], 'ogro_esp': [RED], 'ogro_lan': [RED], 'ogro_rey': [RED], 'elfo_esp': [HOJ], 'elfo_lan': [HOJ], 'hum_rey': [BLA], 'hum_lan': [BLA], 'elfo_rey': [BLA],
 'hum_arc': [[(190, 150), (194, 150), (207, 129), (218, 97), (222, 88), (240, 86), (236, 105), (236, 145), (226, 165), (222, 185), (212, 199), (196, 206), (188, 196)],
             [(200, 196), (186, 199), (165, 212), (150, 221), (145, 238), (153, 241), (158, 229), (175, 219), (197, 206)]],
 'elfo_arc': [[(189, 150), (195, 152), (221, 116), (225, 104), (240, 100), (232, 125), (234, 150), (222, 180), (218, 192), (206, 202), (192, 214), (189, 200)]],
 'ogro_arc': [[(188, 151), (196, 156), (214, 180), (222, 194), (216, 207), (200, 211), (191, 204), (190, 185)]]}
# ---- armas (parte de delante y mango que asoma detrás del puño)
POM = [(65, 206), (79, 205), (85, 214), (82, 224), (70, 227), (64, 222)]
ARM = {
 'ogro_esp': [[(108, 195), (125, 190), (136, 189), (132, 172), (145, 163), (160, 172), (159, 185), (165, 195), (182, 205), (167, 222), (150, 229), (131, 226), (138, 209), (116, 211)], [(60, 211), (80, 205), (86, 216), (70, 229), (60, 223)]],
 'hum_esp': [[(110, 182), (118, 180), (122, 188), (160, 171), (180, 169), (184, 173), (178, 184), (165, 193), (126, 207), (130, 215), (123, 219), (115, 213), (116, 203), (111, 195)], POM],
 'elfo_esp': [[(110, 182), (118, 180), (121, 190), (150, 180), (170, 168), (180, 155), (184, 161), (179, 181), (165, 193), (140, 202), (126, 206), (131, 216), (124, 220), (115, 213), (116, 203), (111, 195)], POM],
 'hum_rey': [[(109, 179), (118, 177), (122, 189), (180, 161), (204, 158), (204, 168), (192, 183), (160, 197), (128, 208), (131, 221), (120, 223), (114, 213), (117, 203), (110, 193)], POM],
 'elfo_rey': [[(110, 182), (118, 180), (122, 190), (160, 181), (185, 169), (207, 150), (210, 154), (200, 173), (175, 191), (140, 204), (126, 207), (131, 217), (124, 220), (115, 213), (116, 203), (111, 195)], POM],
 'hum_lan': [[(108, 197), (180, 146), (199, 126), (205, 117), (212, 109), (215, 101), (253, 84), (258, 90), (237, 122), (212, 135), (206, 134), (186, 153), (112, 209)], [(55, 231), (82, 212), (88, 221), (62, 244), (54, 240)]],
 'elfo_lan': [[(108, 198), (149, 183), (151, 178), (165, 166), (201, 155), (205, 161), (180, 181), (158, 188), (150, 193), (112, 210)], [(52, 223), (80, 210), (86, 220), (60, 236), (52, 232)]],
 'ogro_arc': [[(108, 199), (137, 188), (137, 183), (150, 172), (180, 169), (183, 175), (165, 191), (148, 196), (112, 210)], [(52, 224), (80, 209), (86, 219), (60, 236), (52, 232)]],
 'ogro_lan': [[(108, 197), (134, 190), (135, 182), (146, 182), (155, 173), (182, 169), (186, 175), (165, 192), (145, 198), (130, 202), (112, 210)], [(52, 216), (78, 207), (86, 217), (62, 232), (53, 227)]],
 'ogro_rey': [[(110, 195), (125, 190), (136, 189), (132, 172), (145, 163), (160, 172), (159, 185), (165, 195), (182, 205), (167, 222), (150, 229), (131, 226), (138, 209), (118, 211)]],
 'hum_arc': [[(110, 200), (147, 188), (145, 183), (158, 174), (167, 186), (160, 196), (116, 209)], [(54, 216), (68, 209), (80, 210), (84, 219), (72, 230), (58, 237)]]}
PIE = [(100, 217), (139, 219), (139, 250), (100, 250)], [(156, 219), (190, 210), (196, 220), (197, 238), (156, 238)]
CUERPO = [(112, 142), (186, 142), (190, 165), (190, 208), (172, 219), (145, 222), (112, 217), (107, 188), (107, 165)]
DOLL = 'elfo_arc'
def poly(ps):
    m = Image.new('L', TAM, 0); d = ImageDraw.Draw(m)
    for p in ps: d.polygon(p, fill=255)
    return m
def celda(hoja, n):
    """recorta la celda, quita el fondo blanco y la sombra, y limpia el borde claro"""
    c, f = CEL[n]; im = Image.new('RGB', TAM, 'white'); im.paste(hoja.crop((XS[c] + 3, YS[f] + 3, min(XS[c] + TAM[0], 1200) - 3, min(YS[f] + TAM[1], 898) - 3)), (3, 3))
    p = im.load(); w, h = TAM; fondo = bytearray(w * h)
    def claro(x, y): r, g, b = p[x, y]; return min(r, g, b) > 150 and max(r, g, b) - min(r, g, b) < 16
    pila = [(0, 0), (w - 1, 0), (0, h - 1)]
    if n.endswith('_arc'): pila += [(215, 130), (216, 145), (212, 150), (212, 140), (218, 155), (200, 143), (203, 139), (198, 147), (206, 134)]
    while pila:
        x, y = pila.pop()
        if 0 <= x < w and 0 <= y < h and not fondo[y * w + x] and claro(x, y): fondo[y * w + x] = 1; pila += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    out = im.convert('RGBA'); q = out.load()
    for y in range(h):
        for x in range(w):
            if fondo[y * w + x]: q[x, y] = (0, 0, 0, 0); continue
            cerca = any(0 <= x + i < w and 0 <= y + j < h and fondo[(y + j) * w + x + i] for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1), (2, 0), (-2, 0), (0, 2), (0, -2), (1, 1), (-1, -1), (1, -1), (-1, 1)))
            if cerca:   # el contorno es oscuro: lo claro del borde es fondo mezclado
                r, g, b = p[x, y]; l = max(r, g, b); a = max(0, min(255, int((225 - l) * 255 / 165))); q[x, y] = (min(r, 34), min(g, 26), min(b, 24), a)
    return out
def azul(im, n):
    """tela roja y capuchas -> azul; el acero azulado -> gris"""
    q = im.load(); w, h = im.size; cap = poly([CAB['hum_arc']]).load() if n == 'hum_arc' else None
    for y in range(h):
        for x in range(w):
            r, g, b, a = q[x, y]
            if not a: continue
            H_, S, V = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255); H_ *= 360; tela = False
            if (H_ > 346 or H_ < 11) and S > .52 and V > .2: tela = True
            elif n in ('elfo_arc', 'elfo_rey') and 95 < H_ < 175 and S > .2 and not (n == 'elfo_arc' and 72 < x < 121 and 134 < y < 172): tela = True; V *= 1.5; S = max(S, .7)
            elif cap is not None and 12 <= H_ < 40 and S > .3 and V > .2:
                cara = (x - 170) ** 2 / 47 ** 2 + (y - 118) ** 2 / 44 ** 2 < 1 or y > 158 and x > 192 or x < 92 or y > 176 or x > 206 or (x > 188 and y > 146) or (y > 150 and x < 118) or (V > .7 and S < .52)
                if not cara: tela = True; V *= 1.45; S = .8
            if tela: r, g, b = colorsys.hsv_to_rgb(214 / 360, min(1, S * .9), min(1, V * 1.18)); q[x, y] = (round(r * 255), round(g * 255), round(b * 255), a)
            elif 180 < H_ < 260 and S > .16: r, g, b = colorsys.hsv_to_rgb(H_ / 360, .14, V); q[x, y] = (round(r * 255), round(g * 255), round(b * 255), a)
    return im
def con(im, m): q = im.copy(); q.putalpha(X.multiply(im.getchannel('A'), m)); return q
def motas(q, minimo=70):
    """borra los restos sueltos de menos de `minimo` píxeles"""
    a = q.getchannel('A'); p = a.load(); w, h = q.size; visto = bytearray(w * h)
    for y in range(h):
        for x in range(w):
            if p[x, y] < 24: p[x, y] = 0
    for y in range(h):
        for x in range(w):
            if visto[y * w + x] or not p[x, y]: continue
            pila = [(x, y)]; visto[y * w + x] = 1; isla = []
            while pila:
                i, j = pila.pop(); isla.append((i, j))
                for u, v in ((i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)):
                    if 0 <= u < w and 0 <= v < h and p[u, v] and not visto[v * w + u]: visto[v * w + u] = 1; pila.append((u, v))
            if len(isla) < minimo:
                for i, j in isla: p[i, j] = 0
    q.putalpha(a)
def cortar(n, F):
    im = F[n]; raza = n.split('_')[0]
    arma = poly(ARM.get(n, [])); brL = poly([BRA.get(n, BRZ)]); arma = X.subtract(arma, poly([[(84, 200), (110, 200), (117, 212), (112, 222), (86, 222)]]))
    brL = X.subtract(brL, arma); usado = X.lighter(arma, brL)
    lib = X.subtract(poly(LIB[n]), usado); usado = X.lighter(usado, lib)
    cab = X.subtract(poly([CAB.get(n, CAB[raza])]), usado); usado = X.lighter(usado, cab)
    pz = {}; piel = {'ogro': (118, 158, 66), 'hum': (92, 58, 36), 'elfo': (92, 58, 36)}[raza]
    # piernas: con un muñón que sube por debajo de la túnica
    for k, p, mu in (('legL', PIE[0], (111, 202, 133, 224)), ('legR', PIE[1], (164, 200, 184, 218))):
        b = Image.new('RGBA', TAM); d = ImageDraw.Draw(b); d.rectangle(mu, fill=(28, 20, 16, 255)); d.rectangle((mu[0] + 3, mu[1], mu[2] - 3, mu[3]), fill=piel + (255,))
        m = X.subtract(poly([p]), arma); pz[k] = Image.alpha_composite(b, con(im, m)); usado = X.lighter(usado, X.multiply(m, poly([[(100, 221), (139, 221), (139, 250), (100, 250)], [(156, 221), (190, 213), (197, 213), (197, 238), (156, 238)]])))
    # torso: silueta lisa + túnica limpia del arquero elfo + lo propio
    b = Image.new('RGBA', TAM); d = ImageDraw.Draw(b); d.polygon(CUERPO, fill=(34, 60, 104, 255)); d.line(CUERPO + CUERPO[:1], fill=(24, 18, 20, 255), width=3)
    don = X.subtract(poly([[(121, 172), (190, 168), (191, 209), (172, 221), (145, 224), (119, 219), (116, 190)]]), X.lighter(poly([BRA[DOLL]]), poly(LIB[DOLL])))
    b = Image.alpha_composite(b, con(F[DOLL], don))
    sucio = arma.filter(ImageFilter.MaxFilter(3)); m = X.subtract(X.invert(usado), sucio)
    if not n.endswith('_rey'): m = X.subtract(m, poly([[(55, 162), (105, 162), (108, 190), (113, 226), (55, 240)]]))   # restos de tinta junto al brazo
    pz['torso'] = Image.alpha_composite(b, con(im, m))
    c = con(im, cab)
    if n == 'hum_lan': c = Image.alpha_composite(con(F['hum_esp'], X.multiply(poly([CAB['hum']]), arma.filter(ImageFilter.MaxFilter(5)))), con(im, X.subtract(cab, arma.filter(ImageFilter.MaxFilter(3)))))
    pz['head'] = c
    s = con(im, lib)
    if n == 'elfo_lan': s = Image.alpha_composite(con(F['elfo_esp'], X.multiply(poly(LIB[n]), arma.filter(ImageFilter.MaxFilter(5)))), s)
    elif n.endswith('_rey') and n != 'ogro_rey':   # tapa el hueco que deja la punta de la espada
        g = con(F['hum_lan'], X.multiply(poly(LIB['hum_lan']), arma.filter(ImageFilter.MaxFilter(3))))
        if n == 'elfo_rey': a = g.getchannel('A'); g = g.convert('L').convert('RGBA'); g.putalpha(a)
        s = Image.alpha_composite(g, s)
    pz['armR'] = s; pz['armL'] = con(im, brL)
    if n in ARM: pz['arma'] = con(im, arma)
    out = {}
    for k, q in pz.items():
        motas(q); bb = q.getchannel('A').getbbox(); q = q.crop(bb)
        q = q.convert('RGBa').resize((max(1, round(q.width * ESC)), max(1, round(q.height * ESC))), Image.LANCZOS).convert('RGBA')
        f = io.BytesIO(); q.quantize(64, method=Image.Quantize.FASTOCTREE).save(f, 'PNG', optimize=True)
        out[k] = ['data:image/png;base64,' + base64.b64encode(f.getvalue()).decode(), bb[0] - X0, bb[1] - Y0, bb[2] - bb[0], bb[3] - bb[1]]
    return out, pz
if __name__ == '__main__':
    hoja = Image.open(f'{D}/raw/personajes_v2.webp').convert('RGB'); F = {n: azul(celda(hoja, n), n) for n in CEL}
    r = {'ch': {}, 'm': {'W': W, 'H': H, **{k: [x - X0, y - Y0] for k, (x, y) in PIV.items()}}}; sal = sys.argv[1] if len(sys.argv) > 1 else None
    if sal: hoja2 = Image.new('RGB', (296 * 8, 294 * 12), (120, 160, 90))
    for i, n in enumerate(CEL):
        r['ch'][n], pz = cortar(n, F)
        if sal:
            t = Image.new('RGBA', TAM)
            for j, k in enumerate(('legR', 'legL', 'torso', 'armR', 'head', 'arma', 'armL')):
                if k in pz: t = Image.alpha_composite(t, pz[k]); hoja2.paste(pz[k], (296 * (j + 1), 294 * i), pz[k])
            hoja2.paste(t, (0, 294 * i), t)
    if sal: hoja2.save(f'{sal}/piezas.png')
    json.dump(r, open(f'{D}/personajes.json', 'w'), separators=(',', ':')); print(os.path.getsize(f'{D}/personajes.json') // 1024, 'KB')
