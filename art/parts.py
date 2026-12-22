import numpy as np, json, os, cv2
from PIL import Image, ImageDraw

# polígonos en fracciones (x,y) de la imagen recortada
def mir(poly): return [(1-x,y) for x,y in reversed(poly)]
CH = {
 'soldado': dict(H=150,
   head=[(.17,0),(.83,0),(.83,.25),(.73,.285),(.69,.36),(.5,.385),(.31,.36),(.27,.285),(.17,.25)],
   armL=[(.10,.30),(.27,.285),(.30,.38),(.31,.47),(.36,.52),(.36,.64),(.22,.64),(.13,.585),(.02,.57),(-.02,.45),(.04,.38)],
   armR=None, cut=.735, split=.5, core=(.24,.30,.76,.72), extra=[],
   shL=(.20,.33), shR=(.80,.33), hipL=(.36,.70), hipR=(.64,.70), neck=(.5,.30), fistL=(.27,.57), fistR=(.73,.57)),
 'rey': dict(H=170,
   head=[(.28,0),(.72,0),(.74,.12),(.76,.25),(.68,.28),(.66,.37),(.5,.40),(.34,.37),(.32,.28),(.24,.25),(.26,.12)],
   armL=[(.20,.28),(.29,.30),(.30,.46),(.40,.48),(.41,.61),(.28,.62),(.22,.60),(.06,.60),(-.02,.52),(-.02,.42),(.04,.34),(.12,.29)],
   armR=None, cut=.775, split=.5, core=(.28,.30,.72,.76), extra=[[(.30,.74),(.70,.74),(.5,.84)]], legx=(.20,.80),
   shL=(.20,.32), shR=(.80,.32), hipL=(.36,.76), hipR=(.64,.76), neck=(.5,.30), fistL=(.34,.54), fistR=(.66,.54)),
 'escudero': dict(H=170,
   head=[(.2,0),(.68,0),(.70,.2),(.68,.27),(.62,.31),(.60,.38),(.5,.40),(.40,.38),(.35,.31),(.30,.27),(.2,.26)],
   armL=[(.08,.38),(.15,.28),(.30,.28),(.31,.40),(.28,.52),(.24,.58),(.22,.70),(.08,.72),(-.02,.66),(-.02,.52),(.03,.44)],
   armR=[(.62,.28),(.80,.29),(.88,.38),(.94,.40),(1.02,.46),(1.02,.62),(.90,.60),(.78,.56),(.70,.52),(.66,.44),(.60,.38)],
   cut=.755, split=.5, core=(.28,.30,.70,.74), extra=[[(.27,.74),(.74,.74),(.70,.82),(.5,.83),(.30,.82)]],
   shL=(.22,.32), shR=(.72,.33), hipL=(.32,.75), hipR=(.68,.75), neck=(.48,.30), fistL=(.12,.66), fistR=(.82,.50)),
 'arquero': dict(H=150,
   head=[(.20,0),(.4,0),(.62,.03),(.82,.15),(.86,.25),(.80,.31),(.70,.33),(.62,.36),(.5,.37),(.38,.36),(.30,.32),(.26,.26),(.24,.16),(.20,.06)],
   armL=[(.10,.32),(.25,.32),(.30,.36),(.42,.37),(.44,.46),(.34,.48),(.26,.48),(.22,.52),(.02,.53),(-.02,.46),(-.02,.38),(.05,.34)],
   armR=[(.70,.31),(.86,.33),(.96,.38),(1.02,.44),(1.02,.54),(.97,.56),(.95,.62),(.78,.62),(.74,.54),(.70,.44),(.68,.36)],
   cut=.665, split=.5, core=(.26,.33,.72,.66), extra=[],
   shL=(.22,.34), shR=(.76,.34), hipL=(.38,.64), hipR=(.62,.64), neck=(.5,.34), fistL=(.35,.42), fistR=(.84,.56)),
 'sanadora': dict(H=150,
   head=[(.07,0),(.72,0),(.77,.12),(.77,.26),(.70,.30),(.55,.31),(.45,.31),(.32,.30),(.2,.30),(.10,.24),(.05,.12)],
   armL=[(.05,.34),(.25,.33),(.30,.40),(.28,.46),(.22,.50),(.18,.62),(-.02,.64),(-.02,.45)],
   armR=[(.62,.33),(.76,.34),(.88,.45),(.96,.52),(1.02,.56),(1.02,.62),(.90,.62),(.80,.64),(.70,.62),(.68,.50),(.62,.40)],
   cut=.885, split=.42, core=(.25,.30,.62,.62), extra=[],
   shL=(.22,.36), shR=(.70,.36), hipL=(.26,.88), hipR=(.54,.88), neck=(.40,.30), fistL=(.20,.43), fistR=(.92,.57)),
}
for c in CH.values():
    if c.get('armR') is None: c['armR']=mir(c['armL'])

def mask_poly(size, polys, ss=1):
    W,H=size; m=Image.new('L',(W,H),0); d=ImageDraw.Draw(m)
    for p in polys: d.polygon([(x*W,y*H) for x,y in p],fill=255)
    return np.array(m)>0

def split_char(name, src, outdir, recolor=None, H=None):
    c=CH[name]; H=H or c['H']
    im=Image.open(src).convert('RGBA'); W=round(im.width*H/im.height); im=im.resize((W,H),Image.LANCZOS)
    if recolor: im=recolor(im)
    a=np.array(im); al=a[...,3]>10
    size=(W,H)
    mh=mask_poly(size,[c['head']]); mL=mask_poly(size,[c['armL']]); mR=mask_poly(size,[c['armR']])
    ys=np.arange(H)[:,None]*np.ones((1,W)); xs=np.ones((H,1))*np.arange(W)[None,:]
    cutpx=c['cut']*H; ov=0.025*H
    lx=c.get('legx',(0,1)); legzone=(ys>cutpx)&(xs>=lx[0]*W)&(xs<=lx[1]*W)
    extra=mask_poly(size,c['extra']) if c['extra'] else np.zeros_like(al)
    legzone &= ~extra
    legs_all=al&legzone&~mh&~mL&~mR
    legL=legs_all&(xs<c['split']*W); legR=legs_all&(xs>=c['split']*W)
    # solape bajo el torso
    ovz=(ys>cutpx-ov)&(ys<=cutpx)&(xs>=lx[0]*W)&(xs<=lx[1]*W)
    legL|=al&ovz&(xs<c['split']*W)&~mh&~mL&~mR; legR|=al&ovz&(xs>=c['split']*W)&~mh&~mL&~mR
    head=al&mh; armL=al&mL&~mh; armR=al&mR&~mh&~mL
    torso=al&~head&~armL&~armR&~(legzone&~extra)
    # relleno del torso donde estaban brazos/cabeza
    x0,y0,x1,y1=c['core']; core=mask_poly(size,[[(x0,y0),(x1,y0),(x1,y1),(x0,y1)]])
    hole=(head|armL|armR)&core&~torso
    # solo rellenar lo que quede tapado dentro del torso: dilatar un poco
    rgb=a[...,:3].copy(); bg=np.zeros((H,W),np.uint8)
    tor_rgb=rgb.copy(); tor_rgb[~torso]=0
    hole=cv2.dilate(hole.astype(np.uint8),np.ones((7,7),np.uint8))>0; hole&=core&al
    torso=torso&~hole
    tor_rgb[hole]=0
    inp=cv2.inpaint(cv2.cvtColor(tor_rgb,cv2.COLOR_RGB2BGR),(hole.astype(np.uint8)*255),5,cv2.INPAINT_TELEA)
    inp=cv2.cvtColor(inp,cv2.COLOR_BGR2RGB)
    tor_rgb=np.where(hole[...,None],inp,tor_rgb); torso=torso|hole
    parts={'legL':legL,'legR':legR,'torso':torso,'head':head,'armL':armL,'armR':armR}
    meta={'W':W,'H':H,'parts':{}}
    os.makedirs(outdir,exist_ok=True)
    for pn,m in parts.items():
        src_rgb=tor_rgb if pn=='torso' else rgb
        out=np.dstack([src_rgb,(m*255).astype(np.uint8)])
        img=Image.fromarray(out,'RGBA'); bb=img.getchannel('A').getbbox()
        if not bb: continue
        img=img.crop(bb); img.save(f'{outdir}/{name}_{pn}.png')
        meta['parts'][pn]=[bb[0],bb[1],img.width,img.height]
    for k in ('shL','shR','hipL','hipR','neck','fistL','fistR'):
        meta[k]=[c[k][0]*W,c[k][1]*H]
    return meta

if __name__=='__main__':
    allm={}
    for n in CH:
        allm[n]=split_char(n,f'cut/{n}.png','parts/azul')
    json.dump(allm,open('parts/meta.json','w'))
    print({n:(m['W'],m['H']) for n,m in allm.items()})
