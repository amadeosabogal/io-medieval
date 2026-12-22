// uso: PRESET=tensa MODE=2|4|8 node bench.js   (TM=1 equipos, MAP=0-3 mapa, SEEDS=101,202 elige semillas; CFG='{"hp":150}' prueba valores sin tocar el juego)
const fs=require('fs');const {createCanvas,Image}=require('canvas');global.Image=Image;
const src=fs.readFileSync(process.env.HTML||__dirname+'/../web/index.html','utf8').split('<script>')[1].split('</script>')[0];
const noop=()=>{};
function mulberry(a){return function(){a|=0;a=a+0x6D2B79F5|0;var t=Math.imul(a^a>>>15,1|a);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296;};}
function boot(preset){
  const W=390,H=780,cvs=createCanvas(W*2,H*2);cvs.addEventListener=noop;cvs.setPointerCapture=noop;cvs.style={};
  const els={c:cvs};const el=()=>({addEventListener:noop,classList:{add:noop,remove:noop,toggle:noop},style:{},textContent:''});
  global.document={getElementById:(id)=>els[id]||(els[id]=el()),addEventListener:noop,querySelectorAll:()=>[]};
  global.window={innerWidth:W,innerHeight:H,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop,localStorage:{getItem:()=>null,setItem:noop},__preset:preset};
  global.getComputedStyle=()=>({paddingTop:'0px'});
  new Function('window','document','getComputedStyle',src)(global.window,global.document,global.getComputedStyle);
  return global.window.__dbg;
}
let _ai=0;
function bot(g){
  const p=g.player;
  if(g.t-_ai>=0.35){_ai=g.t;g.aiOne(0);}
  const dx=p.tx-p.x,dy=p.ty-p.y,d=Math.hypot(dx,dy);
  g.setInput(d>8?{x:dx/d,y:dy/d}:{x:0,y:0});
  if(g.t>3&&g.AB[0].cd<=0&&g.cnt[0]>=3)g.useAbility(0);
}
const preset=process.env.PRESET||'actual',mode=+(process.env.MODE||2);
const out=[];
const seeds=(process.env.SEEDS||'101,202,303').split(',').map(Number);
for(const seed of seeds){
  Math.random=mulberry(seed);
  _ai=-1;const g=boot(preset);
  if(process.env.CFG)Object.assign(g.CFG,JSON.parse(process.env.CFG));g.setMode(mode,+(process.env.TM||0));if(process.env.MAP)g.setMap(+process.env.MAP);g.start();
  const dt=1/30;let tCap=-1,n=0,tu=0,tr=0,nr=0,peakLead=0,peakMine=0,peakAny=0,sumMine=0,fr=0,t1=0,t2=0,t3=0;
  const cvsKey=null;
  const tick=[];
  while(g.state==='play'&&g.t<600){
    bot(g);
    let a=process.hrtime.bigint();g.update(dt);let b=process.hrtime.bigint();tu+=Number(b-a)/1e6;
    if(process.env.RENDER==='1'&&n%12===0){a=process.hrtime.bigint();g.cam.x=g.player.x;g.cam.y=g.player.y;g.render(dt);b=process.hrtime.bigint();tr+=Number(b-a)/1e6;nr++;}
    n++;
    const c=g.cnt.slice(0,mode).sort((x,y)=>y-x);
    peakLead=Math.max(peakLead,c[0]-c[1]);if(tCap<0&&c[0]>=60)tCap=+g.t.toFixed(0);peakAny=Math.max(peakAny,c[0]);peakMine=Math.max(peakMine,g.cnt[0]);sumMine+=g.cnt[0];
    if(Math.abs(g.t-45)<dt/2)t1=g.cnt[0];if(Math.abs(g.t-120)<dt/2)t2=g.cnt[0];if(Math.abs(g.t-210)<dt/2)t3=g.cnt[0];
  }
  out.push({seed,fin:g.state==='over'?(g.player.hp>0?'GANA':'PIERDE'):'tiempo',dur:+g.t.toFixed(0),t60:tCap,mine45:t1,mine120:t2,mine210:t3,peakMine,peakAny,peakLead,avgMine:+(sumMine/n).toFixed(1),caps:g.stats.caps,msUpd:+(tu/n).toFixed(3),msRen:nr?+(tr/nr).toFixed(2):0,units:g.units.length});
}
console.log(JSON.stringify({preset,mode,out}));
