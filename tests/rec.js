const fs=require('fs');const cp=require('child_process');const {createCanvas,Image}=require('canvas');global.Image=Image;
const [,, scen, out, caption, seedS, holdS, dryS]=process.argv;
const SEED=+seedS||1,HOLD=+holdS||240,DRY=dryS==='dry';
(function(){let a=SEED*7919;Math.random=function(){a|=0;a=a+0x6D2B79F5|0;let t=Math.imul(a^a>>>15,1|a);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296;};})();
const cfg={A:{mode:2,ck:0},B:{mode:4,ck:1},C:{mode:2,ck:2},D:{mode:4,ck:0}}[scen];
const src=fs.readFileSync('/home/claude/test/rec.html','utf8').split('<script>')[1].split('</script>')[0];
const noop=()=>{};const VW=540,VH=960,DPR=2;
const cvs=createCanvas(VW*DPR,VH*DPR);cvs.addEventListener=noop;cvs.setPointerCapture=noop;cvs.style={};
const els={c:cvs};const el=()=>({addEventListener:noop,classList:{add:noop,remove:noop,toggle:noop},style:{},textContent:''});
global.document={getElementById:(id)=>els[id]||(els[id]=el()),addEventListener:noop,querySelectorAll:()=>[]};
global.window={innerWidth:VW,innerHeight:VH,devicePixelRatio:DPR,addEventListener:noop,requestAnimationFrame:noop,localStorage:{getItem:()=>null,setItem:noop}};
global.getComputedStyle=()=>({paddingTop:'0px'});
new Function('window','document','getComputedStyle',src)(global.window,global.document,global.getComputedStyle);
const g=global.window.__dbg;
const ff=DRY?null:cp.spawn('ffmpeg',['-y','-f','image2pipe','-framerate','30','-i','-','-c:v','libx264','-crf','20','-preset','veryfast','-pix_fmt','yuv420p','-movflags','+faststart',out+'.tmp.mp4'],{stdio:['pipe','ignore','ignore']});
setTimeout(async()=>{
  g.setMode(cfg.mode);g.setCK(cfg.ck);g.start();g.stress();g.clean();
  const ctx=cvs.getContext('2d');const inten=[];let f=0,endAt=null;
  const MAXF=30*45;
  while(f<MAXF){
    // piloto automático: avanza hacia el comandante rival más cercano
    const p=g.player;let best=null,bd=1e9;
    if(p){g.units.forEach(u=>{if(u.k===1&&u.team!==0&&u.hp>0){const d=Math.hypot(u.x-p.x,u.y-p.y);if(d<bd){bd=d;best=u;}}});}
    if(p&&best){const dx=best.x-p.x,dy=best.y-p.y,d=Math.hypot(dx,dy)||1;const k=bd>HOLD+90?0.8:(bd>HOLD?0.3:0);g.setInput({x:dx/d*k,y:dy/d*k});if(bd<380&&f%30===0)g.useAbility(0);}
    g.update(1/60);g.update(1/60);
    // cámara cinematográfica: sigue el centro de la pelea (mezclado con el comandante)
    {let sx=0,sy=0,m=0;const pp=g.player||{x:1200,y:1200};g.units.forEach(u=>{if((u.sw>0||u.hit>0)&&Math.hypot(u.x-pp.x,u.y-pp.y)<380){sx+=u.x;sy+=u.y;m++;}});
     const tx=m>3?(sx/m)*0.6+pp.x*0.4:pp.x,ty=m>3?(sy/m)*0.6+pp.y*0.4:pp.y;
     g.cam.x+=(tx-g.cam.x)*0.08;g.cam.y+=(ty-g.cam.y)*0.08;g.cam.z+=(1.9-g.cam.z)*0.1;}
    if(!DRY)g.render(1/30);
    // intensidad = unidades cerca de la cámara que golpean o reciben golpe
    let n=0;const cx=g.cam.x,cy=g.cam.y;g.units.forEach(u=>{if((u.sw>0||u.hit>0)&&Math.abs(u.x-cx)<330&&Math.abs(u.y-cy)<500)n++;});inten.push(n);
    if(DRY){inten.push(0);f++;if(g.state!=='play'){if(endAt===null)endAt=f;if(f-endAt>60)break;}continue;}
    // marca de agua y texto
    ctx.save();ctx.setTransform(1,0,0,1,0,0);ctx.textAlign='center';ctx.shadowColor='rgba(0,0,0,.75)';ctx.shadowBlur=10;ctx.fillStyle='#fff';
    ctx.font='800 64px sans-serif';ctx.fillText('iO medieval',VW*DPR/2,150);
    ctx.font='800 54px sans-serif';ctx.fillStyle='#ffc93c';ctx.fillText(caption||'',VW*DPR/2,VH*DPR-190);
    ctx.restore();
    const buf=cvs.toBuffer('image/jpeg',{quality:0.92});
    if(!ff.stdin.write(buf))await new Promise(r=>ff.stdin.once('drain',r));
    f++;
    if(g.state!=='play'){if(endAt===null)endAt=f;if(f-endAt>60)break;}
  }
  if(DRY){console.log(scen,'seed',SEED,'hold',HOLD,'dur',(endAt||f)/30,'cnt',g.cnt.join('/'),'player',g.player&&g.player.hp>0?'vivo':'muerto');process.exit(0);}
  ff.stdin.end();await new Promise(r=>ff.on('close',r));
  fs.renameSync(out+'.tmp.mp4',out);
  fs.writeFileSync(out+'.json',JSON.stringify({frames:f,inten}));
  console.log(scen,'frames',f,'fin en',endAt,'cnt',g.cnt.join('/'));
},600);
