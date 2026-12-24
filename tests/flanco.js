// comprueba las órdenes y el flanqueo: node flanco.js
const fs=require('fs');const {createCanvas}=require('canvas');const noop=()=>{};
const src=fs.readFileSync(process.env.HTML||__dirname+'/../web/index.html','utf8').split('<script>')[1].split('</script>')[0];
function boot(seed){
  let a=seed;Math.random=()=>{a|=0;a=a+0x6D2B79F5|0;let t=Math.imul(a^a>>>15,1|a);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296;};
  const cvs=createCanvas(780,1560);cvs.addEventListener=noop;cvs.style={};const els={c:cvs},el=()=>({addEventListener:noop,classList:{add:noop,remove:noop,toggle:noop},style:{},textContent:''});
  global.document={getElementById:i=>els[i]||(els[i]=el()),addEventListener:noop,querySelectorAll:()=>[]};
  global.window={innerWidth:390,innerHeight:780,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop,localStorage:{getItem:()=>null,setItem:noop},__preset:'tensa'};
  global.getComputedStyle=()=>({paddingTop:'0px'});new Function('window','document','getComputedStyle',src)(window,document,getComputedStyle);return window.__dbg;
}
const ok=(c,m,x)=>console.log((c?'OK    ':'FALLA ')+m+' '+(x===undefined?'':x));
// campo despejado: dos ejércitos de n espadas; los defensores miran a la derecha (0 rad)
function campo(seed,n,ang,dist){
  const g=boot(seed);g.setMode(2);g.start();g.trees.length=0;const Y=g.W/2+0,X=g.W*0.24;g.clearObs();g.CASTLES.length=0;
  const e=g.cmd[1],p=g.player;g.units.length=0;g.units.push(p,e);p.maxhp=p.hp=e.maxhp=e.hp=1e5;p.dmg=e.dmg=0;
  e.x=X;e.y=Y;e.face=e.ff=0;e.tx=e.x;e.ty=e.y;p.x=X+Math.cos(ang)*dist;p.y=Y+Math.sin(ang)*dist;p.face=p.ff=ang+Math.PI;
  for(let i=0;i<n;i++){const s=g.mk(1,0,X+((i/6|0)-(n/6-1)/2)*15,Y+(i%6)*15-37,0);s.face=0;const q=g.mk(0,0,p.x-Math.cos(ang)*(30+(i/6|0)*15)-Math.sin(ang)*((i%6)*15-37),p.y-Math.sin(ang)*(30+(i/6|0)*15)+Math.cos(ang)*((i%6)*15-37),0);q.face=ang+Math.PI;}
  g.villages.length=0;g.freeze(true);g.setRev(2);return g;
}
const T=(g,t)=>g.units.filter(u=>u.team===t&&u.k===0&&u.hp>0);
{ // 1 seguir: pasa al lado del enemigo sin perseguirlo
  const g=campo(1,18,0,240);g.setRZ(0,0);g.cmd[1].ord=0;g.player.ord=0;let lej=0;g.setInput({x:0,y:1});
  for(let i=0;i<60;i++){g.update(1/30);T(g,0).forEach(u=>lej=Math.max(lej,Math.hypot(u.x-g.player.x,u.y-g.player.y)));}
  ok(T(g,0).every(u=>!u.tg)&&lej<190,'siguiendo nadie persigue; distancia máxima al comandante',lej.toFixed(0));
  // 2 cargar y repartirse
  const h=campo(2,18,0,200);h.cmd[1].ord=2;h.player.ord=2;h.setInput({x:0,y:0});let mx=0,s=0,c=0;
  for(let i=0;i<75;i++){h.update(1/30);if(i>25){const m=new Map();T(h,0).forEach(u=>u.tg&&u.tg.hp>0&&m.set(u.tg,(m.get(u.tg)||0)+1));m.forEach((v,k)=>{if(k.k===0){mx=Math.max(mx,v);s+=v;c++;}});}}
  ok(mx<=4&&T(h,1).length<18,'al cargar se reparten; atacantes por rival: media '+(s/c).toFixed(1)+', máximo',mx);
}
{ // 3 y 4 daño según el lado y giro lento
  const g=campo(3,1,0,100),d=T(g,1)[0],u=T(g,0)[0],r=[];
  for(const a of [0,Math.PI/2,Math.PI]){d.face=0;d.hp=d.maxhp=100;d.kx=d.ky=0;u.x=d.x+Math.cos(a)*14;u.y=d.y+Math.sin(a)*14;g.land(u,d,14,g.FLK[g.flankOf(u,d)],a+Math.PI);r.push(100-d.hp);}
  ok(Math.abs(r[1]/r[0]-1.25)<.01&&Math.abs(r[2]/r[0]-1.5)<.01,'daño frente / lado / espalda',r.map(x=>x.toFixed(2)).join(' / '));
  d.face=0;let n=0;g.setDT(1/60);while(Math.abs(g.turnTo(d,Math.PI,g.TURN))>0.01&&n<400)n++;ok(n>30&&n<90,'segundos para darse la vuelta',(n/60).toFixed(2));
}
{ // 5 retirada
  const g=campo(4,18,0,160);g.cmd[1].ord=2;g.player.ord=2;g.setInput({x:0,y:0});for(let i=0;i<60;i++)g.update(1/30);
  const v0=T(g,0).reduce((a,u)=>a+Math.max(0,u.hp),0);g.player.ord=0;g.setInput({x:1,y:0});for(let i=0;i<75;i++)g.update(1/30);
  const L=T(g,0),c=L.filter(u=>Math.hypot(u.x-g.player.x,u.y-g.player.y)<130).length,v1=L.reduce((a,u)=>a+u.hp,0);
  ok(L.length&&c>=L.length*0.8&&L.every(u=>!u.tg),'al retirarse siguen al comandante '+c+' de '+L.length+'; vida perdida al huir',(v0-v1).toFixed(1));
}
{ // ventaja de rodear: mismo ejército, cargando de frente o por la espalda
  const res={};for(const [k,a] of [['frente',0],['espalda',Math.PI]]){let own=0,foe=0;for(let s=0;s<12;s++){const g=campo(20+s,24,a,130);g.cmd[1].ord=2;g.player.ord=2;g.setInput({x:0,y:0});
    if(k==='espalda'){ /* los defensores ya pelean hacia el otro lado: miran a la derecha y tardan en girar */ }
    for(let i=0;i<420&&T(g,0).length&&T(g,1).length;i++)g.update(1/30);own+=T(g,0).length;foe+=T(g,1).length;}res[k]=[+(own/12).toFixed(1),+(foe/12).toFixed(1)];}
  ok(res.espalda[0]-res.espalda[1]>res.frente[0]-res.frente[1],'24 contra 24, vivos propios/rivales: frente '+res.frente.join('/')+' · espalda',res.espalda.join('/'));
}
