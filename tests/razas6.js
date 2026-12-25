// Torneo de razas de la batalla real: cada raza contra las demás, mismo número de tropas, mismo carácter y cambiando de lado.
// SEEDS=1,2 [TROPA=40] [CFG='{"pw":[{"arr":0.5}]}'] node razas6.js   → % de victorias de la fila contra la columna
const fs=require('fs'),noop=()=>{},src=fs.readFileSync(process.env.HTML||__dirname+'/../web/index.html','utf8').split('<script>')[1].split('</script>')[0];
const mul=a=>()=>{a|=0;a=a+0x6D2B79F5|0;let t=Math.imul(a^a>>>15,1|a);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296;};
const cx=new Proxy({},{get:(t,k)=>/Gradient/.test(k)?()=>({addColorStop:noop}):t[k]!==undefined?t[k]:noop,set:(t,k,v)=>{t[k]=v;return true;}}),els={};
const el=()=>({addEventListener:noop,classList:{add:noop,remove:noop,toggle:noop},style:{},getContext:()=>cx,textContent:'',children:[],appendChild:noop});
global.document={getElementById:i=>els[i]||(els[i]=el()),addEventListener:noop,querySelectorAll:()=>[]};
global.window={innerWidth:390,innerHeight:780,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop};global.getComputedStyle=()=>({paddingTop:'0px'});
Math.random=mul(1);new Function('window','document','getComputedStyle',src)(window,document,getComputedStyle);
const g=window.__dbg,T=+(process.env.TROPA||40),W=[...Array(6)].map(()=>Array(6).fill(0)),N=[...Array(6)].map(()=>Array(6).fill(0));let dur=0,nd=0;
const mix=(a,b)=>{for(const k in b)if(b[k]&&typeof b[k]==='object'&&a[k])mix(a[k],b[k]);else if(b[k]!==null)a[k]=b[k];};
if(process.env.CFG)mix(g.R40,JSON.parse(process.env.CFG));
g.setMode(40);
function duelo(a,b,p,seed,lado){
  Math.random=mul(seed*7919+a*101+b*13+p*3+lado);g.start();g.clearObs();g.villages.length=0;if(g.strs)g.strs.length=0;g.setT(96);   // la tregua de los bots acaba entre los 50 y 95 s
  const A=6+a,B=12+b,Q=[[A,a,lado],[B,b,-lado]];
  for(let i=0;i<40;i++)if(i!==A&&i!==B)g.cmd[i].hp=-999;
  for(let i=g.units.length-1;i>=0;i--)if(g.units[i].team!==A&&g.units[i].team!==B||g.units[i].k===0)g.units.splice(i,1);
  for(const [q,z,l] of Q){const c=g.cmd[q];c.x=c.tx=3000+l*150;c.y=c.ty=2050;c.face=c.ff=l>0?Math.PI:0;g.pers4[q]=p;const m=g.R40.rz[z].m;for(let i=0;i<T;i++)g.mk(q,0,c.x+Math.random()*80-40,c.y+Math.random()*80-40,m[i%m.length]);}
  for(let i=0;i<40;i++)g.elim[i]=i!==A&&i!==B;
  while(g.t<146){g.setState('play');g.villages.length=0;if(g.strs)g.strs.length=0;g.update(1/20);if(g.cmd[A].hp<=0||g.cmd[B].hp<=0)break;}
  dur+=g.t-96;nd++;const va=g.cmd[A].hp<=0?-1:g.cnt[A]/T,vb=g.cmd[B].hp<=0?-1:g.cnt[B]/T;if(va>=0&&vb>=0&&Math.abs(va-vb)<.12)return .5;return va>vb?1:va<vb?0:.5;
}
for(const s of (process.env.SEEDS||'1').split(',').map(Number))for(let a=0;a<6;a++)for(let b=a+1;b<6;b++)for(const p of [0,s%2?2:3])for(const l of [1,-1]){const r=duelo(a,b,p,s,l);W[a][b]+=r;W[b][a]+=1-r;N[a][b]++;N[b][a]++;}
if(process.env.JSON)console.log(JSON.stringify({W,N}));
else{const n=g.R40.rz.map(z=>z.n);console.log('duración media',(dur/nd).toFixed(0),'s');for(let a=0;a<6;a++){const t=W[a].reduce((x,y)=>x+y),m=N[a].reduce((x,y)=>x+y);console.log(n[a].padEnd(10),W[a].map((w,b)=>a===b?'  — ':String(Math.round(100*w/N[a][b])).padStart(3)+' ').join(''),' total',Math.round(100*t/m)+'%');}}
