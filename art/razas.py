"""Corta elfos y ogros (raw/ogro_*.png, raw/elfo_*.png) en 6 piezas articuladas. Solo necesita Pillow.
Uso: python3 art/razas.py  ->  art/razas.json  {ch:{pieza:[png,x,y,w,h]}, m:{personaje:medidas}}"""
import base64, io, json, os
from PIL import Image, ImageChops, ImageDraw, ImageFilter
D = os.path.dirname(os.path.abspath(__file__)); H = 150
def mir(p): return [(1 - x, y) for x, y in reversed(p)]
# polígonos en fracciones de la figura recortada; hem = borde de la túnica bajo el corte; cab = agrandar cabeza; ancho = ensanchar
CH = {
 'ogro_soldado': dict(ancho=1, cab=1, cut=.665, split=.5, neck=(.5, .24),
  head=[(.35,-.01),(.65,-.01),(.66,.10),(.72,.09),(.70,.16),(.66,.20),(.655,.25),(.62,.28),(.5,.292),(.38,.28),(.345,.25),(.34,.20),(.30,.16),(.28,.09),(.34,.10)],
  armL=[(.235,.21),(.245,.30),(.25,.45),(.28,.49),(.325,.495),(.325,.58),(.28,.64),(.20,.64),(.13,.60),(-.02,.55),(-.02,.40),(.05,.30),(.13,.22)],
  hem=[(.2,.65),(.8,.65),(.79,.672),(.65,.688),(.5,.695),(.35,.688),(.21,.672)], core=(.25,.24,.75,.66),
  shL=(.17,.28), hipL=(.32,.68), hipR=(.68,.68), fistL=(.26,.57)),
 'ogro_arquero': dict(ancho=1, cab=1, cut=.68, split=.5, neck=(.5, .27),
  head=[(.46,-.01),(.62,.02),(.655,.12),(.72,.12),(.70,.19),(.725,.25),(.665,.295),(.64,.28),(.60,.305),(.5,.318),(.40,.30),(.345,.27),(.32,.255),(.265,.238),(.33,.19),(.275,.12),(.34,.12),(.36,.05)],
  armL=[(.20,.26),(.235,.30),(.25,.37),(.34,.355),(.39,.40),(.39,.49),(.33,.515),(.26,.51),(.22,.54),(.16,.58),(-.02,.55),(-.02,.40),(.07,.30)],
  armR=[(.765,.265),(.87,.28),(.88,.40),(1.02,.50),(1.02,.64),(.98,.75),(.80,.75),(.78,.65),(.795,.56),(.74,.50),(.735,.46),(.76,.38)],
  hem=[(.2,.67),(.8,.67),(.785,.688),(.62,.703),(.5,.714),(.38,.706),(.315,.675),(.29,.69),(.2,.69)], core=(.24,.28,.74,.67),
  shL=(.16,.32), shR=(.82,.32), hipL=(.33,.70), hipR=(.64,.70), fistL=(.32,.44), fistR=(.88,.69)),
 'elfo_soldado': dict(ancho=1.14, cab=1.28, cut=.625, split=.5, neck=(.5, .25),
  head=[(.14,-.01),(.86,-.01),(.86,.09),(.95,.13),(.80,.20),(.76,.25),(.64,.25),(.5,.262),(.36,.25),(.24,.25),(.20,.20),(.05,.13),(.14,.09)],
  armL=[(.20,.31),(.25,.36),(.29,.415),(.25,.42),(.22,.45),(.24,.49),(.35,.49),(.36,.54),(.29,.565),(.18,.545),(-.02,.46),(-.02,.41),(.10,.35)],
  hem=[(.17,.6),(.83,.6),(.83,.632),(.53,.657),(.47,.657),(.17,.632)], core=(.28,.30,.72,.61),
  shL=(.21,.34), hipL=(.33,.64), hipR=(.67,.64), fistL=(.28,.525)),
 'elfo_arquero': dict(ancho=1.14, cab=1.28, cut=.58, split=.5, neck=(.5, .24),
  head=[(.25,-.01),(.70,-.01),(.72,.10),(.83,.10),(.72,.18),(.71,.26),(.66,.257),(.62,.235),(.5,.237),(.42,.245),(.38,.257),(.25,.235),(.28,.18),(.15,.10),(.25,.10)],
  armL=[(.13,.36),(.25,.355),(.28,.31),(.33,.28),(.42,.29),(.42,.34),(.33,.37),(.31,.42),(.25,.45),(.08,.46),(.08,.40)],
  armR=[(.77,.35),(.80,.37),(.86,.42),(.93,.53),(.93,.62),(.79,.62),(.79,.555),(.70,.46),(.69,.42),(.72,.36)],
  hem=[(.2,.55),(.79,.55),(.78,.592),(.63,.612),(.48,.63),(.47,.60),(.40,.614),(.22,.59)], core=(.30,.26,.70,.58),
  shL=(.24,.33), shR=(.73,.34), hipL=(.36,.60), hipR=(.62,.60), fistL=(.36,.32), fistR=(.855,.59)),
}
def figura(n):
    im = Image.open(f'{D}/raw/{n}.png').convert('RGBA')
    al = im.getchannel('A').point(lambda v: 0 if v < 60 else v)          # el fondo trae motas casi transparentes
    b = al.point(lambda v: 255 if v else 0); ImageDraw.floodfill(b, (512, 500), 128)
    im.putalpha(ImageChops.multiply(al, b.point(lambda v: 255 if v == 128 else 0)))
    return im.crop(im.getchannel('A').getbbox())
def cortar(n):
    c = CH[n]; im = figura(n); w, h = im.size; al = im.getchannel('A'); X = ImageChops
    c.setdefault('armR', mir(c['armL']))
    for k in ('sh', 'fist'): c.setdefault(k + 'R', (1 - c[k + 'L'][0], c[k + 'L'][1]))
    def poly(p):
        m = Image.new('L', (w, h), 0); ImageDraw.Draw(m).polygon([(x * w, y * h) for x, y in p], fill=255); return m
    def rect(x0, y0, x1, y1): return poly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)])
    head = poly(c['head']); L = X.subtract(poly(c['armL']), head); R = X.subtract(X.subtract(poly(c['armR']), head), L)
    lib = X.invert(X.lighter(head, X.lighter(L, R)))
    hem = poly(c['hem']); bajo = X.multiply(X.subtract(rect(-.1, c['cut'], 1.1, 1.1), hem), lib)
    tor = X.multiply(X.invert(bajo), lib)
    # las piernas suben un poco por debajo de la túnica para que no se vea el corte al andar
    piel = im.copy(); pier = {}
    for lado, x0, x1 in (('legL', -.1, c['split']), ('legR', c['split'], 1.1)): pier[lado] = X.multiply(bajo, rect(x0, 0, x1, 1.1))
    # rellenar el torso donde lo tapaban puños y barbilla
    base = Image.new('RGBA', (w, h)); base.paste(im, (0, 0), X.multiply(al, tor))
    nuc = X.multiply(X.multiply(rect(*c['core']), al), X.invert(tor)).filter(ImageFilter.MaxFilter(15))
    nuc = X.multiply(X.multiply(nuc, rect(*c['core'])), al); limpio = Image.composite(Image.new('RGBA', (w, h)), base, nuc)
    rel = limpio.convert('RGBa')
    for r in (60, 30, 14, 6):
        q = limpio.convert('RGBa').filter(ImageFilter.GaussianBlur(r)).convert('RGBA'); q.putalpha(q.getchannel('A').point(lambda v: 255 if v > 3 else 0))
        rel = q if r == 60 else Image.alpha_composite(rel, q)
    rel.putalpha(X.multiply(rel.getchannel('A'), nuc)); torso = Image.alpha_composite(rel, limpio)
    piezas = {'torso': torso}
    for k, m in (('head', head), ('armL', L), ('armR', R), ('legL', pier['legL']), ('legR', pier['legR'])):
        q = im.copy(); q.putalpha(X.multiply(al, m)); piezas[k] = q
    s = H / h; W = round(w * s * c['ancho']); sx = W / w; out = {}
    for k, q in piezas.items():
        bb = q.getchannel('A').getbbox(); q = q.crop(bb); e = c['cab'] if k == 'head' else 1
        ex = sx * (1 + (e - 1) * .9); ey = s * e; nx, ny = (c['neck'][0] * w, c['neck'][1] * h)
        x = nx * sx + (bb[0] - nx) * ex; y = ny * s + (bb[1] - ny) * ey
        q = q.convert('RGBa').resize((max(1, round(q.width * ex)), max(1, round(q.height * ey))), Image.LANCZOS).convert('RGBA')
        f = io.BytesIO(); q.quantize(96, method=Image.Quantize.FASTOCTREE).save(f, 'PNG', optimize=True)
        out[k] = ['data:image/png;base64,' + base64.b64encode(f.getvalue()).decode(), round(x, 1), round(y, 1), q.width, q.height]
    m = {'W': W, 'H': H}
    for k in ('shL', 'shR', 'hipL', 'hipR', 'neck', 'fistL', 'fistR'): m[k] = [round(c[k][0] * W, 1), round(c[k][1] * H, 1)]
    return out, m
# armas propias (raw/armas_razas.png): x inicial y final de cada una en la hoja; t = lleva color de equipo
ARMAS = {'mazo': (14, 197, 0, 130), 'lanza_ogro': (256, 340, 1, 190), 'arco_ogro': (397, 561, 0, 130), 'escudo_ogro': (592, 932, 1, 60),
         'espada_elfo': (959, 1073, 0, 120), 'arco_elfo': (1132, 1278, 0, 130), 'escudo_elfo': (1325, 1532, 1, 84)}
def arma(n):
    x0, x1, t, h = ARMAS[n]; im = Image.open(f'{D}/raw/armas_razas.png').crop((x0, 0, x1, 864))
    im.putalpha(im.getchannel('A').point(lambda v: 0 if v < 60 else v)); im = im.crop(im.getchannel('A').point(lambda v: 255 if v > 90 else 0).getbbox())
    w = round(im.width * h / im.height); im = im.convert('RGBa').resize((w, h), Image.LANCZOS).convert('RGBA')
    f = io.BytesIO(); im.quantize(96, method=Image.Quantize.FASTOCTREE).save(f, 'PNG', optimize=True)
    return ['data:image/png;base64,' + base64.b64encode(f.getvalue()).decode(), w, h, t]
if __name__ == '__main__':
    r = {'ch': {}, 'm': {}, 'w': {n: arma(n) for n in ARMAS}}
    for n in CH: r['ch'][n], r['m'][n] = cortar(n)
    json.dump(r, open(f'{D}/razas.json', 'w'), separators=(',', ':')); print(os.path.getsize(f'{D}/razas.json') // 1024, 'KB')
