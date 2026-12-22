// ¿la tropa propia frena al comandante? % de la velocidad ideal al ir y volver entre 70 soldados: node paso.js
const fs=require('fs');
const src=fs.readFileSync(__dirname+'/../web/index.html','utf8').split('<script>')[1].split('</script>')[0];
const noop=()=>{};
const ctxProxy=new Proxy({},{get:(t,k)=>{if(k==='createRadialGradient')return()=>({addColorStop:noop});return t[k]!==undefined?t[k]:noop;},set:(t,k,v)=>{t[k]=v;return true;}});
const el=()=>({addEventListener:noop,classList:{add:noop,remove:noop},style:{},getContext:()=>ctxProxy,setPointerCapture:noop,textContent:'',width:0,height:0});
const els={};
global.document={getElementById:(id)=>els[id]||(els[id]=el()),addEventListener:noop,querySelectorAll:()=>[]};
global.window={innerWidth:390,innerHeight:780,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop};global.window.__preset=process.env.PRESET;
global.getComputedStyle=()=>({paddingTop:'0px'});
new Function('window','document','getComputedStyle',src)(global.window,global.document,global.getComputedStyle);
const g=window.__dbg;

for(const ia of [0,1]){g.setMode(2);g.CFG.ia=ia;g.start();
  const p=g.player,dt=1/30;g.fallen[0].length=0;for(let i=0;i<68;i++)g.fallen[0].push(i%4===3?1:i%4===2?2:0);
  g.setInput({x:0,y:0});for(let i=0;i<150;i++){g.cmd[1].x=g.cmd[1].tx=60;g.cmd[1].y=g.cmd[1].ty=60;g.update(dt);}
  let real=0,ideal=0,peor=1e9,win=[];const N=30*24;
  for(let i=0;i<N;i++){const a=[0,Math.PI,Math.PI/2,-Math.PI/2][(i/45|0)%4];g.setInput({x:Math.cos(a),y:Math.sin(a)});const x=p.x,y=p.y;g.cmd[1].x=g.cmd[1].tx=60;g.cmd[1].y=g.cmd[1].ty=60;g.update(dt);
    const d=(p.x-x)*Math.cos(a)+(p.y-y)*Math.sin(a);real+=d;ideal+=140*dt;win.push(d);if(win.length>10)win.shift();if(win.length===10)peor=Math.min(peor,win.reduce((s,v)=>s+v,0)/(1400*dt));}
  console.log(ia?'ahora':'antes','tropa',g.cnt[0],'velocidad media',(100*real/ideal).toFixed(0)+'%','peor tercio de segundo',(100*peor).toFixed(0)+'%');}
