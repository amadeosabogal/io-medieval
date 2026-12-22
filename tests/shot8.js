// capturas del modo de 8 jugadores: node shot8.js [carpeta]  (genera h1 mapa entero, h2 inicio, h3 los 8 colores)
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
console.log('ok W',g.W,'árboles',g.trees.length,'aldeas',g.villages.length);
})();
