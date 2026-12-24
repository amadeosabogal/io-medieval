// paisaje: node shotm.js [carpeta]  (m0..m3 mapa entero, n0..n3 aldea de cerca, c0..c3 pelea en movimiento, b celebración)
const fs=require('fs');const {createCanvas,Image}=require('canvas');global.Image=Image;
const out=process.argv[2]||'.',noop=()=>{},W=600,H=600;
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
  const at=(x,y,z,n)=>{for(let i=0;i<14;i++)cam(x,y,z);save(n);};
  for(let mp=0;mp<4;mp++){
    g.setMap(mp);g.setMode(mp===1?4:2);g.setStartMix(1);g.start();g.setRZ(0,mp%3);g.setRZ(1,(mp+1)%3);g.setInput({x:0,y:0});
    at(g.W/2,g.W/2,W/g.W,'m'+mp);
    const v=g.villages[4];for(let i=0;i<20;i++)g.update(1/30);at(v.x+20,v.y+40,1.5,'n'+mp);
    // pelea en marcha: tu ejército camina hacia la derecha y el otro lo espera
    g.stress();const p=g.player,e=g.cmd[1],X=v.x+260,Y=v.y+150;
    g.units.forEach((u,i)=>{if(u.team>1)return;const o=u.team?70:-90;u.x=X+o+(u.k?0:(i%5)*14-28);u.y=Y+(u.k?0:(i%9)*16-64);u.face=u.team?Math.PI:0;});
    for(let i=0;i<70;i++){p.hp=p.maxhp;e.hp=e.maxhp;e.ord=2;p.ord=i<20?0:2;g.setInput({x:i<20?.6:0,y:0});g.update(1/30);cam(p.x+60,p.y,1.7);if(i===12)save('d'+mp);}save('c'+mp);
    if(mp===0){g.units.forEach(u=>{if(u.team===1&&u.k===0)u.hp=-999;});for(let i=0;i<14;i++){g.update(1/30);cam(p.x+40,p.y,1.9);}g.units.forEach(u=>{if(u.team===0)u.joy=2;});for(let i=0;i<8;i++){g.update(1/30);cam(p.x+40,p.y,1.9);}save('b');}
  }console.log('ok');
},900);
