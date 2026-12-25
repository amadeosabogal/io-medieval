// Comprueba órdenes y poderes de la batalla de 40: daño, velocidad, recargas y curación
// node poderes.js  → debe decir OK en todo
const fs=require('fs'),noop=()=>{},src=fs.readFileSync(process.env.HTML||__dirname+'/../web/index.html','utf8').split('<script>')[1].split('</script>')[0];
const mul=a=>()=>{a|=0;a=a+0x6D2B79F5|0;let t=Math.imul(a^a>>>15,1|a);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296;};
const cx=new Proxy({},{get:(t,k)=>/Gradient/.test(k)?()=>({addColorStop:noop}):t[k]!==undefined?t[k]:noop,set:(t,k,v)=>{t[k]=v;return true;}}),els={};
const el=()=>({addEventListener:noop,classList:{add:noop,remove:noop,toggle:noop},style:{},getContext:()=>cx,textContent:'',children:[],appendChild:noop});
global.document={getElementById:i=>els[i]||(els[i]=el()),addEventListener:noop,querySelectorAll:()=>[]};
global.window={innerWidth:390,innerHeight:780,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop};global.getComputedStyle=()=>({paddingTop:'0px'});
Math.random=mul(1);new Function('window','document','getComputedStyle',src)(window,document,getComputedStyle);
const g=window.__dbg,T=+(process.env.TROPA||40),W=[...Array(6)].map(()=>Array(6).fill(0)),N=[...Array(6)].map(()=>Array(6).fill(0));let dur=0,nd=0;
const mix=(a,b)=>{for(const k in b)if(b[k]&&typeof b[k]==='object'&&a[k])mix(a[k],b[k]);else if(b[k]!==null)a[k]=b[k];};
if(process.env.CFG)mix(g.R40,JSON.parse(process.env.CFG));
g.setMode(40);

let mal=0;const eq=(n,v,q,tol=.02)=>{const ok=Math.abs(v-q)<=tol;if(!ok)mal++;console.log((ok?'OK  ':'MAL ')+n+': '+(+v).toFixed(2)+(ok?'':' (debía ser '+q+')'));};
/* dos equipos frente a frente; z = raza del 6, w = raza del 7 */
function prep(z,w){g.start();g.freeze(true);g.clearObs();g.villages.length=0;if(g.strs)g.strs.length=0;g.R6[6]=z;g.R6[7]=w;for(let i=g.units.length-1;i>=0;i--)if(g.units[i].k===0)g.units.splice(i,1);
  g.cmd.forEach((c,i)=>{c.x=c.tx=300+i*130;c.y=c.ty=5700;});const A=g.cmd[6],B=g.cmd[7];A.x=A.tx=2000;A.y=A.ty=2000;B.x=B.tx=2360;B.y=B.ty=2000;
  const a=g.mk(6,0,2200,2000,1),b=g.mk(7,0,2220,2000,1);a.face=a.ff=0;b.face=b.ff=Math.PI;a.am=b.am=a.dm=b.dm=1;a.hp=a.maxhp=b.hp=b.maxhp=1000;return{A,B,a,b};}
const pega=(o,far)=>{const h=o.b.hp;o.a.st=far?2:1;g.land(o.a,o.b,20,g.FLK[g.flankOf(o.a,o.b)],0);return h-o.b.hp;};
let o=prep(0,5),base=pega(o);g.stn[7]=1;eq('Defensa de frente',pega(o)/base,.65);o.b.face=o.b.ff=0;const esp=pega(o)/base;eq('Defensa por la espalda (sin protección)',esp,1.5);g.stn[7]=2;eq('Retirada por la espalda',pega(o)/base,1.8);
o=prep(0,0);base=pega(o,true);g.usePower(7);eq('Testudo contra flechas',pega(o,true)/base,.3);
o=prep(4,5);base=pega(o);g.usePower(6);eq('Carga salvaje, primer golpe',pega(o)/base,1.5);eq('Carga salvaje, segundo golpe',pega(o)/base,1);
o=prep(2,5);g.usePower(6);o.a.hp=10;o.b.hp=.1;g.land(o.a,o.b,20,1,0);eq('Sed de sangre cura',o.a.hp-10,2);
o=prep(1,5);o.a.x=2010;const h=o.b.hp;if(!g.usePower(6))eq('Lluvia sale',0,1);eq('Lluvia avisa 1 s',g.rains.length?g.rains[0].t:0,1);for(let i=0;i<24;i++)g.update(1/20);eq('Lluvia quita',h-o.b.hp,5);
const vel=(z,st,pw)=>{const o=prep(z,5);g.setSt(6,st);if(pw)g.usePower(6);o.B.x=o.B.tx=5500;g.units.splice(g.units.indexOf(o.b),1);g.update(1/20);return o.a.sm;};
const v0=vel(0,0);eq('Velocidad Defensa',vel(0,1)/v0,.6);eq('Velocidad Retirada',vel(0,2)/v0,1.3);eq('Velocidad Testudo',vel(0,0,1)/v0,.7);const v4=vel(4,0);eq('Velocidad Carga',vel(4,0,1)/v4,1.5);
o=prep(3,5);const ar=g.mk(7,0,2215,2060,2);g.update(1/20);const r0=ar.reach,s0=ar.sm;g.usePower(6);g.update(1/20);eq('Arena: alcance de arqueros',ar.reach/r0,.5);eq('Arena: velocidad enemiga',ar.sm/s0,.7);
const tiros=pw=>{const o=prep(5,0);const u=g.mk(6,0,2350,2000,2);u.cd=1.6;if(pw)g.usePower(6);g.update(1/20);return 1.6-u.cd;};eq('Andanada: recarga de arqueros',tiros(1)/tiros(0),2);
o=prep(0,5);g.setSt(6,2);eq('Retirada recarga',g.retCd[6],12);for(let i=0;i<64;i++)g.update(1/20);eq('Retirada acaba en Defensa',g.stn[6],1);eq('Retirada no se repite',g.setSt(6,2)?1:0,0);
g.usePower(6);eq('Poder recarga',g.AB[6].cd,30);console.log(mal?mal+' MAL':'todo OK');process.exit(mal?1:0);
