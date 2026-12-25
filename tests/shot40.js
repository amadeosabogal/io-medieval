// capturas de la batalla real de 40: node shot40.js [carpeta]   (s0 mapa, s1 salida, s2 pelea, s3 botín, s4 a los 70 s)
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
  const at=(x,y,z,n)=>{for(let i=0;i<(z<.2?37:9);i++)cam(x,y,z);save(n);};let p;
  g.setMode(40);g.setR6(0,3);g.start();g.setInput({x:0,y:0});p=g.player;
  at(3000,3000,W/6000,'s0');at(p.x+120,p.y,1.25,'s1');
  for(let i=0;i<21*30;i++){p.hp=p.maxhp;g.setInput({x:0,y:0});g.update(1/30);}
  const v=g.villages.find(q=>q.chest);if(v)at(v.x,v.y,1.2,'s3');
  // pelea contra un feroz y un orgulloso
  const X=3000,Y=2050,e=g.cmd[2],f=g.cmd[4];for(let i=0;i<30;i++){[0,2,4].forEach(b=>{g.capT[b]=60;const c=g.cmd[b];g.mk(b,0,c.x,c.y,i%3);});}
  g.units.forEach(u=>{const o={0:[-150,0],2:[150,-40],4:[60,190]}[u.team];if(!o)return;u.x=X+o[0]+(u.k?0:Math.random()*150-75);u.y=Y+o[1]+(u.k?0:Math.random()*150-75);});
  for(let i=0;i<110;i++){[p,e,f].forEach(c=>{if(c.hp<20)c.hp=20;});p.ord=2;g.setInput({x:0,y:0});g.update(1/30);if(i>96)cam(p.x,p.y,1.25);}save('s2');
  for(let i=0;g.t<70;i++){p.hp=p.maxhp;if(i%11===0)g.aiOne(0);const d=Math.hypot(p.tx-p.x,p.ty-p.y)||1;g.setInput(d>8?{x:(p.tx-p.x)/d,y:(p.ty-p.y)/d}:{x:0,y:0});g.update(1/30);if(g.t>69.4)cam(p.x,p.y,.95);}save('s4');
  console.log('ok',g.trees.length,'árboles',g.woods.map(w=>g.trees.filter(t=>Math.hypot(t.x-w.x,t.y-w.y)<w.R+20).length).join(' '));
},900);
