// 20 bots (N=40: batalla real) en Paso Nevado: cuándo pelean por primera vez, cuándo caen y cuántos quedan.  SEEDS=1,2 B='{"hp":100}' node bots20.js   (HTML=ruta prueba otra copia)
const fs=require('fs'),noop=()=>{};
const src=fs.readFileSync(process.env.HTML||__dirname+'/../web/index.html','utf8').split('<script>')[1].split('</script>')[0];
const mul=a=>()=>{a|=0;a=a+0x6D2B79F5|0;let t=Math.imul(a^a>>>15,1|a);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296;};
const NQ=+(process.env.N||20);
const med=a=>a.slice().sort((x,y)=>x-y)[a.length>>1];
for(const seed of (process.env.SEEDS||'1,2').split(',').map(Number)){
  Math.random=mul(seed);
  const cx=new Proxy({},{get:(t,k)=>/Gradient/.test(k)?()=>({addColorStop:noop}):t[k]!==undefined?t[k]:noop,set:(t,k,v)=>{t[k]=v;return true;}});
  const el=()=>({addEventListener:noop,classList:{add:noop,remove:noop,toggle:noop},style:{},getContext:()=>cx,textContent:''}),els={};
  global.document={getElementById:i=>els[i]||(els[i]=el()),addEventListener:noop,querySelectorAll:()=>[]};
  global.window={innerWidth:390,innerHeight:780,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop};global.getComputedStyle=()=>({paddingTop:'0px'});
  new Function('window','document','getComputedStyle',src)(window,document,getComputedStyle);
  const g=window.__dbg;if(process.env.B)Object.assign(g.B20,JSON.parse(process.env.B));g.setMode(NQ,+(process.env.TM||0));g.start();if(process.env.JUG==='roy')g.pers4[0]=3;if(g.setEasy)g.setEasy(+(process.env.EASY||0));let cayo=0,puesto=0;
  const first=Array(NQ).fill(0),dead=Array(NQ).fill(0),vivos={},trop={};let mu=0,ai=-1,stuck=0,nst=0,ms=0,n=0,seen=0;const px=Array(NQ).fill(0),py=Array(NQ).fill(0);
  while(g.t<300){
    if(g.t-ai>=.35){ai=g.t;if(g.player.hp>0)(process.env.JUG==='roy'?g.aiRoy:g.aiOne)(0);
      for(let b=0;b<NQ;b++){const c=g.cmd[b];if(c.hp<=0)continue;nst++;const d=Math.hypot(c.tx-c.x,c.ty-c.y);if(d>60&&Math.hypot(c.x-px[b],c.y-py[b])<4)stuck++;px[b]=c.x;py[b]=c.y;}}
    const p=g.player,dx=p.tx-p.x,dy=p.ty-p.y,d=Math.hypot(dx,dy);g.setInput(d>8?{x:dx/d,y:dy/d}:{x:0,y:0});
    const a=process.hrtime.bigint();if(g.state!=='play')g.setState('play');g.update(1/30);ms+=Number(process.hrtime.bigint()-a)/1e6;n++;
    mu=Math.max(mu,g.units.length);const alive=g.cmd.slice(0,NQ).filter(c=>c.hp>0).length;
    for(let b=0;b<NQ;b++){const c=g.cmd[b];if(c.hp<=0){if(!dead[b])dead[b]=g.t;continue;}
      if(!first[b]&&g.units.some(u=>u.team!==b&&u.team<NQ&&u.hp>0&&u.hurtT===g.t&&u.by&&u.by.team===b))first[b]=g.t;}
    for(const q of [60,90,120,150,180,210])if(!vivos[q]&&g.t>=q){vivos[q]=alive;trop[q]=med(g.cnt.slice(0,NQ).filter((_,b)=>g.cmd[b].hp>0));}
    if(!cayo&&g.player.hp<=0){cayo=g.t;const sv=new Set();for(let b=0;b<NQ;b++)if(g.cmd[b].hp>0)sv.add(g.SIDE?g.SIDE[b]:b);puesto=sv.size+(sv.has(0)?0:1);}
    if(alive<=1||(g.SIDE&&new Set(g.cmd.slice(0,NQ).map((c,b)=>c.hp>0?g.SIDE[b]:-1).filter(x=>x>=0)).size<=1))break;
  }
  const f=first.map(x=>x||999);
  console.log(JSON.stringify({b:process.env.B,seed,fin:+g.t.toFixed(0),primeraPelea:{min:+Math.min(...f).toFixed(0),mediana:+med(f).toFixed(0)},vivos,tropasMediana:trop,atascado:+(100*stuck/nst).toFixed(1)+'%',msUpd:+(ms/n).toFixed(2),maxUnid:mu,niveles:g.lvl&&Math.max(...g.lvl),flancos:g.flkN.join('/'),jugadorCae:+cayo.toFixed(0),puesto:cayo?puesto:1,ultimas:NQ>20?dead.map((d,i)=>[d||999,i]).sort((x,y)=>y[0]-x[0]).slice(0,5).map(x=>['Rom','Elf','Orc','Egi','Bar','Ing'][x[1]?x[1]%6:0]).join(' '):undefined}));
}
