-- Workshop, research and model licences. All indices into private collections are validated here.
return function(c,settings,studies,C,preview,launch,model,int)
local W={}
local min,max=math.min,math.max
local function initialise(s)
    s.trials=s.trials or {}
    s.insight=s.insight or {}
    s.line=s.line or {}
    s.rescue=s.rescue or 0
    s.fund=s.fund or 0
end
local function publish(w,s,x)
    if not s.known[x.Code] or x.From<=w.month or w.public[x.Code] then return false end
    w.public[x.Code]=true
    for _,other in ipairs(w.firms) do other.known[x.Code]=true end
    s.fame=s.fame+1
    s.trust=min(1,s.trust+.03)
    return true
end
local function available(s,x)
    if s.known[x.Code] then return false end
    for _,code in ipairs(x.After) do if not s.known[code] then return false end end
    return true
end
function W.research(w,s,stats)
    initialise(s)
    w.public=w.public or {}
    for code in pairs(w.public) do s.known[code]=true end
    if s.fund>0 then s.researchers=math.clamp(math.floor(s.income*s.fund/(stats.Wage*c.Senior)),1,5000) end
    local left=s.researchers
    for i=#s.trials,1,-1 do
        local t=s.trials[i]
        local use=min(t.need*.5,t.need-t.done,max(0,left-s.researchers*.5))
        t.done=t.done+use left=left-use
        if t.done>=t.need-1e-9 then
            local k=tostring(t.knob)
            s.insight[k]=1-(1-(s.insight[k] or 0))*.35
            table.remove(s.trials,i)
        end
    end
    if s.helper and not s.study then
        local best=math.huge
        for i,x in ipairs(studies) do
            if x.From>w.month and x.Cost<best and available(s,x) then
                best,s.study,s.progress=x.Cost,i,0
            end
        end
    end
    if s.study then
        local x=studies[s.study]
        s.progress=s.progress+left/(stats.Folk*6*x.Cost)
        if s.progress>=1 or w.month>=x.From or s.known[x.Code] then
            local first=not s.known[x.Code] and w.month<x.From
            s.known[x.Code]=true s.study=nil
            if first then
                for _,p in ipairs(x.Sharp) do
                    local key=tostring(p.Item1+1)
                    s.insight[key]=max(s.insight[key] or 0,p.Item2)
                end
                if s.helper and not s.hide then publish(w,s,x) end
            end
        end
    end
    for _,x in ipairs(studies) do if x.From<=w.month then s.known[x.Code]=true end end
end
local function follow(w,s,op,i,v)
    if not int(i,1,#s.models) or s.side then return "Выберите модель и освободите вторую команду" end
    local m=s.models[i]
    local a=table.clone(m.design)
    local scale=.12
    if op=="Make" then
        if a[1]<1 or m.owner or m.home~=0 or not int(v,0,4) then return "Нужна своя облачная модель" end
        a[1],a[31]=max(0,a[1]-30),v
        scale=.42
    elseif op=="Tune" then
        if not int(v,1,11) or m.scores[v]<=0 or (m.tunes or 0)>=3 then return "Навык недоступен или достигнут предел дообучений" end
    elseif op=="Recast" then
        if type(v)~="table" then return "Выберите новую форму" end
        for k=1,3 do
            if not int(v[k],0,#settings[k+28].Levels-1) then return "Проверьте параметры формы" end
            a[k+28]=v[k]
        end
        if a[29]==m.design[29] and a[30]==m.design[30] and a[31]==m.home then return "Форма не изменилась" end
        scale=.015
    elseif op=="Update" then
        if m.owner or m.kind or m.updated or w.month-m.out<8 then return "Обновление оригинала доступно один раз спустя 8 месяцев" end
        scale=.2
    else return "Неверное задание" end
    for k=29,31 do
        if a[k]~=m.design[k] and not C.allowed(s,k,a[k]) then return "Сначала изучите технологию" end
    end
    if w.mode==2 and a[31]==0 then return "Выберите устройство" end
    local p=preview(w,s,a)
    if p.device>(c.Months[w.month+1].Room[p.home] or math.huge) then return "Не помещается в устройство" end
    p.kind,p.base,p.owner,p.parent,p.tunes=op,i,m.owner,m.parent,m.tunes or 0
    p.royalty=m.royalty
    p.barred=table.clone(m.barred or {})
    if op~="Update" then p.gift=table.clone(m.gift) end
    p.done=m.done or 1
    local gain=58*.55^p.tunes
    if op=="Tune" then
        local weights,top={},0
        for _,q in ipairs(c.Asks[v]) do weights[q.Item1+1]=q.Item2 top=max(top,q.Item2) end
        for k,g in ipairs(p.gift) do
            p.gift[k]=g+(weights[k] and math.round(gain*(.5+.5*weights[k]/top)) or -math.round(gain*.12))
        end
        p.tunes=p.tunes+1
    elseif op=="Update" then
        p.done=min(1,p.done+.2)
        for k,g in ipairs({24,12,10,14,12,10,12,10,12,14,16}) do p.gift[k]=p.gift[k]+g end
    elseif op=="Make" then
        local teacher=model(c,m.design,w.bends,m.done or 1,m.gift)
        local student=model(c,a,w.bends,p.done,p.gift)
        for k,g in ipairs(teacher) do p.gift[k]=p.gift[k]+.42*max(0,g-student[k]) end
    end
    local _,scores=model(c,a,w.bends,p.done,p.gift)
    p.scores=scores
    p.months=max(1,math.ceil(p.months*scale))
    p.left,p.cost=p.months,math.ceil(p.cost*scale)
    if w.month+p.left>=c.Last or s.cash<p.cost then return "Проверьте бюджет и время до финала" end
    if op=="Update" then m.updated=true end
    s.cash,s.side=s.cash-p.cost,p
    return "Вторая команда приступила к работе"
end
local brands={"Орбита","Меридиан","Спектр","Полюс","Контур","Исток","Вектор","Кварц"}
function W.command(w,id,s,op,x,y,z,h)
    initialise(s)
    w.public=w.public or {}
    if op=="Make" or op=="Tune" or op=="Recast" or op=="Update" then
        return follow(w,s,op,x,y)
    elseif op=="Queue" then
        if x==0 then s.line={}
        elseif #s.line<40 and int(x,1,#s.models) and (y=="Tune" and int(z,1,11) or y=="Make" and int(z,0,4) or y=="Update") then
            table.insert(s.line,{base=x,kind=y,value=y~="Update" and z or 0})
        else return "Проверьте задание или длину очереди" end
        s.block=nil
    elseif op=="Second" and int(x,0,2) then s.rescue,s.ship=x,y==true
    elseif op=="Try" and int(x,2,#settings) then
        if not settings[x].Smooth or #s.trials>=5 or (s.insight[tostring(x)] or 0)>.95 then return "Опыт недоступен" end
        for _,t in ipairs(s.trials) do if t.knob==x then return "Опыт уже идёт" end end
        table.insert(s.trials,{knob=x,done=0,need=.3*c.Months[w.month+1].Folk})
    elseif op=="Publish" and int(x,1,#studies) then
        if not publish(w,s,studies[x]) then return "Работа уже опубликована или ещё не изучена" end
    elseif op=="Fund" and int(x,0,100) then s.fund=x/100
    elseif op=="Lab" then s.helper,s.hide=x==true,y==true
    elseif op=="Rename" and int(x,1,#brands) then
        for _,f in ipairs(w.firms) do if f.name==brands[x] then return "Название занято" end end
        s.name=brands[x]
    elseif op=="Wish" and int(x,1,#s.models) and int(y,0,3) and not s.models[x].owner then
        s.models[x].wish=y
    elseif op=="Sell" and (x==1 or x==2) and type(y)=="table" and int(z,0,3) then
        local p=if x==1 then s.project else s.side
        if not p or (p.owner and z>0) then return "Проверьте проект и лицензию" end
        local cost={}
        for i=1,4 do
            if not int(y[i],0,i==3 and 100 or 1000000) then return "Проверьте цены" end
            cost[i]=y[i]/(i==3 and 100 or 1)
        end
        p.prices,p.licence,p.auto=cost,z,h==true
    elseif op=="Equip" and int(x,1,#s.models) and int(y,1,#c.Kits) then
        local m=s.models[x]
        m.barred=m.barred or {}
        m.barred[c.Kits[y].Code]=if z==true then nil else true
    elseif op=="Take" and int(x,1,#w.firms) and x~=id and int(y,1,#w.firms[x].models) then
        local m=w.firms[x].models[y]
        if m.owner or (m.licence or (m.open and 3 or 0))<2 or #s.models>=200 then return "Лицензия не разрешает копирование" end
        for _,a in ipairs(s.models) do if a.owner==x and a.parent==y then return "Уже в библиотеке" end end
        local copy=table.clone(m)
        for _,key in ipairs({"prices","design","gift","scores","barred"}) do copy[key]=table.clone(m[key] or {}) end
        copy.name,copy.owner,copy.parent=m.name.." · "..s.name,x,y
        copy.shares,copy.clients,copy.income,copy.total,copy.buzz={},0,0,0,0
        copy.off,copy.open,copy.licence,copy.out,copy.wish=w.mode==2 and copy.home==0,false,0,w.month,nil
        table.insert(s.models,copy)
    else return nil end
    return "Выполнено"
end
function W.step(w,s)
    if s.side and s.side.left>0 then s.side.left=s.side.left-1 end
    if s.side and s.side.left==0 and (s.ship or s.side.auto or s.auto or s.away) then launch(w,s,false,true) end
    if s.project and s.project.left==0 and s.project.auto then launch(w,s,false) end
    if not s.side and #s.line>0 then
        local q=s.line[1]
        s.block=follow(w,s,q.kind,q.base,q.value)
        if s.side or s.rescue==1 then table.remove(s.line,1) s.block=nil
        elseif s.rescue==2 then s.line={} end
    end
end
return W
end
