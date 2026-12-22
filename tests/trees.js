// mide cuánto se meten las unidades en el tronco y en la silueta visible de los árboles: node trees.js
const fs=require('fs');const {createCanvas,Image}=require('canvas');global.Image=Image;
const html=fs.readFileSync(__dirname+'/../web/index.html','utf8');
const src=html.split('<script>')[1].split('</script>')[0].replace('window.__dbg={',"window.__dbg={get TI(){return TREEIMG;},treeKind:treeKind,get TWF(){return TWF;},get og(){return ogrid;},");
const noop=()=>{},cvs=createCanvas(780,1560);cvs.addEventListener=noop;cvs.style={};
const els={c:cvs},el=()=>({addEventListener:noop,classList:{add:noop,remove:noop,toggle:noop},style:{}});
global.document={getElementById:i=>els[i]||(els[i]=el()),createElement:()=>createCanvas(1,1),addEventListener:noop,querySelectorAll:()=>[]};
global.window={innerWidth:390,innerHeight:780,devicePixelRatio:2,addEventListener:noop,requestAnimationFrame:noop,__preset:process.env.PRESET||'tensa'};
global.getComputedStyle=()=>({});
new Function('window','document','getComputedStyle',src)(window,document,getComputedStyle);
const g=window.__dbg;
setTimeout(()=>{
  // silueta de cada tipo de árbol (alfa > 128), en fracciones de la imagen
  const sil=g.TI.map((im,k)=>{const c=createCanvas(im.width,im.height),x=c.getContext('2d');x.drawImage(im,0,0);const d=x.getImageData(0,0,im.width,im.height).data;
    const row=[];for(let q=0;q<10;q++){const y=Math.min(im.height-1,Math.floor((q+.5)/10*im.height));let a=-1,b=-1;for(let i=0;i<im.width;i++)if(d[(y*im.width+i)*4+3]>128){if(a<0)a=i;b=i;}row.push(a<0?'-':(a/im.width).toFixed(2)+'-'+(b/im.width).toFixed(2));}
    if(process.env.SIL)console.log('tipo',k,im.width+'x'+im.height,'ancho×',g.TWF[k],row.join(' '));
    return {im,d};});
  for(const [m,mp] of [[2,0],[4,1],[10,2],[4,3]]){g.setMap(mp);g.setMode(m);g.setStartMix(1);g.start();
    const hist={};let n=0,tronco=0,copa=0;
    for(let i=0;i<30*120&&g.state==='play';i++){g.player.hp=g.player.maxhp;if(i%11===0){g.aiOne(0);}const p=g.player,dx=p.tx-p.x,dy=p.ty-p.y,D=Math.hypot(dx,dy)||1;g.setInput({x:dx/D,y:dy/D});g.update(1/30);
      if(i%15)continue;
      for(const u of g.units){n++;for(const t of g.trees){if(Math.abs(u.x-t.x)>70||Math.abs(u.y-t.y)>150)continue;
        if(Math.hypot(u.x-t.x,u.y-t.y-12)<21)tronco++;
        const k=g.treeKind(t),s=sil[k],tw=t.r*g.TWF[k],th=tw*s.im.height/s.im.width,px=Math.floor((u.x-t.x+tw/2)/tw*s.im.width),py=Math.floor((u.y-(t.y+14-th))/th*s.im.height);
        if(px>=0&&py>=0&&px<s.im.width&&py<s.im.height&&s.d[(py*s.im.width+px)*4+3]>128){copa++;if(process.env.VER){const K=k+' fila '+(py/s.im.height*10|0)+' unidad k'+u.k;hist[K]=(hist[K]||0)+1;}}}}}
    console.log(m+' jugadores mapa '+mp+' | muestras',n,'| centro dentro del tronco',tronco,'| centro dentro del dibujo',copa,(copa/n*100).toFixed(2)+'%','| árboles',g.trees.length);if(process.env.VER)console.log(Object.entries(hist).sort((a,b)=>b[1]-a[1]).slice(0,10));}
},900);
