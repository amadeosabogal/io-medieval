// capturas de cerca: node shot10.js [carpeta]  (j1 los 10 comandantes con tropa, j2 pelea de cerca, j3 fases de la caminata y del golpe, j4 mapa de 10)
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
  g.setFlags();g.setInput({x:0,y:0});g.setMode(10);g.setStartMix(1);g.start();for(let b=0;b<10;b++){g.setCKT(b,b%3);g.setRZ(b,(b+1)%3);}
  const c=g.W/2,Y=c+330;
  g.units.forEach(u=>{if(u.team>9||u.k>1)return;const x=c-200+(u.team%5)*100,y=Y+(u.team/5|0)*130;u.x=x+(u.k?0:(u.slot%3)*26-26);u.y=y+(u.k?0:34+(u.slot/3|0)*24);u.face=0;u._lx=undefined;u.cd=9;});
  cam(c,Y+80,1.15);save('j1');cam(c,c,W/g.W);save('j4');
  g.setMode(2);g.start();g.setRZ(0,1);g.setRZ(1,2);g.stress();
  g.units.forEach((u,i)=>{if(u.team>1)return;const o=u.team?95:-95;u.x=c-330+o+(u.k?0:(i%6)*13-32);u.y=c-190+(u.k?0:(i%11)*15-70);});
  for(let i=0;i<75;i++){const e=g.cmd[1],p=g.player;p.hp=p.maxhp=e.hp=e.maxhp=500;p.x=c-370;p.y=e.y=e.ty=c-190;e.x=e.tx=c-250;p.ff=0;e.ff=Math.PI;g.update(1/30);cam(c-320,c-190,1.9);}save('j2');
  // tira de animación por ejército (j3_0 humanos, j3_1 elfos, j3_2 ogros)
  for(let rz=0;rz<3;rz++){
  const s=createCanvas(1200,520),x=s.getContext('2d');g.start();g.setRZ(0,rz);
  const us=g.units.filter(u=>u.team===0&&u.k===0).slice(0,3),e=g.cmd[1],X=c-560,YY=c+560;g.units.length=0;us.forEach((u,i)=>{u.st=i;u.face=0;g.units.push(u);});g.units.push(g.player);g.player.face=0;
  const all=[...us,g.player];
  for(let row=0;row<2;row++)for(let f=0;f<8;f++){all.forEach((u,i)=>{if(!f)u._lx=undefined;u.x=X+i*55+(row?0:f*9);u.y=YY;u.cdmax=1;u.hp=u.maxhp;u.team=0;if(row){u._sp=0;u._at=g.t;const ph=[.15,.05,.98,.93,.88,.8,.7,.6][f];u.cd=ph;u.sw=ph>.8&&ph<1?.1:0;}});g.setT&&g.setT(g.t+1/15);cam(X+82+(row?0:f*9),YY,2.2);x.drawImage(cvs,0,420,1200,360,(f%4)*300,(row*2+(f>>2))*130,300,90);}
  fs.writeFileSync(out+'/j3_'+rz+'.png',s.toBuffer('image/png'));}console.log('ok');
},900);
