-- Player decisions are resolved only against this room's simulation.
return function(c,int,model)
local R={}
local floor,min,max=math.floor,math.min,math.max
local function fee(w,index)
    return floor(max(15000,.06*((w.turnover or {})[tostring(index)] or 0)))
end
local function enemies(w,id,x)
    if not int(x,1,w.people) or x==id or w.firms[x].closed then return false end
    local s=w.firms[id]
    return (not s.team or s.team~=w.firms[x].team) and ((s.truces or {})[tostring(x)] or 0)<=w.month
end
function R.command(w,id,s,op,x,y)
    if w.people<2 then return nil end
    s.drives=s.drives or {}
    if op=="Shield" then
        s.loyal,s.guard=x==true,y==true
        return "Условия защиты изменены"
    elseif op=="Halt" and int(x,1,#c.Niches) then
        s.drives[tostring(x)]=nil
        return "Кампания остановлена"
    end
    if w.month<12 or (s.curb or 0)>w.month then return nil end
    if op=="Push" and int(x,1,#c.Niches) then
        local n=c.Niches[x]
        local count,have=0,false
        for _ in pairs(s.drives) do count=count+1 end
        for _,m in ipairs(s.models) do if not m.off and m.home==n.Home then have=true end end
        if n.From>w.month or (n.Only and n.Only~=w.mode) or count>=2 or s.drives[tostring(x)] or not have or fee(w,x)>s.cash then
            return "Проверьте доступность рынка, модель и бюджет двух кампаний"
        end
        s.drives[tostring(x)]=w.month+6
        return "Продвижение на полгода началось"
    end
    if not enemies(w,id,x) then return nil end
    local target=w.firms[x]
    if op=="Poach" then
        local key=y==true and "researchers" or "engineers"
        local n=math.round(target[key]*.2)
        local cost=floor(n*c.Months[w.month+1].Wage*(y==true and c.Senior or 1)*8+.25*target.income)
        if target[key]<5 or (s.recruit or 0)>w.month or (target.rest or 0)>w.month or cost>s.cash then return "Набор пока недоступен" end
        s.cash,s.recruit,target.rest=s.cash-cost,w.month+3,w.month+6
        if target.loyal then n=floor(n*.3) end
        s[key],target[key]=s[key]+n,target[key]-n
        if n>0 and y==true then
            for k,v in pairs(target.insight or {}) do
                local own=s.insight[k] or 0
                s.insight[k]=own+.33*max(0,v-own)
            end
        elseif n>0 and target.project and target.project.left>0 and not target.project.lag then
            target.project.left,target.project.months,target.project.lag=target.project.left+1,target.project.months+1,true
        end
        target.news=s.name.." нанимает ваших сотрудников. Перешло "..n
        return "Перешло сотрудников   ·   "..n
    elseif op=="Distil" and int(y,1,#target.models) then
        local m,p=target.models[y],s.project
        if m.off or m.home~=0 or m.open or m.owner or not p or p.left<=0 or p.echo or (target.alert or 0)>w.month then
            return "Нужны активное обучение и закрытая облачная модель соперника"
        end
        local cost=max(50000,floor(.12*(p.work or 0)*w.quote))
        if cost>s.cash then return "Недостаточно денег" end
        local own=model(c,p.design,w.bends,1,p.gift)
        local teacher=model(c,m.design,w.bends,m.done or 1,m.gift)
        local lift,sum={},0
        for k,g in ipairs(teacher) do lift[k]=math.round(.25*max(0,g-own[k])) sum=sum+lift[k] end
        if sum==0 then return "Модель уже знает всё, чему можно научиться" end
        target.alert,s.cash,target.cash=w.month+6,s.cash-cost,target.cash+cost
        p.echo=true
        s.echo={target=x,lift=lift,roll=math.random()}
        return "Результат станет известен через месяц"
    elseif op=="Accuse" then
        local cost=max(50000,floor(s.income/2))
        if s.cash<cost or (target.reprieve or 0)>w.month then return "Проверьте бюджет и срок проверки" end
        local second,voters=0,0
        for i,f in ipairs(w.firms) do
            if i~=x and not f.closed then
                second=max(second,f.standing)
                if i<=w.people and (not f.team or f.team~=target.team) then voters=voters+1 end
            end
        end
        if not w.vote and target.standing>=second*1.55 then w.vote={target=x,untilMonth=w.month+3,signed={}} end
        local v=w.vote
        if not v or v.target~=x or table.find(v.signed,id) then return "Подписать жалобу нельзя" end
        s.cash=s.cash-cost
        table.insert(v.signed,id)
        if #v.signed>voters/2 then
            w.vote=nil
            target.curb,target.reprieve,target.drives=w.month+12,w.month+24,{}
            target.news="Начата антимонопольная проверка на 12 месяцев"
            return "Жалоба принята большинством"
        end
        return "Подпись учтена"
    end
end
function R.month(w)
    if w.vote and w.vote.untilMonth<=w.month then w.vote=nil end
    for i=1,w.people do
        local s=w.firms[i]
        if s.echo then
            local t,p=w.firms[s.echo.target],s.project
            if s.echo.roll<(t.guard and .8 or .35) then
                local fine=2*max(50000,floor(.02*s.cash))
                s.trust,s.cash,t.cash=max(0,s.trust-.12),s.cash-fine,t.cash+fine
                s.news,t.news="Штраф за обучение на чужих ответах   ·   "..fine,"Получена компенсация   ·   "..fine
            elseif p and p.echo and p.left>0 then
                for k,v in ipairs(s.echo.lift) do p.gift[k]=p.gift[k]+v end
                local _,scores=model(c,p.design,w.bends,1,p.gift)
                p.scores=scores
                s.news="Получены новые знания из ответов конкурента"
            end
            s.echo=nil
        end
    end
end
function R.bill(w,s)
    local total=0
    for k,last in pairs(s.drives or {}) do
        total=total+fee(w,tonumber(k))
        if w.month>=last then s.drives[k]=nil end
    end
    return total
end
return R
end
