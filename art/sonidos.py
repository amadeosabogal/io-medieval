"""Recorta los sonidos CC0 elegidos y los junta en art/sonidos.json ({nombre:[wav en base64,...]}).
Uso: python3 art/sonidos.py CARPETA   (WAV mono de 22050 Hz hechos con afconvert -f WAVE -d LEI16@22050 -c 1)
Fuentes, todas CC0, de opengameart.org:
  esp1/esp2 = 20 Sword Sound Effects (StarNinjas) · rpg = 50 RPG sound effects (Kenney) · bat = Battle Sound Effects"""
import array, base64, io, json, os, sys, wave
SEL = {  # nombre: [(archivo, segundos máximos), ...]
 'choque': [('esp2_sword_clash.1', .40), ('esp2_sword_clash.2', .32), ('esp2_sword_clash.4', .32), ('esp2_sword_clash.5', .30), ('esp2_sword_clash.8', .30), ('esp2_sword_clash.10', .42)],
 'espada': [('esp1_sword.4', .32), ('esp1_sword.6', .30), ('esp1_sword.3', .34)],
 'lanza': [('rpg_knifeSlice', .34), ('rpg_knifeSlice2', .36)],
 'mazo': [('rpg_chop', .20), ('rpg_bookPlace1', .22), ('rpg_doorClose_4', .34)],
 'arco': [('bat_Bow', .25)],
 'aire': [('bat_swish_2', .20), ('bat_swish_4', .22)],
 'caida': [('rpg_dropLeather', .28), ('rpg_cloth1', .32)],
 'escudo': [('rpg_metalPot3', .60)],
 'golpe': [('rpg_doorClose_3', .60)],
 'monedas': [('rpg_handleCoins', .60)],
 'boton': [('rpg_metalLatch', .14)],
}
def corta(p, dur):
    w = wave.open(p); assert (w.getframerate(), w.getnchannels()) == (22050, 1); a = array.array('h', w.readframes(w.getnframes()))
    pk = max(map(abs, a)); i = next(k for k, v in enumerate(a) if abs(v) > pk * .05); a = a[max(0, i - 60):][:int(dur * 22050)]
    n = len(a); g = 29000 / max(map(abs, a)); f = min(n, 1800)
    b = array.array('h', (int(v * g * min(1, k / 40) * min(1, (n - k) / f)) for k, v in enumerate(a)))
    o = io.BytesIO(); q = wave.open(o, 'wb'); q.setnchannels(1); q.setsampwidth(2); q.setframerate(22050); q.writeframes(b.tobytes()); q.close()
    return base64.b64encode(o.getvalue()).decode()
if __name__ == '__main__':
    D = os.path.dirname(os.path.abspath(__file__)); r = {k: [corta(os.path.join(sys.argv[1], n + '.wav'), s) for n, s in v] for k, v in SEL.items()}
    json.dump(r, open(D + '/sonidos.json', 'w'), separators=(',', ':')); print(os.path.getsize(D + '/sonidos.json') // 1024, 'KB')
