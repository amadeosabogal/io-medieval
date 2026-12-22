const fs=require('fs');const {createCanvas,Image}=require('canvas');global.Image=Image;
const src=fs.readFileSync(__dirname+'/../web/index.html','utf8').split('<script>')[1].split('</script>')[0];
const noop=()=>{};
function boot(W,H){
  const cvs=createCanvas(W*2,H*2);cvs.addEventListener=noop;cvs.setPointerCapture=noop;cvs.style={};
  const els={c:cvs};const el=()=>({addEventListener:noop,classList:{add:noop,remove:noop,toggle:noop},style:{},textContent:''});
  global.document={getElementById:(id)=>els[id]||(els[id]=el()),addEventListener:noop,querySelectorAll:()=>[]};
  global.window={innerWidth:W,innerHeight:H,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop,localStorage:{getItem:()=>null,setItem:noop},__preset:'actual'};
  global.getComputedStyle=()=>({paddingTop:'0px'});
  new Function('window','document','getComputedStyle',src)(global.window,global.document,global.getComputedStyle);
  return {g:global.window.__dbg,cvs};
}
(async()=>{
const {g,cvs}=boot(600,500);
await new Promise(r=>setTimeout(r,800));
g.setMode(1);g.start();g.setInput({x:0,y:0});
for(const [n,x,y,z] of [['f1',1200,1250,1.5]]){
g.cam.x=x;g.cam.y=y;g.cam.z=z;g.render(1/30);
fs.writeFileSync(n+'.png',cvs.toBuffer('image/png'));}
console.log('ok');})();
