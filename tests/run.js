const fs=require('fs');
const html=fs.readFileSync(__dirname+'/../web/index.html','utf8');
const src=html.split('<script>')[1].split('</script>')[0];
const noop=()=>{};
const ctxProxy=new Proxy({},{get:(t,k)=>{if(k==='createRadialGradient')return()=>({addColorStop:noop});return t[k]!==undefined?t[k]:noop;},set:(t,k,v)=>{t[k]=v;return true;}});
const el=()=>({addEventListener:noop,classList:{add:noop,remove:noop},style:{},getContext:()=>ctxProxy,setPointerCapture:noop,textContent:'',width:0,height:0});
const els={};
global.document={getElementById:(id)=>els[id]||(els[id]=el()),addEventListener:noop,querySelectorAll:()=>[]};
global.window={innerWidth:390,innerHeight:780,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop};global.window.__preset=process.env.PRESET;
global.getComputedStyle=()=>({paddingTop:'0px'});
global.requestAnimationFrame=noop;
new Function('window','document','getComputedStyle',src)(global.window,global.document,global.getComputedStyle);
const g=global.window.__dbg;
function run(label,botFn,secs,opts={}){
  g.start(); if(opts.max)g.setMax(opts.max); if(opts.rev!==undefined)g.setRev(opts.rev); if(opts.ck!==undefined)g.setCK(opts.ck);
  const dt=1/30; let n=0;
  const t0=Date.now();
  while(g.state==='play'&&g.t<secs){
    botFn(g); g.update(dt); g.render(dt); n++;
  }
  const v=g.villages.map(v=>v.owner).join(',');
  console.log(label,'| fin:',g.state,'t=',g.t.toFixed(1),'| tropas',g.cnt[0],g.cnt[1],'| aldeas',v,'| hpP',g.player.hp.toFixed(1),'hpE',g.enemy.hp.toFixed(1),'| ms/frame',((Date.now()-t0)/n).toFixed(2),'| unidades',g.units.length);
}
// bot: ir a aldea libre más cercana, si no al enemigo
function bot(g){
  const p=g.player;let best=null,bd=1e9;
  for(const v of g.villages){if(v.owner>=0)continue;const d=Math.hypot(v.x-p.x,v.y-p.y);if(d<bd){bd=d;best=v;}}
  let tx,ty;
  if(best){ if(best.defCount>0&&g.cnt[0]>0&&bd<150){const a=Math.atan2(p.y-best.y,p.x-best.x);tx=best.x+Math.cos(a)*80;ty=best.y+Math.sin(a)*80;} else {tx=best.x;ty=best.y;} }
  else {tx=g.enemy.x;ty=g.enemy.y;}
  const dx=tx-p.x,dy=ty-p.y,d=Math.hypot(dx,dy);
  g.setInput(d>8?{x:dx/d,y:dy/d}:{x:0,y:0});
}
for(let i=0;i<3;i++)run('bot#'+i,bot,300);
run('idle',(g)=>g.setInput({x:0,y:0}),300);
// estrés
g.start();g.setMax(100);g.stress();
const t0=Date.now();let n=0;
for(let i=0;i<600;i++){g.setInput({x:0,y:0});g.update(1/30);g.render(1/30);n++;}
console.log('estres100 | tropas',g.cnt[0],g.cnt[1],'unid',g.units.length,'ms/frame',((Date.now()-t0)/n).toFixed(2),'estado',g.state);
// pruebas de las nuevas funciones
function abBot(g){bot(g); if(g.t>3&&g.t-(g._lt||0)>0){g.useAbility(0);} }
for(const rev of [0,1,2]){
  for(const ck of [0,1,2]){
    run('rev'+rev+' ck'+ck,abBot,300,{rev:rev,ck:ck});
    console.log('   caídos J/E:',g.fallen[0].length,g.fallen[1].length,'AB cd',g.AB[0].cd.toFixed(1),'tipos J:',[0,1,2].map(st=>g.units.filter(u=>u.k===0&&u.team===0&&u.st===st).length).join('/'));
  }
}
