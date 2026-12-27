return function(ui,c,send,refresh,cash,date)
local line,button,adjust,meter=ui.line,ui.button,ui.adjust,ui.meter
local land,area,hall,cooling,count,pf=4,1,true,1,1,1
local function cycle(n,d,size) return (n+d-1)%size+1 end
local function sites(s,state)
    local stats=c.Months[state.month+1]
    line("Контракты на мощность","title")
    line("Ваша мощность   ·   "..s.pf.." ПФ     /     Тариф   ·   "..cash(state.quote).." за ПФ в месяц")
    adjust("Ускорение до конца обучения",(s.boost or 0).." ПФ",function(d) send("Lend",math.max(0,(s.boost or 0)+d)) end)
    if s.given then
        line("Сдано "..s.given.." ПФ до "..date(s.returnAt).."    /    "..cash(s.payment).." в месяц")
    else
        adjust("Сдать свободные серверы",pf.." ПФ",function(d) pf=math.clamp(pf+d,1,10000) refresh() end)
        for _,months in ipairs({6,12,24}) do
            button("Сдать на "..months.." мес.   ·   "..cash(.85*state.quote*pf).." в месяц",function() send("Give",pf,months) end)
        end
    end
    line("Новая площадка","title")
    local st=c.States[land]
    adjust("Штат",st.Name,function(d) land=cycle(land,d,#c.States) refresh() end)
    line("Тариф   "..st.Tariff.." ¢/кВт·ч    /    Сеть штата   "..stats.Grid[land].." МВт","muted")
    button(hall and "Аренда зала   /   Перейти к строительству" or "Свой дата-центр   /   Перейти к аренде",function()
        hall=not hall area=hall and 1 or 50 cooling=1 refresh()
    end)
    adjust("Мощность",(area/10).." МВт",function(d) area=math.clamp(area+d*(hall and 1 or 10),hall and 1 or 50,hall and 20 or 10000) refresh() end)
    adjust("Охлаждение",c.Standards[cooling].Name,function(d) cooling=cycle(cooling,d,hall and 2 or #c.Standards) refresh() end)
    local bill=hall and area*100*c.HallFee or area/10*(stats.Construction*st.Build+c.Standards[cooling].Extra)
    button((hall and "Арендовать зал   ·   " or "Построить центр   ·   ")..cash(bill)..(hall and " в месяц" or " за весь срок"),
        function() send("Found",land,area,cooling,hall) end,true)
    line("Площадки   /   "..#(s.sites or {}),"title")
    adjust("Серверов в партии",tostring(count),function(d) count=math.clamp(count+d,1,10000) refresh() end)
    for i,p in ipairs(s.sites or {}) do
        line(c.States[p.state].Name.."   /   "..(p.hall and "Зал" or "Центр").."   ·   "..c.Standards[p.cooling].Name,"title")
        if p.work then
            line("До "..date(p.work.due).."    ·    "..cash(p.work.bill).." в месяц")
            button("Остановить работы без возврата средств",function() send("Abandon",i) end)
        else
            button(p.hall and "Добавить 0.1 МВт" or "Добавить 1 МВт",function() send("Expand",i,p.hall and 1 or 10) end)
            if not p.hall and p.cooling<#c.Standards then button("Улучшить охлаждение",function() send("Refit",i) end) end
            button("Продать площадку с оборудованием",function() send("Leave",i) end)
        end
        if p.mw>0 then
            meter(string.format("%.1f / %.1f кВт   ·   %.1f ПФ",p.kw,p.mw*1000,p.pf),p.kw/(p.mw*1000))
            for j,m in ipairs(c.Machines) do
                if m.From<=state.month and m.Cooling<p.cooling then
                    button(m.Name.."   ×   "..count.."    /    "..cash(count*stats.Prices[j]),function() send("Fill",i,j,count) end)
                    if p.racks[1] and j>p.racks[1].machine then
                        button("Заменить старую партию на "..m.Name,function() send("Swap",i,j) end)
                    end
                end
            end
        end
    end
end
local function players(s,state)
    line("Соперники","title")
    if not state.multi then line("Взаимодействия доступны в общем матче. В меню выберите «Найти соперников».","muted") return end
    button("Удержание сотрудников   /   +12 % к зарплате",function() send("Shield",not s.loyal,s.guard) end,s.loyal)
    button("Защита ответов   /   +5 % к зарплате",function() send("Shield",s.loyal,not s.guard) end,s.guard)
    if s.news then line(s.news,"warn") end
    if state.month<12 then line("Мирный период до января 2020 года","muted") return end
    if (s.curb or 0)>state.month then line("Проверка до "..date(s.curb),"warn") return end
    if state.vote then line("Жалоба   ·   подписей "..#state.vote.signed.."   /   до "..date(state.vote.untilMonth)) end
    for _,f in ipairs(state.ranks) do
        if not f.own and not f.closed and f.id<=state.people then
            line(f.name.."    /    "..cash(f.income).." в месяц","title")
            for _,kind in ipairs({"Инженеры","Исследователи"}) do
                local minds=kind=="Исследователи"
                local n=minds and f.researchers or f.engineers
                local cost=math.round(n*.2)*c.Months[state.month+1].Wage*8*(minds and c.Senior or 1)+.25*f.income
                if n>=5 then button(kind.."   ·   переманить за "..cash(cost),function() send("Poach",f.id,minds) end) end
            end
            button("Жалоба на монополию   ·   "..cash(math.max(50000,s.income/2)),function() send("Accuse",f.id) end)
            if s.project and s.project.left>0 then
                for _,m in ipairs(state.library) do
                    if m.author==f.id and m.licence==0 then
                        button("Учиться на ответах «"..m.name.."»   /   риск штрафа",function() send("Distil",f.id,m.index) end)
                    end
                end
            end
        end
    end
    line("Продвижение на шесть месяцев","title")
    for i,n in ipairs(c.Niches) do
        if n.From<=state.month and (not n.Only or n.Only==state.mode) then
            local last=(s.drives or {})[tostring(i)]
            if last then button("Остановить   ·   "..n.Name.."    /    до "..date(last),function() send("Halt",i) end,true)
            else
                local cost=math.max(15000,.06*(state.turnover[tostring(i)] or 0))
                button(n.Name.."    /    "..cash(cost).." в месяц",function() send("Push",i) end)
            end
        end
    end
end
return sites,players
end
