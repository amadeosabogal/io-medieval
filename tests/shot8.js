// capturas del modo de 8 jugadores: node shot8.js [carpeta]  (genera h1 mapa entero, h2 inicio, h3 los 8 colores, h4 soldados contra cada tipo de árbol)
const fs=require('fs');const {createCanvas,Image}=require('canvas');global.Image=Image;
const out=process.argv[2]||'.';
const src=fs.readFileSync(__dirname+'/../web/index.html','utf8').split('<script>')[1].split('</script>')[0];
const noop=()=>{},W=390,H=780;
const cvs=createCanvas(W*2,H*2);cvs.addEventListener=noop;cvs.setPointerCapture=noop;cvs.style={};
const els={c:cvs};const el=()=>({addEventListener:noop,classList:{add:noop,remove:noop,toggle:noop},style:{},textContent:''});
global.document={getElementById:(id)=>els[id]||(els[id]=el()),createElement:()=>createCanvas(1,1),addEventListener:noop,querySelectorAll:()=>[]};
global.window={innerWidth:W,innerHeight:H,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop,localStorage:{getItem:()=>null,setItem:noop},__preset:process.env.PRESET||'tensa'};
global.getComputedStyle=()=>({paddingTop:'0px'});
new Function('window','document','getComputedStyle',src)(global.window,global.document,global.getComputedStyle);
const g=global.window.__dbg;
const snap=(n,x,y,z)=>{g.cam.x=x;g.cam.y=y;g.cam.z=z;g.render(1/30);fs.writeFileSync(out+'/'+n+'.png',cvs.toBuffer('image/png'));};
(async()=>{
await new Promise(r=>setTimeout(r,900));
g.setMode(8);g.setStartMix(1);g.start();g.setInput({x:0,y:0});
snap('h1',g.W/2,g.W/2,W/g.W);
for(let i=0;i<60;i++)g.update(1/30);
snap('h2',g.player.x,g.player.y,1.0);
// los 8 comandantes con su tropa, en dos filas
g.units.forEach(u=>{if(u.team>7||u.k>1)return;const c=u.team,x=g.W/2-100+(c%2)*200,y=g.W/2+500+(c>>1)*130;if(u.k===1){u.x=x;u.y=y;}else{u.x=x-50+(u.slot%6)*20;u.y=y+42;}u.face=0;u._lx=undefined;});
snap('h3',g.W/2,g.W/2+710,0.95);
// soldados empujando contra un árbol de cada tipo desde todos lados
g.start();g.setMode(8);
const kinds=[];g.trees.forEach(t=>{const w=t.s<0.30?0:t.s<0.55?1:t.s<0.70?2:t.s<0.85?3:t.s<0.95?4:5;if(!kinds[w])kinds[w]=t;});
const {createCanvas:cc}=require('canvas'),sheet=cc(1170,780),sx=sheet.getContext('2d');
kinds.forEach((t,k)=>{g.start();const p=g.player;for(let f=0;f<90;f++){let n=0;p.x=t.x;p.y=t.y+60;g.units.forEach(u=>{if(u.team!==0||u.k!==0){return;}const a=n++*Math.PI/3;if(f===0){u.x=t.x+Math.cos(a)*110;u.y=t.y-35+Math.sin(a)*110;}else{const D=Math.hypot(t.x-u.x,t.y-35-u.y);u.x+=(t.x-u.x)/D*4;u.y+=(t.y-35-u.y)/D*4;}});g.update(1/60);}
g.cam.x=t.x;g.cam.y=t.y-30;g.cam.z=1.9;g.render(1/30);sx.drawImage(cvs,0,390,780,780,(k%3)*390,(k/3|0)*390,390,390);});
fs.writeFileSync(out+'/h4.png',sheet.toBuffer('image/png'));
console.log('ok W',g.W,'árboles',g.trees.length,'aldeas',g.villages.length);
})();
