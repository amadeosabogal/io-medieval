"""Corta los 16 personajes de raw/razas_v3 (romanos, egipcios, bárbaros e ingleses) en piezas articuladas. Solo necesita Pillow.
Uso: python3 art/razas_v3.py [carpeta_de_muestra]  ->  art/razas_v3.json  {personaje:{pieza:[png,x,y,w,h]}}
Usan la misma plantilla que personajes.py: 1024 px = 296 de la celda, con las mismas articulaciones."""
import base64, colorsys, glob, io, json, os, sys
from PIL import Image, ImageChops as X, ImageDraw, ImageFilter
from personajes import D, ESC, TAM, X0, Y0, CUERPO, poly, con, motas
PIE = [(100, 221), (139, 223), (139, 250), (100, 250)], [(156, 223), (175, 219), (192, 211), (197, 213), (197, 238), (156, 238)]
BAJO = [(108, 180), (111, 188), (113, 197), (118, 203), (120, 211), (114, 218), (104, 224), (90, 223), (81, 217), (77, 200), (71, 180), (73, 162)]
CAB = {
 'rom_lan': [(88, 88), (92, 50), (115, 25), (150, 15), (192, 28), (180, 52), (198, 78), (198, 105), (197, 140), (190, 152), (175, 160), (155, 158), (140, 148), (133, 146), (126, 135), (117, 124), (105, 122), (92, 122), (100, 108), (100, 90)],
 'rom_rey': [(88, 88), (92, 50), (115, 25), (150, 15), (192, 28), (180, 52), (198, 78), (198, 105), (202, 132), (198, 138), (196, 150), (180, 160), (160, 157), (145, 150), (133, 143), (126, 135), (118, 125), (105, 122), (92, 122), (100, 108), (100, 90)],
 'rom_arc': [(98, 84), (102, 65), (125, 50), (150, 46), (180, 57), (197, 80), (198, 100), (201, 135), (196, 150), (180, 160), (160, 159), (144, 150), (128, 138), (116, 126), (105, 123), (92, 121), (100, 108)],
 'egi_lan': [(77, 131), (91, 90), (102, 63), (125, 52), (150, 46), (180, 53), (196, 68), (208, 122), (200, 133), (198, 160), (186, 163), (184, 150), (165, 154), (145, 149), (134, 143), (137, 168), (122, 165), (116, 153), (108, 140), (98, 136)],
 'egi_arc': [(76, 93), (79, 81), (100, 77), (108, 60), (130, 50), (160, 51), (185, 63), (194, 78), (194, 110), (192, 135), (180, 151), (165, 154), (145, 149), (125, 140), (112, 138), (98, 131), (92, 118), (93, 107), (87, 105)],
 'bar_lan': [(82, 112), (97, 95), (100, 70), (110, 56), (130, 49), (165, 48), (190, 63), (204, 95), (204, 118), (197, 142), (185, 155), (165, 161), (145, 159), (132, 152), (127, 162), (118, 155), (112, 142), (103, 134), (84, 134), (87, 120)],
 'bar_arc': [(95, 82), (105, 63), (130, 48), (150, 45), (175, 51), (199, 74), (204, 95), (201, 125), (198, 146), (190, 158), (170, 165), (150, 159), (138, 151), (131, 156), (122, 151), (113, 143), (104, 136), (95, 133), (96, 105)],
 'bar_rey': [(88, 75), (97, 50), (108, 42), (107, 60), (115, 62), (135, 48), (148, 43), (165, 50), (183, 62), (189, 41), (207, 55), (203, 78), (196, 86), (198, 105), (202, 136), (196, 146), (197, 160), (190, 173), (180, 166), (172, 173), (160, 173), (152, 179), (145, 170), (145, 152), (138, 146), (125, 137), (116, 128), (104, 122), (100, 110), (102, 88)],
 'ing_lan': [(77, 113), (95, 95), (102, 80), (111, 60), (130, 47), (148, 43), (175, 54), (196, 81), (221, 96), (217, 103), (198, 107), (199, 135), (191, 150), (172, 161), (155, 158), (140, 151), (128, 142), (126, 134), (115, 131), (104, 119)],
 'ing_arc': [(92, 83), (103, 74), (120, 54), (142, 46), (170, 54), (196, 77), (203, 100), (204, 125), (199, 146), (188, 159), (170, 164), (150, 158), (135, 149), (125, 141), (112, 140), (93, 136), (87, 121), (94, 98), (97, 89)],
 'ing_rey': [(94, 50), (115, 50), (125, 44), (140, 49), (146, 40), (155, 49), (172, 38), (185, 48), (201, 50), (197, 90), (201, 125), (197, 140), (193, 151), (178, 161), (160, 158), (144, 151), (130, 139), (128, 133), (110, 129), (94, 121), (102, 98), (99, 70)]}
CAB['egi_rey'] = CAB['egi_lan']
HOM = {  # hombro de cada brazo del arma; el resto del brazo es común (BAJO)
 'rom_lan': [(75, 148), (84, 135), (100, 125), (116, 128), (130, 146), (131, 160), (118, 166), (113, 173)], 'rom_rey': [(74, 152), (86, 138), (100, 132), (115, 145), (121, 155), (113, 167)],
 'rom_arc': [(75, 160), (88, 143), (98, 145), (112, 160), (124, 168), (115, 178)], 'egi_lan': [(73, 152), (84, 137), (97, 132), (110, 144), (119, 158), (113, 168)],
 'egi_arc': [(79, 160), (90, 145), (100, 142), (112, 152), (119, 165), (113, 172)], 'bar_lan': [(75, 150), (90, 150), (113, 160), (119, 168), (112, 176)],
 'bar_arc': [(82, 153), (92, 152), (107, 156), (119, 165), (113, 176)], 'bar_rey': [(80, 156), (92, 154), (110, 156), (119, 163), (112, 172)],
 'ing_lan': [(75, 150), (84, 135), (100, 126), (114, 129), (126, 147), (123, 160), (114, 168)], 'ing_arc': [(76, 158), (88, 144), (100, 142), (119, 160), (117, 173)],
 'ing_rey': [(73, 152), (87, 134), (102, 132), (119, 148), (121, 158), (113, 167)]}
HOM['egi_rey'] = HOM['egi_lan']
ARCO = [[(189, 145), (200, 149), (199, 160), (205, 158), (211, 165), (220, 150), (221, 112), (219, 98), (230, 87), (237, 93), (230, 110), (233, 140), (227, 164), (217, 180), (216, 195), (202, 202), (191, 197), (189, 180)],
        [(200, 196), (197, 205), (183, 220), (161, 227), (154, 241), (144, 239), (147, 225), (165, 213), (180, 206), (188, 197)]]
ESE = [[(186, 160), (196, 157), (200, 145), (213, 135), (229, 141), (241, 165), (233, 196), (219, 226), (211, 226), (191, 211), (191, 192), (187, 180)]]
OVA = [[(188, 143), (197, 143), (201, 131), (230, 135), (242, 153), (238, 190), (223, 217), (205, 227), (191, 216), (189, 200), (189, 165)]]
LIB = {'rom_lan': [[(188, 152), (196, 150), (203, 152), (206, 146), (219, 142), (218, 132), (225, 128), (241, 138), (233, 180), (226, 223), (205, 234), (193, 229), (197, 205), (190, 200), (189, 180)]],
 'rom_rey': OVA, 'ing_rey': OVA, 'egi_lan': ESE, 'egi_rey': ESE, 'rom_arc': ARCO, 'egi_arc': ARCO, 'bar_arc': ARCO, 'ing_arc': ARCO, 'bar_rey': [],
 'bar_lan': [[(186, 165), (198, 160), (199, 145), (212, 139), (229, 146), (239, 170), (233, 206), (212, 222), (198, 220), (189, 209), (194, 200), (187, 185)]],
 'ing_lan': [[(186, 158), (197, 157), (199, 150), (220, 144), (232, 134), (241, 137), (237, 180), (226, 223), (213, 236), (202, 224), (197, 200), (190, 197), (188, 175)]]}
POM = [(65, 208), (80, 205), (88, 218), (82, 225), (70, 224), (64, 215)]
FLE = [[(110, 197), (146, 183), (144, 175), (160, 173), (169, 183), (166, 193), (150, 197), (148, 190), (113, 207)], [(55, 216), (68, 210), (82, 211), (88, 222), (74, 229), (61, 235)]]
ARM = {'rom_lan': [[(109, 199), (150, 170), (202, 127), (204, 117), (216, 110), (218, 102), (254, 85), (256, 90), (236, 121), (217, 131), (210, 134), (206, 132), (155, 176), (113, 207)], [(80, 211), (90, 221), (66, 242), (57, 237), (59, 229)]],
 'ing_lan': [[(109, 199), (150, 171), (202, 136), (204, 126), (217, 119), (220, 111), (259, 95), (260, 100), (239, 129), (219, 134), (212, 140), (206, 139), (155, 178), (113, 207)], [(78, 210), (88, 222), (64, 243), (54, 238), (56, 230)]],
 'bar_lan': [[(109, 199), (150, 170), (200, 131), (204, 119), (216, 112), (218, 101), (254, 85), (256, 90), (237, 121), (222, 125), (216, 141), (208, 139), (206, 133), (155, 176), (113, 207)], [(80, 211), (90, 221), (66, 242), (57, 237), (59, 229)]],
 'egi_lan': [[(109, 198), (148, 181), (152, 177), (160, 177), (164, 169), (197, 165), (201, 169), (186, 183), (166, 190), (158, 189), (150, 194), (113, 209)], [(80, 208), (88, 221), (62, 231), (55, 226), (56, 218)]],
 'rom_rey': [[(109, 185), (117, 182), (122, 191), (175, 164), (200, 166), (200, 172), (187, 186), (127, 208), (129, 218), (121, 220), (115, 214), (118, 203), (112, 195)], POM],
 'ing_rey': [[(109, 183), (117, 180), (122, 191), (205, 156), (225, 155), (226, 161), (206, 184), (160, 201), (126, 208), (131, 219), (122, 222), (115, 214), (118, 203), (112, 195)], POM],
 'egi_rey': [[(109, 185), (118, 183), (121, 193), (139, 184), (150, 187), (170, 177), (180, 168), (198, 166), (193, 183), (180, 195), (160, 204), (140, 204), (127, 208), (129, 218), (121, 220), (115, 214), (118, 203), (112, 195)], POM],
 'bar_rey': [[(109, 195), (135, 187), (188, 175), (196, 164), (210, 162), (219, 169), (223, 160), (209, 148), (218, 139), (248, 137), (246, 152), (259, 154), (259, 170), (254, 175), (272, 193), (262, 206), (235, 215), (206, 216), (216, 200), (226, 181), (221, 181), (218, 192), (200, 198), (190, 189), (140, 203), (112, 208)], [(82, 207), (89, 218), (66, 224), (59, 218), (61, 208)]],
 'rom_arc': FLE, 'bar_arc': FLE,
 'ing_arc': [[(110, 197), (145, 181), (144, 175), (160, 171), (169, 180), (169, 195), (160, 208), (148, 206), (145, 204), (113, 209)], [(55, 216), (61, 208), (80, 207), (88, 222), (74, 229), (61, 235)]]}
DON = {'rom_lan': 'rom_arc', 'ing_lan': 'ing_arc', 'bar_lan': 'bar_arc'}   # la misma cara, sin la lanza delante
PIEL = {'egi': (205, 124, 76)}
# ---- a caballo: patas (polígono, cadera), cola, cabeza, brazo y arma
PATA = {'tz': ([(90, 208), (117, 208), (116, 222), (118, 243), (94, 243), (95, 225)], (104, 204)), 'td': ([(118, 214), (139, 217), (143, 235), (117, 235)], (128, 208)), 'dz': ([(142, 212), (171, 214), (171, 249), (146, 249), (146, 230)], (158, 206)), 'dd': ([(171, 210), (195, 204), (194, 242), (171, 242)], (184, 202))}
PATI = {'tz': ([(94, 216), (117, 218), (118, 243), (94, 243)], (104, 204)), 'td': ([(119, 214), (143, 217), (143, 235), (117, 235)], (130, 208)), 'dz': ([(147, 226), (171, 226), (173, 249), (146, 249)], (158, 208)), 'dd': ([(171, 224), (195, 219), (194, 242), (173, 242)], (184, 204))}
PATE = {'tz': ([(141, 212), (160, 215), (159, 243), (141, 243)], (151, 204)), 'td': ([(160, 215), (179, 218), (179, 238), (160, 238)], (168, 206)), 'dz': ([(185, 214), (205, 216), (204, 251), (186, 251)], (195, 206)), 'dd': ([(205, 212), (222, 207), (220, 243), (204, 243)], (212, 202))}
COLA = [(69, 217), (71, 195), (77, 172), (92, 166), (100, 171), (95, 182), (92, 196), (88, 212), (76, 218)]
LAN = [(76, 40), (82, 40), (96, 66), (92, 82), (108, 137), (118, 162), (131, 223), (120, 223), (106, 166), (96, 137), (84, 84), (77, 74)]
MON = {
 'rom_cab': dict(p=PATA, cola=COLA, cab=[(99, 107), (104, 90), (106, 74), (115, 57), (140, 46), (165, 54), (178, 74), (178, 90), (181, 116), (170, 131), (150, 134), (138, 126), (136, 122), (125, 119), (112, 109)], br=[(87, 148), (91, 128), (99, 114), (112, 109), (123, 117), (129, 130), (119, 138), (120, 150), (117, 164), (100, 167), (89, 161)], ar=[LAN]),
 'ing_cab': dict(p=PATI, cola=COLA, cab=[(104, 61), (109, 48), (125, 31), (149, 34), (151, 48), (166, 54), (178, 74), (179, 90), (175, 121), (161, 131), (140, 124), (125, 113), (108, 109), (105, 80)], br=[(86, 148), (91, 128), (100, 113), (114, 110), (126, 119), (128, 130), (118, 139), (120, 150), (117, 165), (100, 167), (88, 161)], ar=[LAN]),
 'bar_cab': dict(p=PATA, cola=COLA, cab=[(98, 101), (103, 83), (104, 74), (111, 54), (130, 47), (155, 45), (181, 61), (179, 85), (181, 106), (173, 131), (150, 137), (138, 129), (128, 119), (115, 113), (100, 107)], br=None, ar=[[(188, 84), (196, 76), (205, 78), (215, 78), (241, 85), (236, 110), (217, 131), (212, 111), (206, 125), (205, 137), (197, 141), (188, 146), (177, 145), (178, 135), (190, 128), (199, 105), (188, 102)]]),
 'egi_cab': dict(p=PATE, cola=None, rueda=(84, 209, 25, 31), cab=[(81, 106), (94, 70), (104, 54), (125, 49), (146, 54), (154, 67), (161, 105), (150, 122), (143, 121), (139, 113), (125, 118), (114, 114), (115, 128), (105, 123), (95, 111)], br=[(80, 140), (87, 125), (95, 117), (106, 125), (104, 135), (111, 145), (113, 155), (102, 166), (92, 161), (90, 152)], ar=[[(108, 146), (140, 132), (180, 112), (182, 107), (195, 99), (222, 91), (223, 96), (206, 109), (193, 114), (186, 121), (145, 140), (112, 155)], [(57, 169), (90, 152), (95, 163), (61, 177)]])}
JIN = [(60, 168), (92, 164), (112, 172), (118, 166), (145, 165), (152, 161), (165, 151), (178, 148), (185, 143), (190, 132), (200, 141), (212, 130), (222, 138), (240, 200), (200, 252), (60, 252)]   # caballo sin jinete, para elfos y orcos
def limpia(n):
    """reduce a la celda, quita el fondo blanco y la sombra y limpia el borde claro"""
    im = Image.open(glob.glob(f'{D}/raw/razas_v3/{n}.*')[0]).convert('RGB').resize((TAM[0], 296), Image.LANCZOS).crop((0, 0) + TAM)
    p = im.load(); w, h = TAM; fondo = bytearray(w * h)
    def claro(x, y): r, g, b = p[x, y]; return min(r, g, b) > 150 and max(r, g, b) - min(r, g, b) < 16
    pila = [(0, 0), (w - 1, 0), (0, h - 1)]
    if n.endswith('_arc'): pila += [(215, 130), (216, 145), (212, 150), (212, 140), (206, 150), (203, 145), (214, 120), (208, 143)]
    if n == 'egi_cab': pila += [(156, 165), (170, 165), (84, 190), (96, 199), (97, 214), (90, 228), (76, 228), (70, 213), (69, 200), (76, 190), (91, 190), (142, 230), (115, 216), (187, 230)]
    if n == 'egi_arc': pila += [(196, 157)]
    for a, b, c, d in ([(84, 110, 102, 134)] if n.endswith('_arc') else [(148, 143, 187, 173), (62, 180, 108, 238)] if n == 'egi_cab' else [(194, 138, 207, 166)] if n in ('rom_rey', 'ing_rey') else []): pila += [(x, y) for x in range(a, c) for y in range(b, d) if claro(x, y)]
    while pila:
        x, y = pila.pop()
        if 0 <= x < w and 0 <= y < h and not fondo[y * w + x] and claro(x, y): fondo[y * w + x] = 1; pila += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    out = im.convert('RGBA'); q = out.load(); V = ((1, 0), (-1, 0), (0, 1), (0, -1), (2, 0), (-2, 0), (0, 2), (0, -2), (1, 1), (-1, -1), (1, -1), (-1, 1))
    for y in range(h):
        for x in range(w):
            if fondo[y * w + x]: q[x, y] = (0, 0, 0, 0); continue
            if any(0 <= x + i < w and 0 <= y + j < h and fondo[(y + j) * w + x + i] for i, j in V):
                r, g, b = p[x, y]; a = max(0, min(255, int((225 - max(r, g, b)) * 255 / 165))); q[x, y] = (min(r, 34), min(g, 26), min(b, 24), a)
    return out
def azul(im, n):
    """la tela roja (y la cinta y la capucha) pasa a azul, que el juego recolorea; el acero azulado queda gris"""
    q = im.load(); w, h = im.size; egi = n.startswith('egi')
    for y in range(h):
        for x in range(w):
            r, g, b, a = q[x, y]
            if not a: continue
            H_, S, V = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255); H_ *= 360; tela = (H_ > 346 or H_ < 11) and S > .58 and V > .2
            if n == 'egi_arc' and y < 108 and 30 < H_ < 52 and S > .25 and V > .3 and not (x < 86 and y > 95): tela = True; S = .75; V *= .95
            if n == 'ing_arc' and 24 < H_ < 48 and .2 < S < .52 and V < .72 and (y < 122 or x < 124 and y < 180 or 150 < y < 178) and not (x > 134 and 92 < y < 150): tela = True; S = .78; V *= 1.35
            if egi and 185 < H_ < 235 and S > .3: tela = True; S = max(S, .7)
            if tela: r, g, b = colorsys.hsv_to_rgb(214 / 360, min(1, S * .9), min(1, V * 1.18))
            elif 180 < H_ < 260 and S > .16: r, g, b = colorsys.hsv_to_rgb(H_ / 360, .14, V)
            else: continue
            q[x, y] = (round(r * 255), round(g * 255), round(b * 255), a)
    return im
def relleno(im, hueco):
    """rellena `hueco` copiando hacia dentro el color de alrededor (ignora la línea negra del contorno)"""
    w, h = TAM; q = im.copy(); p = q.load(); m = hueco.load(); vac = {(x, y) for y in range(h) for x in range(w) if m[x, y] > 60}
    for x, y in vac: p[x, y] = (0, 0, 0, 0)
    frente = vac
    while frente:
        nue = {}
        for x, y in frente:
            c = [p[x + i, y + j] for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)) if 0 <= x + i < w and 0 <= y + j < h and (x + i, y + j) not in vac]
            c = [k for k in c if k[3] > 200]
            if c: cl = [k for k in c if sum(k[:3]) > 150] or c; nue[x, y] = tuple(sum(k[i] for k in cl) // len(cl) for i in range(3)) + (255,)
        if not nue: break
        for k, v in nue.items(): p[k] = v
        vac -= set(nue); frente = vac
    return q
crece = lambda m, n=3: m.filter(ImageFilter.MaxFilter(n))
def tocon(raza, im, mu, col=None):
    b = Image.new('RGBA', TAM); d = ImageDraw.Draw(b); d.rectangle(mu, fill=(28, 20, 16, 255)); d.rectangle((mu[0] + 3, mu[1], mu[2] - 3, mu[3]), fill=(col or PIEL.get(raza, (92, 58, 36))) + (255,)); return b
def apie(n, F):
    im = F[n]; raza = n[:3]; puno = poly([[(84, 200), (110, 200), (117, 212), (112, 222), (86, 222)]])
    arma = X.subtract(poly(ARM.get(n, [])), puno); br = X.subtract(poly([HOM[n] + BAJO]), arma); usado = X.lighter(arma, br)
    lib0 = poly(LIB[n]); lib = X.subtract(lib0, usado); usado = X.lighter(usado, lib); cab0 = poly([CAB[n]]); cab = X.subtract(cab0, br); hueco = X.subtract(crece(arma, 5), br)
    lleno = im
    if n in DON: lleno = Image.alpha_composite(con(im, X.invert(hueco)), con(F[DON[n]], X.multiply(hueco, poly([CAB[DON[n]]]))))
    silueta = X.lighter(poly([CUERPO]), X.lighter(cab0, lib0) if n not in DON else lib0)
    if n.endswith('_arc'): silueta = poly([CUERPO])
    if n.endswith('_rey') and n != 'egi_rey': silueta = X.lighter(silueta, poly([[(64, 200), (92, 196), (92, 214), (66, 224)]]))   # capa detrás del pomo
    r = relleno(lleno, X.multiply(hueco, X.subtract(silueta, lleno.getchannel('A') if n in DON else Image.new('L', TAM, 0)))); lleno = Image.alpha_composite(con(lleno, X.invert(X.multiply(hueco, X.invert(poly([CAB[DON[n]]]))))) if n in DON else con(lleno, X.invert(hueco)), con(r, X.multiply(hueco, silueta)))
    pz = {}
    for k, p, mu in (('legL', PIE[0], (111, 202, 133, 224)), ('legR', PIE[1], (164, 200, 184, 218))):
        pz[k] = Image.alpha_composite(tocon(raza, im, mu, (120, 122, 128) if n == 'ing_rey' else None), con(im, X.subtract(poly([p]), X.lighter(arma, lib))))
    pies = poly(PIE)
    fuera = X.lighter(X.lighter(br, lib0), X.lighter(cab0, pies)); propio = con(lleno, X.invert(fuera))
    if not n.endswith('_rey'): propio = con(propio, X.invert(poly([[(52, 160), (106, 160), (109, 190), (114, 228), (52, 244)]])))   # restos junto al puño
    if n.endswith('_arc'): propio = con(propio, X.invert(poly([[(192, 120), (222, 100), (215, 160), (200, 165), (193, 160)], [(140, 226), (165, 226), (165, 242), (140, 242)]])))
    CAPA = {'rom_rey': [(90, 136), (113, 142), (113, 205), (76, 214), (60, 224), (58, 200), (74, 162)], 'bar_rey': [(80, 156), (113, 156), (113, 212), (74, 214), (66, 190), (70, 165)]}; CAPA['ing_rey'] = CAPA['rom_rey']   # tela bajo el brazo
    cu = poly([CUERPO] + ([CAPA[n]] if n in CAPA else [])); fondo = relleno(propio, X.subtract(cu, propio.getchannel('A').point(lambda v: 255 if v > 200 else 0)))
    b = con(fondo, cu); ImageDraw.Draw(b).line(CUERPO + CUERPO[:1], fill=(24, 18, 20, 255), width=3); pz['torso'] = Image.alpha_composite(b, propio); pz['head'] = con(lleno, cab)
    s = con(lleno, lib0)
    if n.endswith('_arc'): c = Image.new('RGBA', (TAM[0] * 4, TAM[1] * 4)); ImageDraw.Draw(c).line((888, 416, 602, 912), fill=(30, 22, 18, 255), width=5); s = Image.alpha_composite(c.resize(TAM, Image.LANCZOS), s)
    if LIB[n]: pz['armR'] = s
    pz['armL'] = con(im, br)
    pz['arma'] = con(im, arma) if n in ARM else con(F['rom_arc'], X.subtract(poly(FLE), puno))
    return pz
def montado(n, F, solo=False):
    im = F[n]; M = MON[n]; pz = {}; arma = poly(M['ar']); br = poly([M['br']]) if M['br'] else Image.new('L', TAM, 0); puno = poly([[(94, 138), (121, 138), (121, 167), (94, 167)]] if n != 'egi_cab' else [[(88, 143), (113, 143), (114, 167), (90, 167)]]); arma = X.subtract(arma, puno) if M['br'] else arma; br = X.subtract(br, arma); cab = poly([M['cab']]); col = (150, 86, 44)
    hueco = X.lighter(crece(arma, 5), crece(br)); fuera = (X.lighter(cab, arma) if n == 'bar_cab' else cab) if not solo else X.invert(poly([JIN])); patas = Image.new('L', TAM, 0); lleno = im
    if n != 'bar_cab':   # lo que tapaban el arma y el brazo
        cu = poly([[(104, 124), (172, 124), (174, 165), (190, 214), (118, 216), (96, 212), (92, 190), (97, 166), (112, 168)]] if n != 'egi_cab' else [[(96, 118), (143, 118), (147, 140), (130, 166), (92, 170), (100, 150)]])
        lleno = Image.alpha_composite(con(im, X.invert(hueco)), con(relleno(im, hueco), X.multiply(hueco, cu)))
    for k, (p, c) in M['p'].items():
        m = X.subtract(poly([p]), arma); patas = X.lighter(patas, m); pz['p' + k] = Image.alpha_composite(tocon('', im, (c[0] - 8, c[1] - 4, c[0] + 8, p[0][1] + 5), col), con(im, m))
    fuera = X.lighter(fuera, patas)
    if M['cola']: m = X.subtract(poly([M['cola']]), arma); pz['cola'] = con(im, m); fuera = X.lighter(fuera, X.subtract(m, poly([[(90, 160), (110, 160), (110, 180), (92, 180)]])))
    if 'rueda' in M:
        x, y, a, b = M['rueda']; m = Image.new('L', TAM, 0); ImageDraw.Draw(m).ellipse((x - a, y - b, x + a, y + b), fill=255); pz['rueda'] = con(im, m); fuera = X.lighter(fuera, m)
    pz['cuerpo'] = con(lleno, X.invert(fuera))
    if not solo: pz['head'] = con(im, X.subtract(cab, arma)); pz['arma'] = con(im, arma)
    if M['br'] and not solo: pz['armL'] = con(im, br)
    return pz
if __name__ == '__main__':
    N = [r + '_' + k for r in ('rom', 'egi', 'bar', 'ing') for k in ('lan', 'arc', 'rey', 'cab')]; F = {n: azul(limpia(n), n) for n in N}; R = {}; sal = sys.argv[1] if len(sys.argv) > 1 else None
    P = {n: montado(n, F) if n in MON else apie(n, F) for n in N}; P['caballo'] = montado('rom_cab', F, True)
    if sal: hoja = Image.new('RGB', (296 * 10, 294 * 17), (120, 160, 90))
    for i, (n, pz) in enumerate(P.items()):
        t = Image.new('RGBA', TAM); R[n] = {}
        for j, k in enumerate([k for k in ('ptd', 'pdd', 'ptz', 'pdz', 'cola', 'legR', 'legL', 'torso', 'cuerpo', 'rueda', 'armR', 'head', 'arma', 'armL') if k in pz]):
            q = pz[k]; motas(q, 40)
            if sal: t = Image.alpha_composite(t, q); hoja.paste(q, (296 * (j + 1), 294 * i), q)
            bb = q.getchannel('A').getbbox(); q = q.crop(bb).convert('RGBa'); q = q.resize((max(1, round(q.width * ESC)), max(1, round(q.height * ESC))), Image.LANCZOS).convert('RGBA'); f = io.BytesIO(); q.quantize(64, method=Image.Quantize.FASTOCTREE).save(f, 'PNG', optimize=True)
            R[n][k] = ['data:image/png;base64,' + base64.b64encode(f.getvalue()).decode(), bb[0] - X0, bb[1] - Y0, bb[2] - bb[0], bb[3] - bb[1]]
        if sal: hoja.paste(t, (0, 294 * i), t)
    if sal: hoja.save(f'{sal}/piezas_v3.png')
    json.dump(R, open(f'{D}/razas_v3.json', 'w'), separators=(',', ':')); print(os.path.getsize(f'{D}/razas_v3.json') // 1024, 'KB')
