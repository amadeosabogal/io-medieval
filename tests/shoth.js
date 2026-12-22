// capturas del HUD y avisos en cada mapa: node shoth.js [carpeta]  (genera i1.png)
const fs=require('fs');const {createCanvas,Image}=require('canvas');global.Image=Image;
const out=process.argv[2]||'.',noop=()=>{},W=390,H=780;
const src=fs.readFileSync(__dirname+'/../web/index.html','utf8').split('<script>')[1].split('</script>')[0];
const cvs=createCanvas(W*2,H*2);cvs.addEventListener=noop;cvs.style={};
const els={c:cvs},el=()=>({addEventListener:noop,classList:{add:noop,remove:noop,toggle:noop},style:{},textContent:''});
global.document={getElementById:i=>els[i]||(els[i]=el()),createElement:()=>createCanvas(1,1),addEventListener:noop,querySelectorAll:()=>[]};
global.window={innerWidth:W,innerHeight:H,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop,localStorage:{getItem:()=>null,setItem:noop},__preset:'tensa'};
global.getComputedStyle=()=>({paddingTop:'0px'});
new Function('window','document','getComputedStyle',src)(window,document,getComputedStyle);
const g=window.__dbg,sheet=createCanvas(W*5,H),sx=sheet.getContext('2d');let n=0;
const snap=z=>{const p=g.player;g.cam.x=p.x;g.cam.y=p.y;g.cam.z=z||0.95;g.render(1/60);sx.drawImage(cvs,n++*W,0,W,H);};
const run=(sec,f)=>{for(let i=0;i<sec*30;i++){g.player.hp=g.player.maxhp;if(f)f();g.update(1/30);}};
const bring=(x,y)=>{const p=g.player;p.x=x;p.y=y;g.units.forEach(u=>{if(u.team===0&&u.k===0){u.x=x+Math.random()*40-20;u.y=y+Math.random()*40-20;}});};
setTimeout(()=>{
  g.setFlags();g.setStartMix(1);g.setInput({x:0,y:0});
  const at=k=>g.CASTLES.find(c=>c.kind===k);
  g.setMap(3);g.setMode(4);g.start();let c=at('open');bring(c.x+c.dir*10,c.y);run(0.4);snap();                    // torre de ataque
  g.setMap(1);g.setMode(8);g.start();c=at('heal');bring(c.x,c.y+75);g.units.forEach(u=>{if(u.team===0&&u.k===0)u.hp*=0.4;});run(0.3);snap(); // curación
  g.setMap(2);g.setMode(4,1);g.start();const v=g.villages[0];g.units.forEach(u=>{if(u.v===v.i)u.hp=0;});v.owner=0;v.lockT=40;bring(v.x-190,v.y+150);const r=g.cmd[1];run(4,()=>{r.x=r.tx=v.x+40;r.y=r.ty=v.y+60;g.units.forEach(u=>{if(u.team===1&&u.k===0&&Math.random()<1){u.x=v.x+50;u.y=v.y+70;}});});snap(); // robo
  g.setMap(0);g.setMode(2);g.start();g.units.forEach(u=>{if(u.team===0&&u.k===0)u.hp=-999;});g.fallen[0].push(0,0,1);g.player.hp=17;snap();   // sin ejército
  g.start();const q=g.W/2;run(150,()=>{g.player.x=q-1220;g.player.y=q;g.cmd[1].x=q+300;g.cmd[1].y=q;});snap(0.6);     // zona cerrándose
  fs.writeFileSync(out+'/i1.png',sheet.toBuffer('image/png'));console.log('ok',g.t.toFixed(0),g.state);
},900);
