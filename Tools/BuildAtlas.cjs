// Run from the repository root with a local input directory. See Docs/Markets10.md.
const fs=require("fs"),dir=process.argv[2]+"/",t=require(dir+"states.json"),e=require(dir+"eia.json").response.data,sales=require(dir+"sales.json").response.data;
const names="AL Алабама|AK Аляска|AZ Аризона|CO Колорадо|FL Флорида|GA Джорджия|IN Индиана|KS Канзас|ME Мэн|MA Массачусетс|MN Миннесота|NJ Нью-Джерси|NC Северная Каролина|ND Северная Дакота|OK Оклахома|PA Пенсильвания|SD Южная Дакота|TX Техас|WY Вайоминг|CT Коннектикут|MO Миссури|WV Западная Вирджиния|IL Иллинойс|NM Нью-Мексико|AR Арканзас|CA Калифорния|DE Делавэр|DC Округ Колумбия|HI Гавайи|IA Айова|KY Кентукки|MD Мэриленд|MI Мичиган|MS Миссисипи|MT Монтана|NH Нью-Гэмпшир|NY Нью-Йорк|OH Огайо|OR Орегон|TN Теннесси|UT Юта|VA Вирджиния|WA Вашингтон|WI Висконсин|NE Небраска|SC Южная Каролина|ID Айдахо|NV Невада|VT Вермонт|LA Луизиана|RI Род-Айленд".split('|');
let arcs=t.arcs.map(a=>{let x=0,y=0;return a.map(([dx,dy])=>[x+=dx,y+=dy].map((v,i)=>Math.round((v*t.transform.scale[i]+t.transform.translate[i])*10)))});
let map=[],data=[];
for(let i of [41,17,38,...names.map((_,i)=>i).filter(i=>![41,17,38].includes(i))]){
 let code=names[i].slice(0,2),g=t.objects.states.geometries[i],prices=e.filter(x=>x.stateid==code).sort((a,b)=>a.period-b.period);
 if(prices.length!=6||prices[0].stateDescription!=g.properties.name)throw new Error("Check state order and coverage for "+code);
 data.push([code,names[i].slice(3),Math.round(sales.find(x=>x.stateid==code).sales),...prices.map(x=>Math.round(x.price*100))].join('|'));
 let polys=(g.type=="Polygon"?[g.arcs]:g.arcs).map(([ring])=>ring.flatMap(k=>(k<0?arcs[~k].slice().reverse():arcs[k]).slice(0,-1))).filter(p=>p.length>2);
 map.push(polys);
}
fs.writeFileSync("Domain/States.txt",data.join("\n")+"\n");
fs.writeFileSync("Game/Atlas.txt",JSON.stringify(map));
