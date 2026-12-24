// capturas de Paso Nevado (20): node shot20.js [carpeta]
const fs=require('fs');const {createCanvas,Image}=require('canvas');global.Image=Image;
const out=process.argv[2]||'.',noop=()=>{},W=700,H=700;
const src=fs.readFileSync(__dirname+'/../web/index.html','utf8').split('<script>')[1].split('</script>')[0];
const cvs=createCanvas(W*2,H*2);cvs.addEventListener=noop;cvs.style={};
const els={c:cvs},el=()=>({addEventListener:noop,classList:{add:noop,remove:noop,toggle:noop},style:{},textContent:''});
global.document={getElementById:i=>els[i]||(els[i]=el()),createElement:()=>createCanvas(1,1),addEventListener:noop,querySelectorAll:()=>[]};
global.window={innerWidth:W,innerHeight:H,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop,localStorage:{getItem:()=>null,setItem:noop},__preset:'tensa'};
global.getComputedStyle=()=>({paddingTop:'0px'});
new Function('window','document','getComputedStyle',src)(window,document,getComputedStyle);
const g=window.__dbg,save=n=>fs.writeFileSync(out+'/'+n+'.png',cvs.toBuffer('image/png'));
const cam=(x,y,z)=>{g.cam.x=x;g.cam.y=y;g.cam.z=z;g.render(1/60);};
setTimeout(()=>{
  const at=(x,y,z,n)=>{for(let i=0;i<34;i++)cam(x,y,z);save(n);};
  g.setMode(20);g.setStartMix(1);g.start();g.setInput({x:0,y:0});g.freeze(true);
  at(2400,2400,W/4800,'v0');
  const c=(r,a)=>[2400+Math.cos(a*Math.PI/180)*r,2400+Math.sin(a*Math.PI/180)*r];
  at(...c(1420,45),.95,'v1');at(2400,2560,.75,'v2');at(...c(1900,18),.95,'v3');
  // tres ejércitos (humanos, elfos, ogros) de cerca
  const p=g.player;g.stress();
  [[0,0,-170,0],[1,1,0,1],[2,2,170,2]].forEach(([b,rz,dx,ck])=>{g.setRZ(b,rz);g.setCKT(b,0);const m=g.cmd[b],q=c(1420,0);m.x=q[0]+dx;m.y=q[1]-190;let i=0;g.units.forEach(u=>{if(u.team===b&&u.k===0){u.x=m.x-60+(i%5)*30;u.y=m.y+60+((i/5)|0)*30;u.face=0;i++;}});});
  const q=c(1420,0);at(q[0],q[1]-40,1.35,'v4');
  // escondidos en el bosque
  const w=g.woods[0];p.x=w.x;p.y=w.y;let i=0;g.units.forEach(u=>{if(u.team===0&&u.k===0){u.x=w.x-70+(i%8)*20;u.y=w.y-70+((i/8)|0)*20;i++;}});
  for(let k=0;k<20;k++)g.update(1/30);at(w.x,w.y,1.3,'v5');
  // pelea
  g.freeze(false);const e=g.cmd[1],X=q[0],Y=q[1]-170;g.units.forEach(u=>{if(u.team>1)return;const o=u.team?85:-85;u.x=X+o+(u.k?0:Math.random()*90-45);u.y=Y+(u.k?0:Math.random()*150-75);u.face=u.team?Math.PI:0;});
  for(let k=0;k<75;k++){p.hp=p.maxhp;e.hp=e.maxhp;e.ord=p.ord=2;g.setInput({x:0,y:0});g.update(1/30);cam(X,Y,1.6);}save('v6');console.log('ok',g.trees.length,'árboles',g.woods.map(w=>g.trees.filter(t=>Math.hypot(t.x-w.x,t.y-w.y)<w.R+20).length).join(' '));
},900);
