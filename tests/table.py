import json,statistics as st
for M in (2,4,8):
    print('== MODO',M,'jugadores')
    print('%-10s %5s %5s %5s %5s %5s %5s %6s %5s %6s'%('preset','dur','t60','p45','p120','p210','pico','ventaj','caps','msUpd'))
    for P in ('actual','tensa','antisnow','remontada'):
        d=json.load(open(f'b{M}_{P}.json'))['out']
        f=lambda k:[x[k] for x in d]
        m=lambda k:round(st.mean(f(k)),1)
        t60=[x for x in f('t60') if x>=0]
        print('%-10s %5.0f %5s %5.0f %5.0f %5.0f %5.0f %6.0f %5.1f %6.2f  %s durs=%s'%(P,m('dur'),(round(st.mean(t60)) if t60 else '-'),m('mine45'),m('mine120'),m('mine210'),m('peakAny'),m('peakLead'),m('caps'),m('msUpd'),'/'.join(x['fin'][0] for x in d),f('dur')))
