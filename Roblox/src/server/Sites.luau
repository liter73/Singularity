-- The starting office is implicit in legacy profiles. s.pf and s.tb include connected racks everywhere.
return function(c,int)
local S={}
local min,max,floor=math.min,math.max,math.floor
local function resale(w,b) return floor(b.paid*.62*.85^((w.month-b.since)/12)) end
local function available(w,index)
    local free=c.Months[w.month+1].Grid[index]
    for _,other in ipairs(w.firms) do
        if not other.closed then
            for _,p in ipairs(other.sites or {}) do
                if p.state==index and not p.hall then free=free-p.mw-(p.work and p.work.add or 0) end
            end
        end
    end
    return free
end
local function build(w,s,p,add,level)
    local x=c.States[p.state]
    local stats=c.Months[w.month+1]
    local tech=c.Standards[level]
    if p.work or tech.From>w.month then return "Работы уже идут или охлаждение ещё не доступно" end
    local wait=stats.Wait[p.state]
    local months,cost
    if p.hall then
        if level>2 or add<=0 or p.mw+add>2 then return "Зал до 2 МВт с воздухом или водяным охлаждением" end
        months,cost=p.mw>0 and 1 or 2,0
    elseif add==0 then
        months=3+math.round(min(5,p.mw/120))
        cost=p.mw*(tech.Refit-.5*c.Standards[p.cooling].Refit)
    else
        if (p.mw==0 and add<5) or add>available(w,p.state) then return "Проверьте размер и свободную мощность штата" end
        months=(p.mw==0 and 8 or 5)+math.round(wait*(p.mw==0 and .8 or .5)+min(4,add/200))
        cost=add*(stats.Construction*x.Build+tech.Extra)
    end
    if cost/months>s.cash or w.month+months>=c.Last then return "Проверьте первый платёж и срок работ" end
    p.work={due=w.month+months,add=add,level=level,bill=floor(cost/months)}
    return "Работы начались"
end
local function install(w,s,p,index,n,old)
    local m=c.Machines[index]
    local paid=c.Months[w.month+1].Prices[index]*n
    local refund=old and resale(w,old) or 0
    local previous=old and c.Machines[old.machine]
    local count=old and old.count or 0
    local kw=m.KW*n-(previous and previous.KW*count or 0)
    local pf=m.PF*n-(previous and previous.PF*count or 0)
    local tb=m.TB*n-(previous and previous.TB*count or 0)
    if p.mw<=0 or m.From>w.month or m.Cooling>=p.cooling or p.kw+kw>p.mw*1000+.0001 or paid-refund>s.cash
        or (previous and index<=old.machine) or ((s.curb or 0)>w.month and n>5000) then
        return "Проверьте бюджет, охлаждение, поколение и свободную мощность"
    end
    s.cash,s.pf,s.tb=s.cash-paid+refund,s.pf+pf,s.tb+tb
    p.kw,p.pf,p.tb=p.kw+kw,p.pf+pf,p.tb+tb
    if old then table.remove(p.racks,1) end
    local last=p.racks[#p.racks]
    if last and last.machine==index and last.since==w.month then
        last.paid,last.count=last.paid+paid,last.count+n
    else table.insert(p.racks,{machine=index,since=w.month,paid=paid,count=n}) end
    return "Серверы подключены"
end
function S.command(w,s,op,x,y,z,h)
    s.sites=s.sites or {}
    local p=int(x,1,#s.sites) and s.sites[x]
    if op=="Found" and int(x,1,#c.States) and int(y,1,10000) and int(z,1,#c.Standards) then
        local hall=h==true
        for _,q in ipairs(s.sites) do if q.state==x and q.hall==hall then return "Площадка уже существует" end end
        local site={state=x,hall=hall,mw=0,kw=0,pf=0,tb=0,cooling=z,racks={}}
        local note=build(w,s,site,y/10,z)
        if site.work then table.insert(s.sites,site) end
        return note
    elseif op=="Expand" and x~=nil then
        if p and int(y,1,10000) then return build(w,s,p,y/10,p.cooling) end
        return "Выберите площадку"
    elseif op=="Refit" and x~=nil then
        if p and not p.hall and p.cooling<#c.Standards then return build(w,s,p,0,p.cooling+1) end
        return "Модернизация недоступна"
    elseif op=="Abandon" and p and p.work then
        p.work=nil
        if p.mw==0 then table.remove(s.sites,x) end
    elseif op=="Leave" and p and not p.work then
        if s.pf-p.pf<=(s.given or 0)+(s.export or 0) then return "Мощность связана договором" end
        local worth=p.hall and 0 or floor(p.mw*c.Months[w.month+1].Construction*c.States[p.state].Build*.35)
        for _,b in ipairs(p.racks) do worth=worth+resale(w,b) end
        s.cash,s.pf,s.tb=s.cash+worth,s.pf-p.pf,s.tb-p.tb
        table.remove(s.sites,x)
    elseif op=="Fill" and y~=nil then
        if p and int(y,1,#c.Machines) and int(z,1,10000) then return install(w,s,p,y,z) end
        return "Проверьте количество серверов"
    elseif op=="Swap" and p and p.racks[1] and int(y,1,#c.Machines) then
        return install(w,s,p,y,p.racks[1].count,p.racks[1])
    elseif op=="Lend" and int(x,0,(s.curb or 0)>w.month and 5000 or 10000) then
        s.boost=x
    elseif op=="Give" and int(x,1,10000) and (y==6 or y==12 or y==24) and not s.given then
        local spare=max(0,min(s.pf-(s.export or 0),s.pf+s.rent+s.lease-(s.export or 0)-s.busy*1.15)*(s.busy>0 and 1 or .9))
        if x>spare then return "Мощность нужна клиентам" end
        s.given,s.returnAt,s.payment=x,w.month+y,floor(w.quote*.85*x)
    else return nil end
    return "Выполнено"
end
function S.cost(w,s)
    local bill=0
    for _,p in ipairs(s.sites or {}) do
        local state=c.States[p.state]
        local level=c.Standards[p.cooling]
        bill=bill+p.kw*(level.Base+level.Slope*max(0,state.Mean-4))*c.Hours*state.Tariff/100
        if p.hall then bill=bill+p.mw*1000*c.HallFee end
        if p.work then
            bill=bill+p.work.bill
            if p.work.due<=w.month then p.mw,p.cooling,p.work=p.mw+p.work.add,p.work.level,nil end
        end
    end
    if s.given then
        bill=bill-s.payment
        if s.returnAt<=w.month then s.given,s.returnAt,s.payment=nil,nil,nil end
    end
    return bill
end
return S
end
