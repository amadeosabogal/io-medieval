const fs=require('fs');
const src=fs.readFileSync(__dirname+'/../web/index.html','utf8').split('<script>')[1].split('</script>')[0];
const N=+(process.env.N||8);
const noop=()=>{};
const ctxProxy=new Proxy({},{get:(t,k)=>{if(k==='createRadialGradient')return()=>({addColorStop:noop});return t[k]!==undefined?t[k]:noop;},set:(t,k,v)=>{t[k]=v;return true;}});
const el=()=>({addEventListener:noop,classList:{add:noop,remove:noop},style:{},getContext:()=>ctxProxy,setPointerCapture:noop,textContent:'',width:0,height:0});
const els={};
global.document={getElementById:(id)=>els[id]||(els[id]=el()),addEventListener:noop,querySelectorAll:()=>[]};
global.window={innerWidth:390,innerHeight:780,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop};global.window.__preset=process.env.PRESET;
global.getComputedStyle=()=>({paddingTop:'0px'});
new Function('window','document','getComputedStyle',src)(global.window,global.document,global.getComputedStyle);
const g=window.__dbg;
function bot(g){
  const p=g.player;let best=null,bd=1e9;
  for(const v of g.villages){if(v.owner>=0)continue;const d=Math.hypot(v.x-p.x,v.y-p.y);if(d<bd){bd=d;best=v;}}
  let tx,ty;
  if(best){ if(best.defCount>0&&g.cnt[0]>0&&bd<150){const a=Math.atan2(p.y-best.y,p.x-best.x);tx=best.x+Math.cos(a)*80;ty=best.y+Math.sin(a)*80;} else {tx=best.x;ty=best.y;} }
  else {let bo=null,bdd=1e9;for(let i=1;i<N;i++){const c=g.cmd[i];if(!c||c.hp<=0)continue;const d=Math.hypot(c.x-p.x,c.y-p.y);if(d<bdd){bdd=d;bo=c;}} tx=bo?bo.x:1200;ty=bo?bo.y:1200;}
  const dx=tx-p.x,dy=ty-p.y,d=Math.hypot(dx,dy);
  g.setInput(d>8?{x:dx/d,y:dy/d}:{x:0,y:0});
  if(g.t>3)g.useAbility(0);
}
function run(label,fn,opts={}){
  g.setMode(N);g.setStartMix(1);g.start();if(opts.max)g.setMax(opts.max);
  const dt=1/30;let n=0;const t0=Date.now();const log=[];let lastEl='';
  while(g.state==='play'&&g.t<400){
    fn(g);g.update(dt);g.render(dt);n++;
    const e=g.elim.join('');if(e!==lastEl){lastEl=e;log.push(g.t.toFixed(0)+'s:'+e);}
  }
  console.log(label,'| estado',g.state,'t=',g.t.toFixed(0),'| tropas',[...Array(N).keys()].map(i=>g.cnt[i]).join('/'),'| hp cmd',g.cmd.map(c=>c?c.hp.toFixed(0):'-').join('/'),'| aldeas',g.villages.map(v=>v.owner).join(','),'| elim',log.join(' '),'| ms/frame',((Date.now()-t0)/n).toFixed(2));
}
for(let i=0;i<3;i++)run(N+'P bot#'+i,bot);
run(N+'P idle',(g)=>g.setInput({x:0,y:0}));
g.setMode(N);g.start();g.setMax(100);g.stress();
let n=0;const t0=Date.now();
for(let i=0;i<600;i++){g.setInput({x:0,y:0});g.update(1/30);g.render(1/30);n++;}
console.log('estres '+N+'P x100 | tropas',[...Array(N).keys()].map(i=>g.cnt[i]).join('/'),'unid',g.units.length,'ms/frame',((Date.now()-t0)/n).toFixed(2),g.state);
