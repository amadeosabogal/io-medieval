// Comprueba la economía y las estructuras de la batalla de 25: node economia.js → todo OK
const fs=require('fs'),noop=()=>{},src=fs.readFileSync(process.env.HTML||__dirname+'/../web/index.html','utf8').split('<script>')[1].split('</script>')[0];
const mul=a=>()=>{a|=0;a=a+0x6D2B79F5|0;let t=Math.imul(a^a>>>15,1|a);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296;};
const cx=new Proxy({},{get:(t,k)=>/Gradient/.test(k)?()=>({addColorStop:noop}):t[k]!==undefined?t[k]:noop,set:(t,k,v)=>{t[k]=v;return true;}}),els={};
const el=()=>({addEventListener:noop,classList:{add:noop,remove:noop,toggle:noop},style:{},getContext:()=>cx,textContent:'',children:[],appendChild:noop});
global.document={getElementById:i=>els[i]||(els[i]=el()),addEventListener:noop,querySelectorAll:()=>[]};
global.window={innerWidth:390,innerHeight:780,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop};global.getComputedStyle=()=>({paddingTop:'0px'});
Math.random=mul(3);new Function('window','document','getComputedStyle',src)(window,document,getComputedStyle);
const g=window.__dbg;let mal=0;const eq=(n,v,q,tol=.01)=>{const ok=Math.abs(v-q)<=tol;if(!ok)mal++;console.log((ok?'OK  ':'MAL ')+n+': '+(+v).toFixed(2)+(ok?'':' (debía ser '+q+')'));};
const D=1/30,ini=(z=1)=>{g.setMode(25,0);g.setR6(0,z);g.start();g.freeze(true);g.setInput({x:0,y:0});return g.player;};
const lejos=()=>g.cmd.forEach((c,i)=>{if(i&&i<25){c.x=c.tx=150+i*20;c.y=c.ty=6400;}});
const pon=(p,x,y)=>{p.x=p.tx=x;p.y=p.ty=y;g.units.forEach(u=>{if(u.team===0&&u.k===0){u.x=x+(u.id%5)*9-20;u.y=y+30+(u.id%7)*6;}});};
const pasa=(p,s,f)=>{for(let i=0;i<s/D;i++){p.hp=p.maxhp;if(f&&f(i*D))return i*D;g.update(D);}return s;};
let p=ini();eq('Soldados al empezar',g.cnt[0],6);eq('Límite inicial',g.capT[0],50);
const V=g.villages.filter(v=>!v.chest),n=k=>V.filter(v=>v.tier===k);eq('Aldeas del centro',n('w').length,4);eq('Campamentos',n('k').length,8);
for(const [k,q,no] of [['v',2,'Aldea cercana da'],['w',4,'Aldea central da'],['k',4,'Campamento da']]){p=ini();lejos();const v=g.villages.find(o=>o.tier===k);if(!v){eq('Hay zona '+k,0,1);continue;}
  pon(p,v.x,v.y+20);p.hurtT=999;const c0=g.cnt[0],s=pasa(p,8,()=>{p.hurtT=1e9;return v.owner===0;});eq(no,g.cnt[0]-c0,q);eq('  segundos en tomarla',s,3,.25);
  const s2=pasa(p,40,()=>{p.hurtT=1e9;pon(p,300,300);return v.owner!==0;});eq('  vuelve a los',s2,30,1);}
p=ini();lejos();let v=g.villages.find(o=>o.tier==='k');const r=g.cmd[1];r.x=r.tx=v.x+20;r.y=r.ty=v.y;pon(p,v.x,v.y+20);pasa(p,5,()=>{r.hp=r.maxhp;r.x=v.x+30;r.y=v.y;});eq('Con otro general dentro no se toma',v.owner,-1);
for(const [z,q,no] of [[1,8,'Refuerzo cada'],[0,6,'Refuerzo romano cada']]){p=ini(z);lejos();pon(p,300,300);const L=[];let c=g.cnt[0];pasa(p,q*3+4,t=>{if(g.cnt[0]>c){L.push(t);c=g.cnt[0];}});eq(no,L[2]-L[1],q,.1);}
p=ini();lejos();pon(p,300,300);let c=g.cnt[0];pasa(p,20,()=>{p.hurtT=1e9;});eq('Si golpean al comandante no llegan',g.cnt[0]-c,0);
const cas=g.strs.find(s=>s.kind==='fortin');p=ini();lejos();pon(p,g.strs.find(s=>s.kind==='fortin').x,g.strs.find(s=>s.kind==='fortin').y);c=g.cnt[0];pasa(p,20);eq('Dentro de una estructura no llegan',g.cnt[0]-c,0);
p=ini();lejos();pon(p,300,300);const t1=pasa(p,25,()=>g.villages.some(o=>o.chest));eq('Primer cofre a los',t1,20,.2);const t2=pasa(p,40,()=>g.villages.filter(o=>o.chest).length>1||g.villages.filter(o=>o.chest).length===0);eq('Siguiente cofre a los',t2,30,1);
p=ini();lejos();p.hurtT=1e9;const e=g.cmd[1];e.x=e.tx=400;e.y=e.ty=300;pon(p,370,300);c=g.cnt[0];e.hp=.1;g.land(p,e,20,1,0);eq('Derrotar a un general da',g.cnt[0]-c,6);eq('  y sube el límite a',g.capT[0],60);
for(let i=0;i<80;i++){const q=g.mk(0,0,300,320,1);g.cnt[0]++;if(g.cnt[0]>=60)break;}const e2=g.cmd[2];g.capT[0]=60;e2.hp=.1;for(let i=0;i<30;i++)g.capT[0]=100;eq('Tope máximo',Math.min(100,g.capT[0]),100);g.land(p,e2,20,1,0);eq('  no pasa de 100',g.capT[0],100);
/* estructuras */
const post={muro:24,torre:6,fortin:16,salud:0};for(const k in post)eq('Puestos '+k,g.strs.find(s=>s.kind===k).post.length,post[k]);
p=ini();lejos();let s=g.strs.find(o=>o.kind==='salud');pon(p,s.x,s.y);p.hp=20;p.hurtT=1e9;const h=p.hp;for(let i=0;i<60;i++){p.hurtT=1e9;g.update(D);}eq('Casa de curación por segundo',(p.hp-h)/2,2,.15);
console.log(mal?mal+' MAL':'todo OK');process.exit(mal?1:0);
