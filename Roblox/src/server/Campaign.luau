-- Native monthly simulation. No services, clocks or purchases here.
local Pacts=if script then require(script.Parent.Pacts) else require("./Pacts")
local Sites=if script then require(script.Parent.Sites) else require("./Sites")
local Rivalry=if script then require(script.Parent.Rivalry) else require("./Rivalry")
local Workshop=if script then require(script.Parent.Workshop) else require("./Workshop")
return function(c,settings,studies,model,market)
local C={}
local min,max,floor=math.min,math.max,math.floor
local function int(n,a,b) return type(n)=="number" and n>=a and n<=b and n%1==0 end
local sites,rivalry=Sites(c,int),Rivalry(c,int,model)
local function power(s) return max(.001,s.pf+s.rent+s.lease-(s.given or 0)+(s.import or 0)-(s.export or 0)) end
local function average(t,last)
    local v=0
    for i=max(1,#t-last+1),#t do v=v+t[i] end
    return v/max(1,min(last,#t))
end
local pacts=Pacts(c,studies,int,average)
local function addFirm(w,name,cash,state,bot)
    local s={name=name,cash=cash,home=state,bot=bot,models={},sales={},history={},known={},owned=1,
        engineers=5,researchers=4,trust=.3,pf=1,tb=.128,kw=3.5,cooling=1,rent=0,capacity=30,
        income=0,clients=0,busy=0,expense=0,standing=12000000,late=0,round=-9,auto=false,shield=false,
        fame=0,train=.65,projects=0,lease=0,untilMonth=0,rate=0}
    if w.mode==2 and not bot then s.known={llama=true,pocket=true,distil=true} end
    for _,x in ipairs(studies) do if x.From<=w.month then s.known[x.Code]=true end end
    table.insert(w.firms,s)
    return s
end
local function arrive(w)
    for i,b in ipairs(c.Rivals) do
        if b.From<=w.month and not w.active[b.Name] then
            local at=1
            for j,state in ipairs(c.States) do if state.Code==b.Home then at=j end end
            addFirm(w,b.Name,b.Cash,at,i)
            w.active[b.Name]=true
        end
    end
end
function C.allowed(s,k,v)
    local gate=settings[k].Gates[v+1]
    return gate and (gate<0 or s.known[studies[gate+1].Code])
end
function C.suggest(w,s,target)
    local a={}
    for i,k in ipairs(settings) do a[i]=k.Start end
    local aim=c.Niches[target] or c.Niches[1]
    local power=power(s)+(s.boost or 0)
    a[1]=math.clamp(40+floor(13*math.log(max(1,power))),0,c.SizeSteps)
    a[2]=min(8,6+floor((a[1]-40)/25))
    a[6]=min(6,2+floor((a[1]-40)/45))
    a[12],a[18],a[28]=6,6,5
    a[13],a[14],a[15],a[16],a[17]=8,9,5,4,8
    if aim.Needs[4]>0 then a[16],a[15]=10,2 end
    if aim.Needs[3]>0 then a[15]=9 end
    local function try(i,v) if C.allowed(s,i,v) then a[i]=v end end
    try(21,1) try(22,2) try(29,2)
    if s.cash>8000000 then try(24,4) try(26,5) try(27,4) end
    if aim.Needs[8]>0 then try(7,3) elseif aim.Needs[7]>0 then try(7,2) elseif aim.Needs[6]>0 then try(7,1) end
    if aim.Needs[9]>0 then try(8,1) end
    if aim.Needs[10]>0 then try(9,1) end
    if aim.Needs[11]>0 then try(10,1) end
    try(31,aim.Home)
    if w.mode==2 and not s.bot and a[31]==0 then a[31]=4 end
    for i,v in ipairs(a) do if not C.allowed(s,i,v) then a[i]=settings[i].Start end end
    if s.insight and w.bends then
        for key,confidence in pairs(s.insight) do
            local k=tonumber(key)
            local level=math.clamp(a[k]+math.round(2*w.bends[k]*confidence),0,#settings[k].Levels-1)
            if C.allowed(s,k,level) then a[k]=level end
        end
    end
    return a
end
local function preview(w,s,a)
    local gift=table.create(11,0)
    local work,load,risk,memory,library=1,1,1,1,1
    for _,x in ipairs(studies) do
        if s.known[x.Code] then
            work,load,risk,memory,library=work*x.Work,load*x.Load,risk*x.Risk,memory*x.Memory,library*x.Library
            for _,p in ipairs(x.Gain) do gift[p.Item1+1]=gift[p.Item1+1]+p.Item2 end
        end
    end
    local _,scores,need=model(c,a,w.bends,1,gift)
    local scale=c.Sizes[a[1]+1]
    local power=power(s)*s.train+(s.boost or 0)
    local months=math.ceil(max(1,scale.Read+1,(need.Work+need.Drill)*work/power,scale.Team/max(1,s.engineers)))
    return {work=need.Work,basePower=power,minimum=max(1,scale.Read+1,math.ceil(scale.Team/max(1,s.engineers))),design=a,gift=gift,scores=scores,cost=math.ceil(need.Money+scale.Size*9000),device=need.Device,
        speed=a[31]==0 and need.Speed or min(140,(a[30]==1 and 40 or 26)*c.Months[w.month+1].Room[a[31]]/max(.01,need.Device)),
        home=a[31],load=need.Load*load,risk=need.Risk*risk,memory=need.Memory*memory,care=a[28],
        texts=need.Texts,library=40*math.exp(.7*w.month/12)*library,months=months,left=months}
end
function C.preview(w,s,a)
    if type(a)~="table" or #a~=#settings then return nil end
    local clean={}
    for i,k in ipairs(settings) do
        local v=a[i]
        if not int(v,0,#k.Levels-1) or not C.allowed(s,i,v) then return nil end
        clean[i]=v
    end
    if clean[13]+clean[14]+clean[15]+clean[16]+clean[17]==0 then return nil end
    return preview(w,s,clean)
end
local function prices(pay,open)
    local x=pay/100*(open and .7 or 1)
    return {12*x,8*x,min(.9,.58*x),5*x}
end
local function launch(w,s,loud,side)
    local p=if side then s.side else s.project
    if not p or p.left>0 then return "Обучение ещё не завершено" end
    local spend=loud and floor(25000*math.exp(.3*w.month/12)+s.income*.5) or 0
    if spend>0 and s.cash<spend then return "Недостаточно денег на показ" end
    s.cash=s.cash-spend
    p.buzz=loud and 1 or 0
    p.licence=if w.mode==1 and not s.bot and not p.owner then (p.licence==2 and 2 or 3) else p.licence or 0
    p.open=p.licence>0
    p.prices=p.prices or prices(s.bot and c.Rivals[s.bot].Price*100 or 100,p.open)
    p.shares,p.total,p.clients,p.income,p.out={},0,0,0,w.month
    s.projects=s.projects+1
    p.name=(s.bot and c.Rivals[s.bot].Brand or "Атлас").." "..s.projects
    table.insert(s.models,p)
    if side then s.side=nil else
        s.project=nil s.boost=0
        for _,old in ipairs(s.models) do
            if old.wish and not old.owner and old.wish>(old.licence or 0) then
                old.licence,old.open,old.wish=old.wish,true,nil
            end
        end
    end
    return "Выпущена модель «"..p.name.."»"
end
local function value(s)
    local best,fans=0,0
    for _,m in ipairs(s.models) do
        for _,v in ipairs(m.scores) do best=max(best,v) end
        if m.open then fans=fans+m.clients end
    end
    return floor((1+.03*min(15,s.fame))*(12000000+average(s.sales,3)*144+max(0,best-200)^2.6*3+fans*150))
end
local function buy(w,s,i)
    local m=c.Machines[i]
    if m.From>w.month or m.Cooling>=s.cooling then return "Проверьте год выпуска и охлаждение" end
    local price=c.Months[w.month+1].Prices[i]
    if s.kw+m.KW>s.capacity then return "Расширьте площадку" end
    if s.cash<price then return "Недостаточно средств" end
    s.cash,s.kw,s.pf,s.tb=s.cash-price,s.kw+m.KW,s.pf+m.PF,s.tb+m.TB
    return "Сервер подключён"
end
local workshop=Workshop(c,settings,studies,C,preview,launch,model,int)
function C.command(w,id,op,x,y,z,h)
    local s=w.firms[id]
    if w.over or not s or s.bot or s.closed then return "Студия недоступна" end
    local response=workshop.command(w,id,s,op,x,y,z,h)
    if response then return response end
    response=pacts.command(w,id,s,op,x,y,z,h) or sites.command(w,s,op,x,y,z,h) or rivalry.command(w,id,s,op,x,y)
    if response then return response end
    if (s.curb or 0)>w.month and (op=="Rent" or op=="Sign") and int(x,5001,10000) then return "На время проверки доступно до 5000 ПФ" end
    if op=="Start" and not s.project then
        local p=C.preview(w,s,x)
        if not p then return "Проверьте настройки и открытые исследования" end
        if w.mode==2 and p.home==0 then return "Выберите устройство" end
        if p.device>(c.Months[w.month+1].Room[p.home] or math.huge) then return "Не помещается в устройство" end
        if p.memory>s.tb+.12*(s.rent+s.lease) then return "Не хватает видеопамяти" end
        if p.texts>p.library then return "Не хватает текстов" end
        if p.months+w.month>=c.Last then return "Не успеете до финала" end
        if p.cost>s.cash then return "Недостаточно денег на обучение" end
        s.cash,s.project=s.cash-p.cost,p
        return "Обучение началось"
    elseif op=="Hurryup" and s.project then
        local p=s.project
        local done=math.clamp((p.elapsed or (p.months-p.left))/p.months,0,1)
        if done<.2-1e-9 or p.left==0 then return "Нужно выполнить не менее 20 % работы" end
        local _,scores=model(c,p.design,w.bends,done,p.gift)
        p.scores,p.done,p.left=scores,done,0
        return "Обучение прервано. Проверьте характеристики перед выпуском"
    elseif op=="Launch" then return launch(w,s,x==true,y==2)
    elseif op=="Fill" and int(x,1,#c.Machines) then return buy(w,s,x)
    elseif op=="Expand" and not s.build then
        local state=c.States[s.home]
        local cost=floor(120000*state.Build)
        if cost>s.cash then return "Не хватает денег" end
        s.build,s.cash=w.month+state.Wait,s.cash-cost
    elseif op=="Refit" and s.cooling<#c.Standards then
        local nextLevel=c.Standards[s.cooling+1]
        if nextLevel.From>w.month or nextLevel.Refit>s.cash then return "Проверьте дату и бюджет" end
        s.cooling,s.cash=s.cooling+1,s.cash-nextLevel.Refit
    elseif op=="Rent" and int(x,0,10000) then s.rent=x
    elseif op=="Sign" and int(x,1,10000) and (y==6 or y==12 or y==24) and s.lease==0 then
        s.lease,s.untilMonth,s.rate=x,w.month+y,w.quote
    elseif op=="Divide" and int(x,10,90) then s.train=x/100
    elseif op=="Hire" and int(x,1,5000) and int(y,1,5000) then
        s.engineers,s.researchers=x,y
    elseif op=="Pursue" and int(x,1,#studies) then
        local item=studies[x]
        if s.known[item.Code] or s.study then return "Лаборатория занята или работа уже известна" end
        for _,dep in ipairs(item.After) do if not s.known[dep] then return "Сначала изучите "..dep end end
        s.study,s.progress=x,0
    elseif op=="Drop" then s.study=nil
    elseif op=="Raise" and w.mode~=3 and #s.models>0 and s.owned>=.2 and w.month-s.round>=9 and int(x,1,20) then
        local share=x/100
        s.cash,s.owned,s.round=s.cash+floor(value(s)*share/(1-share)),s.owned*(1-share),w.month
    elseif op=="Charge" and int(x,1,#s.models) and int(y,10,500) then
        local m=s.models[x]
        m.prices=prices(y,m.open)
    elseif op=="Withdraw" and int(x,1,#s.models) then s.models[x].off=y~=false
    elseif op=="Release" and int(x,1,#s.models) then
        local m=s.models[x]
        if m.owner then return "Права на модель принадлежат автору" end
        if y~=nil and not int(y,1,3) then return "Выберите открытую лицензию" end
        local licence=y or 3
        if licence<=(m.licence or 0) then return "Лицензию нельзя отозвать" end
        m.licence=licence m.open=true m.prices=prices(100,true)
    elseif op=="Direct" then s.auto=x==true
    else return "Сейчас это действие недоступно" end
    return "Выполнено"
end
local function automate(w,s)
    -- Invest a fraction of actual cash flow. Idle capacity is expensive, use short leases first.
    local surplus=max(0,s.cash-6*max(0,s.expense-s.income))
    local room=floor(min(.15*s.income,.04*surplus)/max(1,w.quote))
    s.rent=min(10000,room,max(0,math.ceil(s.busy*1.3-s.pf)+floor(room*.35)))
    if s.income>0 then
        local desired=floor(s.income*.09/c.Months[w.month+1].Wage)
        s.engineers=math.clamp(desired,5,5000)
    end
    if not s.bot and #s.models>0 then
        local lean=s.cash<12*max(0,s.expense-s.income) or s.cash<1150000
        if lean then
            local supported=math.floor((s.income+.025*max(0,s.cash))/c.Months[w.month+1].Wage*.65)
            s.engineers=math.clamp(supported-2,1,5)
            if (s.fund or 0)==0 then s.researchers=1 end
            if s.busy<s.pf then s.rent=0 end
        elseif (s.fund or 0)==0 then s.researchers=max(4,s.researchers) end
    end
    if w.mode~=3 and #s.models>0 and s.cash<8*max(0,s.expense-s.income)
        and s.owned>=.2 and w.month-s.round>=9 then
        s.cash,s.owned,s.round=s.cash+floor(value(s)*.12/.88),s.owned*.88,w.month
    end
    if s.project and s.project.left<=0 then launch(w,s,false) end
    if not s.project then
        local target=1
        local best=-1
        for i,n in ipairs(c.Niches) do
            if (not n.Only or n.Only==w.mode) and n.From<=w.month and
                (s.bot and n.Home==0 or not s.bot and (w.mode==2)==(n.Home>0)) then
                local points=n.Crowd*n.Budget
                if s.bot then
                    local taste=0
                    for j,v in ipairs(n.Needs) do taste=taste+v*c.Rivals[s.bot].Taste[j] end
                    points=points*taste
                end
                if points>best then best,target=points,i end
            end
        end
        local a=C.suggest(w,s,target)
        local p=preview(w,s,a)
        if p.cost<(s.bot and s.cash or surplus) and p.memory<=s.tb+.12*(s.rent+s.lease) and p.months+w.month<c.Last then
            s.cash,s.project=s.cash-p.cost,p
        end
    end
    if surplus>1500000 and (s.busy>s.pf*.5 or s.rent>s.pf) then
        if s.capacity<s.kw+15 and not s.build then s.build=w.month+6 s.cash=s.cash-120000 end
        for i=#c.Machines,1,-1 do
            local m=c.Machines[i]
            if m.From<=w.month and m.Cooling<s.cooling and c.Months[w.month+1].Prices[i]<surplus*.2 then buy(w,s,i) break end
        end
    end
end
function C.new(mode,purse,home,names)
    assert(int(mode,0,#c.Starts-1) and int(purse,1,3) and int(home,1,#c.States) and #names>=1 and #names<=4)
    local start=c.Starts[mode+1]
    local w={schema=c.Schema,month=start.From,mode=mode,people=#names,firms={},active={},quote=9000,scale=1,over=false}
    w.bends={}
    for i,k in ipairs(settings) do w.bends[i]=k.Smooth and (math.random()-.5)*.8 or 0 end
    for _,name in ipairs(names) do
        local s=addFirm(w,name,start.Purses[purse],home)
        if mode==4 then
            s.capacity,s.pf,s.kw,s.tb=300,25,65,3.2
            s.project=preview(w,s,C.suggest(w,s,7)) s.project.left=0
        end
    end
    arrive(w)
    return w
end
function C.winner(w)
    local top,name=-1,""
    local function score(label,v) if v>top then top,name=v,label end end
    local a,b=0,0
    for i,f in ipairs(w.firms) do
        if w.goal==2 and i<=w.people then
            if f.team==1 then a=a+f.standing else b=b+f.standing end
        elseif w.goal==3 and i<=w.people then a=a+f.standing/w.people
        elseif w.people==1 or i<=w.people or w.goal==3 then score(f.name,f.standing) end
    end
    if w.goal==2 then score("Синие",a) score("Рыжие",b) end
    if w.goal==3 then score("Игроки",a) end
    return top>0 and name or "Нет победителя"
end
function C.step(w)
    if w.over then return end
    w.month=w.month+1
    local month=w.month
    local stats=c.Months[month+1]
    local rented=0
    rivalry.month(w)
    for _,s in ipairs(w.firms) do
        if s.offer and (s.offer.untilMonth<=month or s.closed) then s.offer=nil end
        if not s.closed then
            if s.build and s.build<=month then s.capacity=s.capacity*4 s.build=nil end
            workshop.research(w,s,stats)
            workshop.step(w,s)
            if s.auto or s.bot or s.away then automate(w,s) end
            local p=s.project
            s.boostBill=0
            if p and p.left>0 then
                local boost=s.boost or 0
                local rate=1
                if not (s.auto or s.bot or s.away) and p.basePower then
                    rate=min(p.months/p.minimum,(power(s)*s.train+boost)/p.basePower)
                end
                p.elapsed=(p.elapsed or (p.months-p.left))+rate
                p.left=max(0,math.ceil(p.months-p.elapsed-1e-8))
                s.boostBill=boost*w.quote
                if p.left==0 then s.boost=0 end
            end
            rented=rented+s.rent+s.lease+s.boostBill/w.quote
            s.serve=power(s)*(((s.project and s.project.left>0) or (s.side and s.side.left>0)) and 1-s.train or 1)
        end
    end
    w.scale=math.clamp((#w.firms/8)^.9,w.people>1 and .25 or 1,1.6)
    market.clear(c,w)
    local living=0
    for i,s in ipairs(w.firms) do
        if not s.closed then
            local state,standard=c.States[s.home],c.Standards[s.cooling]
            local pue=standard.Base+standard.Slope*max(0,state.Mean-4)
            local power=s.kw*pue*c.Hours*state.Tariff/100
            local wages=(s.engineers+c.Senior*s.researchers)*stats.Wage*(s.loyal and 1.12 or 1)*(s.guard and 1.05 or 1)
            s.places=sites.cost(w,s)
            s.promotions=rivalry.bill(w,s)
            s.expense=floor(wages+s.boostBill+s.places+s.promotions+8000+c.Support*average(s.sales,3)+power+s.rent*w.quote+s.lease*s.rate+max(0,-s.cash)*.02)
            s.cash=s.cash+s.income-s.expense
            if month>=s.untilMonth then s.lease=0 end
            s.late=s.cash<0 and s.late+1 or 0
            s.closed=s.late>=6
            table.insert(s.sales,s.income)
            local stake=value(s)*s.owned
            for key,share in pairs(s.holdings or {}) do
                local f=w.firms[tonumber(key)]
                if not f.closed then stake=stake+share*value(f) end
            end
            table.insert(s.history,stake)
            s.standing=s.closed and 0 or average(s.history,c.Final)
            if i<=w.people and not s.closed then living=living+1 end
        end
    end
    pacts.settle(w)
    w.quote=floor(9000*(1+rented/stats.Output)*math.exp(-.018*month))
    arrive(w)
    w.over=month>=c.Last or living==0
end
return C
end
