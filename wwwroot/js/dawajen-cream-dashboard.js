(()=>{'use strict';
const ready=()=>{
  const menu=document.getElementById('djMenuButton');
  const side=document.getElementById('djSidebar');
  const shade=document.getElementById('djScreenShade');
  const close=()=>{side?.classList.remove('is-open');if(shade)shade.hidden=true;menu?.setAttribute('aria-expanded','false')};
  menu?.addEventListener('click',()=>{const open=!side.classList.contains('is-open');side.classList.toggle('is-open',open);if(shade)shade.hidden=!open;menu.setAttribute('aria-expanded',String(open))});
  shade?.addEventListener('click',close);
  document.addEventListener('keydown',e=>{if(e.key==='Escape')close()});
  side?.querySelectorAll('a').forEach(a=>a.addEventListener('click',()=>{if(window.innerWidth<961)close()}));
  const search=document.getElementById('djQuickSearch'),quick=document.getElementById('djQuickGrid'),empty=document.getElementById('djQuickEmpty');
  search?.addEventListener('input',()=>{let count=0;const value=search.value.toLocaleLowerCase('ar').trim();quick?.querySelectorAll('a').forEach(a=>{const show=a.textContent.toLocaleLowerCase('ar').includes(value);a.hidden=!show;if(show)count++});if(empty)empty.hidden=count!==0});
  const canvas=document.getElementById('djSalesChart');
  if(!canvas||!canvas.getContext)return;
  const nums=(canvas.dataset.values||'').split(',').map(x=>Number(x)||0);if(!nums.length)return;
  const draw=()=>{
    const rect=canvas.getBoundingClientRect(),width=Math.max(rect.width,250),height=230;
    const dpr=Math.min(window.devicePixelRatio||1,2);canvas.width=Math.round(width*dpr);canvas.height=Math.round(height*dpr);
    const ctx=canvas.getContext('2d');ctx.scale(dpr,dpr);ctx.clearRect(0,0,width,height);
    const left=38,right=12,top=20,bottom=30,plotW=width-left-right,plotH=height-top-bottom;
    const max=Math.max(1,...nums)*1.12;
    ctx.font='11px Tahoma';ctx.textAlign='right';ctx.fillStyle='#738184';ctx.strokeStyle='#e8ded0';ctx.lineWidth=1;
    for(let i=0;i<=4;i++){let y=top+i*plotH/4;ctx.beginPath();ctx.moveTo(left,y);ctx.lineTo(width-right,y);ctx.stroke();ctx.fillText(Math.round(max*(1-i/4)).toLocaleString('en-US'),left-5,y+4)}
    ctx.fillText('قبل 30 يوم',left+75,height-8);ctx.fillText('اليوم',width-right,height-8);
    const point=(v,i)=>[left+plotW*i/Math.max(1,nums.length-1),top+plotH*(1-v/max)];
    const area=ctx.createLinearGradient(0,top,0,top+plotH);area.addColorStop(0,'rgba(211,158,64,.28)');area.addColorStop(1,'rgba(211,158,64,.015)');
    ctx.beginPath();nums.forEach((v,i)=>{const [x,y]=point(v,i);if(!i)ctx.moveTo(x,y);else ctx.lineTo(x,y)});ctx.lineTo(width-right,top+plotH);ctx.lineTo(left,top+plotH);ctx.closePath();ctx.fillStyle=area;ctx.fill();
    ctx.beginPath();nums.forEach((v,i)=>{const [x,y]=point(v,i);if(!i)ctx.moveTo(x,y);else ctx.lineTo(x,y)});ctx.strokeStyle='#c99541';ctx.lineWidth=2.6;ctx.stroke();
    const [x,y]=point(nums[nums.length-1],nums.length-1);ctx.beginPath();ctx.arc(x,y,4,0,Math.PI*2);ctx.fillStyle='#bf8531';ctx.fill();
  };
  draw();if('ResizeObserver' in window)new ResizeObserver(draw).observe(canvas);else window.addEventListener('resize',draw);
};if(document.readyState==='loading')document.addEventListener('DOMContentLoaded',ready);else ready();
})();
