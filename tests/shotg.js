const fs=require('fs');const {createCanvas,Image}=require('canvas');global.Image=Image;
const src=fs.readFileSync(__dirname+'/../web/index.html','utf8').split('<script>')[1].split('</script>')[0];
const noop=()=>{};
function boot(W,H,preset){
  const cvs=createCanvas(W*2,H*2);cvs.addEventListener=noop;cvs.setPointerCapture=noop;cvs.style={};
  const els={c:cvs};const el=()=>({addEventListener:noop,classList:{add:noop,remove:noop,toggle:noop},style:{},textContent:''});
  global.document={getElementById:(id)=>els[id]||(els[id]=el()),addEventListener:noop,querySelectorAll:()=>[]};
  global.window={innerWidth:W,innerHeight:H,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop,localStorage:{getItem:()=>null,setItem:noop},__preset:preset};
  global.getComputedStyle=()=>({paddingTop:'0px'});
  new Function('window','document','getComputedStyle',src)(global.window,global.document,global.getComputedStyle);
  return {g:global.window.__dbg,cvs};
}
(async()=>{
const {g,cvs}=boot(390,780,'tensa');
await new Promise(r=>setTimeout(r,900));
g.setMode(4);g.setStartMix(1);g.start();g.setInput({x:0,y:0});
// dar tropas al jugador
for(let i=0;i<30*40;i++){g.player.hp=g.player.maxhp;g.update(1/30);}
g.cam.x=g.player.x;g.cam.y=g.player.y;g.cam.z=1.5;g.render(1/30);
fs.writeFileSync('g1.png',cvs.toBuffer('image/png'));
console.log('cnt',g.cnt.join(','),'W',g.W);
})();
