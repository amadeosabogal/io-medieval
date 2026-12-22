// comprueba tope de tropas, regresos, bandos y fin por equipos: node reglas.js   (M=4 o M=8 para correr los modos en paralelo)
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

const ok=(n,c,x='')=>{console.log((c?'OK   ':'FALLA')+' '+n,x);if(!c)process.exitCode=1;};
const dt=1/30,cnt=b=>g.units.filter(u=>u.k===0&&u.team===b&&u.hp>0).length;
g.setInput({x:0,y:0});
// 1. los regresos no pasan del tope ni quedan guardados
g.setMode(2);g.start();for(let i=0;i<150;i++)g.fallen[0].push(0);
g.update(dt);ok('en camino nunca pasa del tope',g.cnt[0]+g.coming(0)<=g.MAX,g.cnt[0]+'+'+g.coming(0));
g.update(dt);g.update(dt);ok('regresan solo hasta el tope',cnt(0)===g.MAX,cnt(0));ok('no se guardan sobrantes',g.fallen[0].length===0);
// 2. bandos
for(const m of (process.env.M||'4,8').split(',').map(Number)){
  let ff=0,max=0,ends=0,N=0;
  for(let k=0;k<4;k++){g.setMap(k);g.setMode(m,1);g.setStartMix(1);g.start();
    const A=[0,1,2,3,4,5,6,7].slice(0,m).filter(i=>g.ally(i,0));N=A.length;
    let ai=0;while(g.state==='play'&&g.t<460){if(g.player.hp>0&&g.t-ai>0.35){ai=g.t;g.aiOne(0);}const p=g.player,D=Math.hypot(p.tx-p.x,p.ty-p.y)||1;g.setInput({x:(p.tx-p.x)/D,y:(p.ty-p.y)/D});g.update(dt);g.render(dt);
      for(let b=0;b<m;b++)max=Math.max(max,cnt(b));
      for(const c of g.cmd)if(c&&c.lastBy!==undefined&&c.lastBy<8&&g.ally(c.lastBy,c.team))ff++;}
    const viv=[0,0];for(let b=0;b<m;b++)if(g.cmd[b].hp>0)viv[g.ally(b,0)?0:1]++;if(g.state==='over'&&Math.min(...viv)===0)ends++;console.log('   mapa',k,'t',g.t.toFixed(0),'vivos aliados/rivales',viv.join('/'));}
  ok(m+' en equipos: '+N+' aliados',N===m/2);ok('sin fuego amigo a comandantes',ff===0,ff);ok('nadie pasa del tope',max<=g.MAX,max);ok('termina al caer un bando entero',ends===4,ends+'/4');
}
