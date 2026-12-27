local player=game:GetService("Players").LocalPlayer
local shared=game:GetService("ReplicatedStorage"):WaitForChild("Singularity")
local remote=shared:WaitForChild("Command")
local data=shared:WaitForChild("Data")
local c=require(data:WaitForChild("Catalog"))
local settings=require(data:WaitForChild("Settings"))
local studies=require(data:WaitForChild("Research"))
local model=require(shared:WaitForChild("Model"))
local ui=require(script.Parent:WaitForChild("View")).open(player)
local line,button,adjust,meter=ui.line,ui.button,ui.adjust,ui.meter
local state,plan,confirm,notice
local page,group,aim,mode,purse,home=1,1,1,1,2,4
local goal=1
local goals={"Каждый за себя","Два на два","Вместе против студий"}
local dark,gold=true,true
local buyInfo
local function send(...) remote:FireServer(...) end
local function number(v)
    local n=math.abs(v)
    if n>=1e12 then return string.format("%.2f трлн",v/1e12) end
    if n>=1e9 then return string.format("%.2f млрд",v/1e9) end
    if n>=1e6 then return string.format("%.2f млн",v/1e6) end
    if n>=1e4 then return string.format("%.1f тыс.",v/1e3) end
    return string.format("%.0f",v)
end
local function cash(v) return number(v).." $" end
local function date(m) return string.format("%02d / %d",m%12+1,2019+math.floor(m/12)) end
local function wrap(n,length) return (n-1)%length+1 end
local draw
local function go(i)
    page=i confirm=nil notice=nil draw(true)
end
local function toggle() dark=not dark draw() end
local function style()
    line("Оформление","title")
    button(dark and "Тема   /   Тёмная" or "Тема   /   Светлая",toggle)
    if player:GetAttribute("SingularityGold") then
        button(gold and "Палитра   /   Золото" or "Палитра   /   Стандарт",function() gold=not gold draw() end)
    elseif buyInfo then
        line("Пропуск «Меценат» открывает золотую палитру. Условия игры одинаковы для всех.","muted")
        button("Меценат   ·   "..buyInfo.PriceInRobux.." Robux",function()
            local pass=player:GetAttribute("SingularityPass")
            if pass and pass>0 then
                local ok=pcall(function() game:GetService("MarketplaceService"):PromptGamePassPurchase(player,pass) end)
                if not ok then notice="Покупка сейчас недоступна" draw() end
            end
        end)
    end
end
local function menu()
    ui.control("SINGULARITY",147,nil,true)
    ui.control("Сменить тему",136,toggle)
    line("Лаборатория искусственного интеллекта","title")
    line("Создайте модель, найдите покупателей и обойдите конкурентов по стоимости доли основателей.","muted")
    line("Одиночная игра   /   "..state.status)
    for i=1,3 do
        local v=state.slots[tostring(i)]
        if v then
            button(i.."    "..c.Starts[v.mode+1].Name.."    ·    "..date(math.min(v.month,c.Last-1))..(v.over and "   /   Итоги" or "   /   Продолжить"),function() send("Load",i) end,true)
            button(confirm==i and "Подтвердить удаление партии "..i or "Освободить слот "..i,function()
                if confirm==i then confirm=nil send("Erase",i) else confirm=i draw() end
            end)
        else
            button(i.."    Начать    ·    "..c.Starts[mode].Name,function() send("New",i,mode,purse,home) end)
        end
    end
    line("Новая партия","title")
    adjust("Сценарий",c.Starts[mode].Name,function(d) mode=wrap(mode+d,#c.Starts) draw() end)
    line(c.Starts[mode].About.."  "..c.Starts[mode].Rule,"muted")
    adjust("Капитал",cash(c.Starts[mode].Purses[purse]),function(d) purse=wrap(purse+d,3) draw() end)
    adjust("Штат",c.States[home].Name.."  ·  "..c.States[home].Tariff.." ¢/кВт·ч",function(d) home=wrap(home+d,#c.States) draw() end)
    line("Общий рынок   /   2–4 игрока","title")
    line("Матч с игроками на этом сервере. Первый месяц длится до 180 секунд, затем до 40. Стартовый капитал стандартный. Пока вас нет, студию ведёт автоматика. Матч живёт до выхода последнего участника.","muted")
    if state.resume then button("Вернуться в матч",function() send("Resume") end,true) return end
    if not state.queue then adjust("Цель матча",goals[goal],function(d) goal=wrap(goal+d,3) draw() end) end
    line(goals[goal].."   /   "..c.Starts[mode].Name,"muted")
    button(state.queue and "Идёт поиск   ·   Выйти из очереди" or "Найти соперников",function() send("JoinQueue",goal,mode) end,true)
    style()
end
local function scoreboard()
    if state.multi then line(goals[state.goal].."    /    Лидер   ·   "..state.winner,"title") end
    line("Стоимость доли за 12 месяцев","title")
    local best=math.max(1,state.ranks[1].standing)
    for i,f in ipairs(state.ranks) do
        meter(i.."    "..f.name..(state.goal==2 and (f.team==1 and "  ·  Синие" or f.team==2 and "  ·  Рыжие" or "") or "")..(f.own and "   /   вы" or "")..(f.away and "   /   авто" or "").."    ·    "..(f.closed and "Закрыта" or cash(f.standing)),f.standing/best)
    end
end
local function dashboard(s)
    if state.over then
        line("Итоги партии","title")
        line("Итог   ·   "..state.winner)
    elseif s.closed then line("Студия закрылась. Можно следить за матчем.","warn")
    else
        line(s.name.."   /   "..c.Starts[state.mode+1].Name,"title")
        local p=s.project
        if not p then
            button(#s.models==0 and "Собрать первую модель   →" or "Новое поколение   →",function() go(2) end,true)
        elseif p.left>0 then
            meter("Обучение   ·   осталось "..p.left.." мес.",1-p.left/p.months)
            if 1-p.left/p.months>=.2-1e-9 then
                button("Завершить раньше со снижением качества",function() send("Hurryup") end)
            end
            line("Нажмите «Месяц» или запустите часы. Пока идёт обучение, можно изучать технологии и наращивать мощность.","muted")
        else
            line("Модель готова   /   знания "..p.scores[1].."    ·    тексты "..p.scores[2].."    ·    код "..p.scores[4])
            button("Выпустить тихо",function() send("Launch",false) end,true)
            button("Показ   ·   "..cash(25000*math.exp(.3*state.month/12)+s.income*.5),function() send("Launch",true) end)
        end
        if s.side then button("Вторая команда   /   осталось "..s.side.left.." мес.",function() go(9) end) end
        line("Клиенты    "..number(s.clients).."     /     Выручка    "..cash(s.income).."\nРасходы    "..cash(s.expense).."     /     Прибыль    "..cash(s.income-s.expense))
        if s.late>0 then line("Долг. До закрытия осталось "..(6-s.late).." мес.","warn") end
        meter("Загрузка   ·   "..number(s.busy or 0).." из "..number(s.serve or s.pf).." ПФ",(s.busy or 0)/math.max(.01,s.serve or s.pf))
        button(s.auto and "Автопилот   /   включён" or "Автопилот   /   выключен",function() send("Direct",not s.auto) end,s.auto)
    end
    scoreboard()
end
local function maker(s)
    if s.project then
        line("Команда занята текущим релизом","title")
        button("К обучению и выпуску",function() go(1) end,true)
        return
    end
    line("Релиз   /   Архитектура и обучение","title")
    local function valid(n) return (not n.Only or n.Only==state.mode) and (state.mode~=2 or n.Home>0) end
    adjust("Целевой рынок",c.Niches[aim].Name,function(d)
        repeat aim=wrap(aim+d,#c.Niches) until valid(c.Niches[aim])
        draw()
    end)
    button("Инженер   /   Подобрать настройки",function() send("Suggest",aim) end)
    local _,scores,n=model(c,plan)
    line(string.format("Базовый расчёт до бонусов исследований\nВидеопамять  %.3f ТБ   /   Работа  %.2f ПФ·мес.   /   Риск  %.1f %%",n.Memory,n.Work+n.Drill,n.Risk),"muted")
    button("Начать обучение   →",function() send("Start",plan) end,true)
    adjust("Этап "..group.." из "..#c.Groups,c.Groups[group],function(d) group=wrap(group+d,#c.Groups) draw() end)
    for i,k in ipairs(settings) do
        if k.Group==group-1 then
            local level=k.Levels[plan[i]+1]
            adjust(k.Name,level.Name,function(d)
                local v=plan[i]
                for _=1,#k.Levels do
                    v=(v+d)%#k.Levels
                    local gate=k.Gates[v+1]
                    if gate<0 or s.known[studies[gate+1].Code] then plan[i]=v break end
                end
                draw()
            end)
            line(k.About..(level.About~="" and ("  "..level.About) or ""),"muted")
        end
    end
    line("Оценка инженера","title")
    for i,v in ipairs(scores) do meter(c.SkillNames[i].."    "..v,v/1000) end
end
local function models(s)
    line("Модели   /   "..#s.models,"title")
    if #s.models==0 then button("Создать модель",function() go(2) end) end
    for i=#s.models,1,-1 do
        local m=s.models[i]
        line(m.name.."   ·   "..date(m.out).."   /   "..(m.off and "снята с продажи" or m.open and "открытая" or c.Where[m.home+1]))
        line("Клиенты   "..number(m.clients).."     /     В месяц   "..cash(m.income).."\nВсего продаж   "..cash(m.total),"muted")
        if m.off then button("Вернуть в продажу",function() send("Withdraw",i,false) end) else
            local pct=math.floor(m.prices[1]/(m.open and 8.4 or 12)*100+.5)
            adjust("Уровень цен",pct.." %",function(d) send("Charge",i,math.clamp(pct+10*d,10,500)) end)
            if not m.open and not m.owner then button("Открыть веса   /   поддержка и лицензии",function() send("Release",i) end) end
            button("Снять с продажи",function() send("Withdraw",i) end)
        end
    end
end
local function markets()
    line("Рынок   /   сегменты покупателей","title")
    for _,b in ipairs(c.Sorts) do line(b.Name.."   ·   "..math.floor(b.Heads*100+.5).."%    "..b.About,"muted") end
    for i,n in ipairs(c.Niches) do
        if n.From<=state.month and (not n.Only or n.Only==state.mode) then
            button(n.Name.."    /    "..cash(n.Budget).." в месяц\n"..n.Buyers,function() aim=i go(2) send("Suggest",i) end)
        end
    end
end
local function lab(s)
    line("Исследования   /   "..#studies,"title")
    if s.study then
        meter(studies[s.study].Name,s.progress)
        button("Прервать работу",function() send("Drop") end)
    end
    for i,x in ipairs(studies) do
        local text=x.Name.."    /    "..date(x.From).."\n"..x.About
        if s.known[x.Code] then line("Изучено    ·    "..text,"muted")
        elseif not s.study then button(text,function() send("Pursue",i) end) end
    end
end
local function machines(s)
    line("Мощность   /   "..c.States[s.home].Name,"title")
    meter(string.format("%.1f из %d кВт     /     %.2f ТБ     /     %.1f ПФ",s.kw,s.capacity,s.tb,s.pf),s.kw/s.capacity)
    adjust("На обучение",math.floor(s.train*100+.5).." %",function(d) send("Divide",math.clamp(math.floor(s.train*100+.5)+5*d,10,90)) end)
    local st=c.States[s.home]
    if s.build then line("Подключение   ·   "..date(s.build))
    else button("Расширить площадку   ·   "..cash(120000*st.Build).."    /    "..st.Wait.." мес.",function() send("Expand") end) end
    local nextLevel=c.Standards[s.cooling+1]
    if nextLevel then button(nextLevel.Name.."   /   "..cash(nextLevel.Refit).."    ·    с "..date(nextLevel.From),function() send("Refit") end) end
    for i,m in ipairs(c.Machines) do
        if m.From<=state.month then
            button(m.Name.."   /   +"..m.PF.." ПФ    ·    "..cash(c.Months[state.month+1].Prices[i]),function() send("Fill",i) end)
        end
    end
    line("Биржа   /   "..cash(state.quote).." за ПФ в месяц","title")
    adjust("Аренда",s.rent.." ПФ",function(d) send("Rent",math.max(0,s.rent+d)) end)
    if s.lease>0 then line("Договор до "..date(s.untilMonth).."   /   "..cash(s.rate).." в месяц")
    else for _,n in ipairs({6,12,24}) do button("Зафиксировать цену на 1 ПФ   /   "..n.." мес.",function() send("Sign",1,n) end) end end
end
local contract,quantity,ask=1,1,50000
local kinds={"peace","compute","equity","science","licence"}
local titles={"Перемирие на год","Мощность на год","Доля основателей","Результаты исследования","Лицензия на модель"}
local function terms(kind,n)
    if kind=="peace" then return titles[1] end
    if kind=="compute" then return n.." ПФ на год" end
    if kind=="equity" then return n.." % студии" end
    if kind=="science" then return studies[n].Name end
    if kind=="licence" then return "Модель № "..n.." с отчислением автору 10 %" end
    return "Помощь"
end
local function finance(s)
    line("Финансы и команда","title")
    line("Доля основателей   "..math.floor(s.owned*100+.5).."%    /    "..cash(s.standing))
    if state.mode~=3 then button("Привлечь инвестиции   /   продать 12 %",function() send("Raise",12) end) end
    adjust("Инженеры",tostring(s.engineers),function(d) send("Hire",math.max(1,s.engineers+d),s.researchers) end)
    adjust("Исследователи",tostring(s.researchers),function(d) send("Hire",s.engineers,math.max(1,s.researchers+d)) end)
    if state.multi then
        line("Сделки между студиями","title")
        line("Передано "..(s.export or 0).." ПФ   /   Получено "..(s.import or 0).." ПФ")
        for key,v in pairs(s.holdings or {}) do
            for _,f in ipairs(state.ranks) do if f.id==tonumber(key) then line(f.name.."    ·    "..math.round(v*100).." %") end end
        end
        for _,o in ipairs(state.inbox) do
            line(o.name.."   /   "..terms(o.kind,o.item))
            local action=o.kind=="aid" and "Получить "..cash(o.cash) or o.cash==0 and "Принять" or "Купить за "..cash(o.cash)
            button(action,function() send("Agree",o.from,o.id) end)
            button("Отклонить",function() send("Decline",o.from,o.id) end)
        end
        if s.offer then
            line(terms(s.offer.kind,s.offer.item))
            button("Отменить предложение на "..cash(s.offer.cash),function() send("Undo",s.offer.id) end)
        elseif state.aid>0 and (s.nextAid or 0)<=state.month then
            for _,f in ipairs(state.ranks) do
                if f.id<=state.people and not f.own and not f.closed then
                    button("Предложить "..cash(state.aid).."   /   "..f.name,function() send("Offer",f.id,state.aid) end)
                end
            end
        else line("Помощь можно предложить раз в год при наличии выручки.","muted") end
        if not s.offer then
            adjust("Предложить игроку",titles[contract],function(d) contract=wrap(contract+d,#kinds) quantity=1 draw() end)
            local kind=kinds[contract]
            if contract>1 then
                local limit=({1,10000,20,#studies,math.max(1,#s.models)})[contract]
                quantity=math.min(quantity,limit)
                adjust("Условия",terms(kind,quantity),function(d) quantity=wrap(quantity+d,limit) draw() end)
                adjust("Получить взамен",cash(ask),function(d) ask=math.clamp(ask+d*25000,25000,1000000000) draw() end)
            end
            for _,f in ipairs(state.ranks) do
                if f.id<=state.people and not f.own and not f.closed then
                    button("Предложить   /   "..f.name,function() send("Offer",f.id,contract==1 and 0 or ask,kind,quantity) end)
                end
            end
        end
    end
    line("Выручка за год","title")
    local peak=math.max(1,table.unpack(s.sales))
    for j=#s.sales,math.max(1,#s.sales-11),-1 do
        meter(date(state.month-#s.sales+j-1).."    "..cash(s.sales[j]),s.sales[j]/peak)
    end
end
local workshop,experiments=require(script.Parent:WaitForChild("WorkshopView"))(ui,c,settings,studies,send,function() draw() end,cash)
local sites,players=require(script.Parent:WaitForChild("Operations"))(ui,c,send,function() draw() end,cash,date)
local tabs={"Обзор","Релиз","Модели","Рынок","Наука","Мощность","Финансы","Настройки","Мастерская","Лаборатория","Площадки","Игроки"}
local pages={dashboard,maker,models,markets,lab,machines,finance,style,workshop,experiments,sites,players}
draw=function(reset)
    ui.begin(dark,gold and player:GetAttribute("SingularityGold"),reset)
    if not state then line("Singularity   /   Подключение…","title") return end
    if not state.me then menu() return end
    local s=state.me
    ui.control(date(math.min(state.month,c.Last-1)),100)
    ui.control(cash(s.cash),126)
    if not state.over then
        ui.control(state.multi and (state.ready and "Ждём" or "Готов") or "Месяц →",96,function() send("Next") end,true)
        if state.multi then
            if not state.paused or state.paused==state.seat then
                ui.control(state.paused and "Продолжить" or "Пауза  "..state.allowance.." с",124,function() send("Pause") end)
            else ui.control("На паузе",100) end
        else
            for speed=0,5 do ui.control(speed==0 and "Пауза" or speed.."×",speed==0 and 74 or 42,function() send("Speed",speed) end,speed==state.speed) end
        end
    end
    ui.control("Меню",75,function() send("Menu") end)
    for i,name in ipairs(tabs) do ui.tab(name,page==i,function() go(i) end) end
    if notice then line(notice,"warn") end
    if page==8 then
        line(state.multi and "Матч без облачного сохранения" or state.status,"muted")
        button("Вернуться в меню",function() send("Menu") end)
    end
    pages[page](s,state)
end
remote.OnClientEvent:Connect(function(msg)
    if msg.design then plan=msg.design notice="Инженер обновил настройки" draw() return end
    local reset=not state or (not msg.me)~=(not state.me) or (msg.over and not state.over)
    if reset then page,confirm,plan,group,aim=1,nil,msg.plan,1,msg.mode==2 and 32 or 1 end
    if msg.me and msg.me.project and (not state or not state.me or not state.me.project) then page=1 reset=true end
    if msg.me and state and state.me and #msg.me.models>#state.me.models then plan=msg.plan end
    state,notice=msg,msg.note
    draw(reset)
end)
local function offer()
    local id=player:GetAttribute("SingularityPass")
    if not id or id<=0 then return end
    local ok,info=pcall(function()
        return game:GetService("MarketplaceService"):GetProductInfoAsync(id,Enum.InfoType.GamePass)
    end)
    if ok and info.IsForSale and info.PriceInRobux then buyInfo=info draw() end
end
player:GetAttributeChangedSignal("SingularityPass"):Connect(offer)
player:GetAttributeChangedSignal("SingularityGold"):Connect(function() draw() end)
ui.root:GetPropertyChangedSignal("AbsoluteSize"):Connect(function() draw() end)
draw()
task.spawn(offer)
repeat send("Sync") task.wait(1) until state
