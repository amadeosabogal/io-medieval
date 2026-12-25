// capturas de la batalla de 25: PNG=carpeta/nieve25_png.json node shot25.js [carpeta]   (antes: python3 ../art/nieve25.py carpeta;  m0 mapa, m1 salida, e0 castillo, e1 torre, e2 fortín, e3 curación, c0 campamento)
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
const at=(x,y,z,n)=>{for(let i=0;i<(z<.2?46:10);i++){g.cam.x=x;g.cam.y=y;g.cam.z=z;g.render(1/60);}save(n);};
if(process.env.PNG){const d=JSON.parse(fs.readFileSync(process.env.PNG));for(const k in d){const im=new Image();im.onload=()=>{g.NI[k]=im;};im.src=d[k];}}
setTimeout(()=>{
  g.setMode(+(process.env.N||25),+(process.env.TM||0));g.setR6(0,0);g.start();g.freeze(true);g.setInput({x:0,y:0});const p=g.player;
  if(!process.env.SOLO||process.env.SOLO==='m'){at(W*0+3300,3300,W/6600,'m0');at(p.x,p.y+260,.9,'m1');const v=g.villages.find(q=>q.tier==='k');at(v.x,v.y,1.1,'c0');}
  ['muro','torre','fortin','salud'].forEach((k,i)=>{if(process.env.SOLO&&process.env.SOLO!==k)return;const s=g.strs.find(q=>q.kind===k);
    g.capT[0]=60;while(g.cnt[0]<34){g.mk(0,0,p.x,p.y,g.cnt[0]%5<2?2:g.cnt[0]%5<4?1:0);g.cnt[0]++;}
    p.x=s.x;p.y=k==='torre'?s.y+s.h+40:s.y;g.units.forEach(u=>{if(u.team===0&&u.k===0){u.x=p.x+Math.random()*80-40;u.y=p.y+Math.random()*50-(k==='torre'?0:25);u.hp=u.maxhp;}});
    g.setSt(0,1);for(let j=0;j<30*9;j++){p.hp=p.maxhp;g.setInput({x:0,y:0});g.update(1/30);}at(s.x,s.y-60,k==='muro'?.8:1,'e'+i);g.setSt(0,0);});
  console.log('ok',g.trees.length,'árboles',g.units.length,'unidades',g.strs.map(s=>s.kind+':'+s.post.filter(q=>q.u&&q.u.on).length+'/'+s.post.length).join(' '));
},900);
