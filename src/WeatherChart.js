(()=>{
if(window!==window.top||location.origin!=='https://www.wxcharts.com')return;

// Use the site's own opt-out. Leave any unrecognised prompt untouched.
const consent=new MutationObserver(()=>{
    const reject=[...document.querySelectorAll('.consentDialog sl-button')].find(
        b=>b.textContent.trim()==='Reject non-essential cookies');
    if(!reject)return;
    consent.disconnect();
    customElements.whenDefined('sl-button').then(()=>{if(reject.isConnected)reject.click()});
});
consent.observe(document,{subtree:true,childList:true});
setTimeout(()=>consent.disconnect(),30000);

function setup(){
if(document.getElementById('garden-map-style'))return;
const style=document.createElement('style');
style.id='garden-map-style';
style.textContent=`
html.garden-focus{ /* garden palette */ }
html.garden-focus, .garden-focus :is(body,.wrapper,.content:is(.map,.meteo),.map-container,.slider-container){
    overflow:hidden!important;background-color:var(--garden-paper,#fff)!important
}
.garden-focus .content:is(.map,.meteo){
    display:grid!important;grid-template-columns:minmax(0,1fr)!important;
    grid-template-areas:"map" "slider"!important;grid-template-rows:minmax(0,1fr) var(--garden-reserve,54px)!important;
    width:100%!important;height:100%!important;gap:0!important;overflow:hidden!important;
}
.garden-focus .content:is(.map,.meteo)>:is(.dtg-container,.header,.controls-container,.charts-container,.playback-container){display:none!important}
.garden-focus .content:is(.map,.meteo)>.outside-tab-panel{min-height:0!important;min-width:0!important;width:auto!important;height:auto!important;max-height:none!important}
.garden-focus .content:is(.map,.meteo)>.map-container{grid-area:map!important;display:block!important;overflow:hidden!important;touch-action:none}
/* Keep the legend stable while WXCharts swaps the underlying frame. */
.garden-focus.garden-scale .content:is(.map,.meteo) .map-image{clip-path:inset(0 0 5.97% 0)!important}
.garden-legend{
    position:absolute;bottom:100%;width:100%;pointer-events:none;background:var(--garden-paper,#fff);
    font:clamp(10px,1.1cqw,14px)/1.3 "Segoe UI",sans-serif;color:inherit;padding:2px 0;
}
.garden-legend:empty{display:none}
.garden-legend canvas{display:block;width:98.4%;margin-left:1.6%;height:7px}
.garden-legend div{position:relative;text-align:left}
.garden-legend span{position:absolute;transform:translateX(-50%);white-space:nowrap}
@container(max-width:970px){
    .garden-legend .celsius span:nth-child(odd):not(:last-child){display:none}
}
@container(max-width:585px){
    .garden-legend span:first-child,.garden-legend .celsius span:nth-child(4n+2){display:none}
    .garden-legend span:last-child{right:0;left:auto!important;transform:none}
}
@media(max-height:740px){
    .garden-focus .content:is(.map,.meteo){grid-template-rows:minmax(0,1fr) var(--garden-reserve,76px)!important}
}
.garden-focus .content:is(.map,.meteo)>.slider-container{
    grid-area:slider!important;display:block!important;position:relative;
    margin:0!important;padding:0!important;max-width:none!important;overflow:visible!important
}
.garden-focus .slider-container.garden-ready{visibility:hidden!important;pointer-events:none!important}
.garden-timeline{position:fixed;z-index:1000;user-select:none;color:var(--garden-text,#445875);container-type:inline-size}
.garden-timeline input{display:block;position:relative;z-index:1;width:100%;margin:0;height:24px;appearance:none;background:transparent;pointer-events:none;touch-action:none}
.garden-timeline input::-webkit-slider-runnable-track{height:6px;border-radius:4px;background:#b9e8ff}
.garden-timeline input::-webkit-slider-thumb{appearance:none;width:16px;height:16px;border-radius:50%;background:#0788c4;margin-top:-5px;pointer-events:auto;cursor:grab}
.garden-timeline input:active::-webkit-slider-thumb{cursor:grabbing}
.garden-timeline .dates{margin:0 18px;position:relative;font-size:clamp(10px,1.3cqw,13px);line-height:13px}
.garden-timeline .dates span{position:absolute;transform:translateX(-50%);white-space:nowrap}
.garden-timeline .marks{position:absolute;inset:15px 8px auto;pointer-events:none}
.garden-timeline .marks i{position:absolute;width:1px;height:5px;background:var(--garden-tick,#7896ac)}
.garden-timeline .marks i.day{height:11px;background:currentColor}
@container(max-width:670px){.garden-timeline .dates span:nth-of-type(even){top:13px}}
`;
document.head.appendChild(style);
document.documentElement.classList.add('garden-focus');

// The original control uses frame indices. Use elapsed hours for equal day spacing
// and snap to the closest published frame, including after the 3 h to 6 h change.
const timeline=document.createElement('div');
timeline.className='garden-timeline';
const range=document.createElement('input');
range.setAttribute('aria-label','UTC');
range.type='range';range.min='0';range.step='1';
const dates=document.createElement('div');
dates.className='dates';
const marks=document.createElement('div');
marks.className='marks';
marks.setAttribute('aria-hidden','true');
const legend=document.createElement('div');
legend.className='garden-legend';
timeline.append(legend,range,marks,dates);

// Positions and labels on the WXCharts ECMWF European 2 m anomaly scale.
// The intervals are non-linear. Preserve the source colour strip and credits.
const showFahrenheit=/* garden fahrenheit */false;
function scaleRow(unit,ticks){
    const row=document.createElement('div');
    row.className=unit==='°C'?'celsius':'fahrenheit';
    row.textContent=unit;
    for(const [x,value] of ticks){
        const label=document.createElement('span');
        label.style.left=(x/1125*100)+'%';
        label.textContent=value;
        row.appendChild(label);
    }
    return row;
}
function prepareLegend(image){
    // Retain the last valid layout through partial loads, including a new image element.
    if(!image.complete||!image.naturalWidth)return;
    const known=image.naturalWidth===1125 && image.naturalHeight===787 &&
        image.currentSrc.includes('/ecmwf_op/europe/2mtemp_anom/');
    if(!known){
        if(legend.childElementCount)legend.replaceChildren();
        document.documentElement.classList.remove('garden-scale');
        return;
    }
    if(legend.childElementCount)return;
    const bar=document.createElement('canvas');
    bar.width=1107;bar.height=5;
    const context=bar.getContext('2d');
    if(!context)return;
    context.drawImage(image,18,765,1107,5,0,0,1107,5);
    if(showFahrenheit)legend.appendChild(scaleRow('°F',[
        [38,-57],[106,-47],[206,-32],[282,-22],[354,-16],[417,-11],[478,-9],
        [529,-4],[584,0],[640,4],[696,8],[763,13],[846,18],[917,25],[996,36],[1064,46]
    ]));
    legend.append(bar,scaleRow('°C',[
        [32,-32],[70,-29],[108,-26],[146,-23],[183,-20],[220,-17],[259,-14],[297,-11.5],
        [334,-10],[368,-8.5],[406,-7],[444,-5.5],[481,-4],[519,-2.5],[557,-1],[592,0.5],
        [630,2],[668,3.5],[706,5],[743,6.5],[781,8],[818,9.5],[860,11],[898,13],
        [936,16],[973,19],[1011,22],[1049,25],[1101,31.5]
    ]));
    document.documentElement.classList.add('garden-scale');
}
let terms=[],start=0,source=null,observed=null;
function show(index){
    const hour=terms[index];
    if(hour===undefined)return;
    range.value=hour;
    const time=new Date(start+hour*3600000);
    range.title=time.getUTCDate()+'.'+(time.getUTCMonth()+1)+'. '+time.toISOString().slice(11,16)+' UTC';
    range.setAttribute('aria-valuetext',range.title);
}
function select(index){
    show(index);
    if(!source||Number(source.value)===index)return;
    source.value=index;
    for(const name of ['sl-input','sl-change'])source.dispatchEvent(new CustomEvent(name,{bubbles:true}));
}
range.addEventListener('input',()=>{
    const hours=Number(range.value);
    const nearest=terms.reduce((best,h,i)=>Math.abs(h-hours)<Math.abs(terms[best]-hours)?i:best,0);
    select(nearest);
});
range.addEventListener('keydown',e=>{
    const delta={ArrowLeft:-1,ArrowDown:-1,ArrowRight:1,ArrowUp:1}[e.key];
    if(!delta)return;
    e.preventDefault();e.stopPropagation();
    select(Math.max(0,Math.min(terms.length-1,Number(source.value)+delta)));
});

let reportedLeft;
function update(){
    const image=document.querySelector('.content:is(.map,.meteo) .map-image');
    const slider=document.querySelector('.content:is(.map,.meteo) .slider-container');
    const original=slider?.querySelector('sl-range.slider');
    const run=image?.src.match(/\/(\d{4}-\d{2}-\d{2}T[\d:]+Z)\/\d{4}-\d{2}-\d{2}T/);
    if(!original||!run||!image.clientWidth||!image.clientHeight)return;
    const timestamp=Date.parse(run[1]);
    if(!Number.isFinite(timestamp))return;
    if(observed!==image){
        if(observed)resize.unobserve(observed);
        resize.observe(image);observed=image;
    }
    if(source!==original||start!==timestamp||terms.length!==Number(original.max)+1){
        const hours=Array.from(document.querySelectorAll('.dtg-buttons-wrapper button'),b=>Number(b.textContent));
        if(hours.length<2||hours.length!==Number(original.max)+1||hours[0]!==0||
           hours.some((h,i)=>!Number.isFinite(h)||(i&&h<=hours[i-1])))return;
        terms=hours;start=timestamp;source=original;
        const max=terms[terms.length-1];
        range.max=max;
        // Position each published frame on the same axis as the centre of the thumb.
        marks.replaceChildren();
        for(const hour of terms){
            const tick=document.createElement('i');
            tick.style.left=(100*hour/max)+'%';
            if(hour%24===12)tick.className='day';
            marks.appendChild(tick);
        }
        dates.replaceChildren();
        for(let hour=0;hour<=max;hour+=24){
            const date=new Date(start+hour*3600000);
            const label=document.createElement('span');
            label.textContent=date.getUTCDate()+'.'+(date.getUTCMonth()+1)+'.';
            label.style.left=(100*hour/max)+'%';
            dates.appendChild(label);
        }
    }
    // WXCharts scrubs on mouse movement anywhere in its slider container.
    // Keep our thumb-only control outside that event path.
    if(!timeline.isConnected)document.body.appendChild(timeline);
    slider.classList.add('garden-ready');
    const bounds=image.getBoundingClientRect();
    // The WPF heading follows the map, including the side margins on wide windows.
    if(bounds.left!==reportedLeft && image.naturalWidth && window.innerWidth){
        reportedLeft=bounds.left;
        window.chrome?.webview?.postMessage(bounds.left/window.innerWidth);
    }
    timeline.style.left=bounds.left+'px';
    timeline.style.width=bounds.width+'px';
    prepareLegend(image);
    // The clipped Fahrenheit strip still occupies layout space in the source image.
    const extra=bounds.width<=670?13:0;
    const reserve=41+extra+(legend.childElementCount ? legend.offsetHeight-bounds.height*47/787 : 4);
    const root=document.documentElement;
    const previous=parseFloat(root.style.getPropertyValue("--garden-reserve"));
    if(!Number.isFinite(previous)||Math.abs(previous-reserve)>0.8){
        root.style.setProperty("--garden-reserve",Math.max(0,reserve)+"px");
        schedule();
    }
    const mapBottom=legend.childElementCount
        ? bounds.top+bounds.height*740/787+legend.offsetHeight : bounds.bottom+4;
    timeline.style.top=mapBottom+'px';
    dates.style.marginInline=Math.max(8,18-bounds.left)+'px';
    show(Number(source.value));
}
let pending=false;
function schedule(){
    if(pending)return;
    pending=true;
    requestAnimationFrame(()=>{pending=false;update()});
}
const resize=new ResizeObserver(schedule);
resize.observe(document.documentElement);
new MutationObserver(schedule).observe(document.body,{subtree:true,childList:true,attributes:true,attributeFilter:['src','max']});
document.addEventListener('load',schedule,true);
window.dispatchEvent(new Event('resize'));
schedule();
}
if(document.readyState==='loading')document.addEventListener('DOMContentLoaded',setup,{once:true});
else setup();
})()
