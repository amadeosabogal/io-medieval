// render+update en escenario de batalla grande, un preset por proceso
const fs=require('fs');const {createCanvas,Image}=require('canvas');global.Image=Image;
const src=fs.readFileSync(__dirname+'/../web/index.html','utf8').split('<script>')[1].split('</script>')[0];
const noop=()=>{};
function mulberry(a){return function(){a|=0;a=a+0x6D2B79F5|0;var t=Math.imul(a^a>>>15,1|a);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296;};}
Math.random=mulberry(7);
const W=390,H=780,cvs=createCanvas(W*2,H*2);cvs.addEventListener=noop;cvs.setPointerCapture=noop;cvs.style={};
const els={c:cvs};const el=()=>({addEventListener:noop,classList:{add:noop,remove:noop,toggle:noop},style:{},textContent:''});
global.document={getElementById:(id)=>els[id]||(els[id]=el()),addEventListener:noop,querySelectorAll:()=>[]};
global.window={innerWidth:W,innerHeight:H,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop,localStorage:{getItem:()=>null,setItem:noop},__preset:process.env.PRESET};
global.getComputedStyle=()=>({paddingTop:'0px'});
new Function('window','document','getComputedStyle',src)(global.window,global.document,global.getComputedStyle);
const g=global.window.__dbg;
(async()=>{
await new Promise(r=>setTimeout(r,900));
g.setMode(2);g.setMax(100);g.start();g.stress();
g.setInput({x:0,y:0});
let tu=0,tr=0,n=0;const rt=[];
for(let i=0;i<360;i++){
  g.player.hp=g.player.maxhp;
  let a=process.hrtime.bigint();g.update(1/30);let b=process.hrtime.bigint();
  g.cam.x=g.player.x;g.cam.y=g.player.y;g.cam.z=1.1;
  let c=process.hrtime.bigint();g.render(1/30);let d=process.hrtime.bigint();
  if(i>30){tu+=Number(b-a)/1e6;const r=Number(d-c)/1e6;tr+=r;rt.push(r);n++;}
}
rt.sort((x,y)=>x-y);
console.log(JSON.stringify({preset:process.env.PRESET,units:g.units.length,msUpd:+(tu/n).toFixed(2),msRen:+(tr/n).toFixed(2),p95Ren:+rt[Math.floor(rt.length*0.95)].toFixed(2)}));
})();
