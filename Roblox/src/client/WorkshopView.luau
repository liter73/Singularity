return function(ui,c,settings,studies,send,refresh,cash)
local line,button,adjust,meter=ui.line,ui.button,ui.adjust,ui.meter
local pick,skill,form,licence,brand,trial=1,1,nil,0,1,2
local prices={12,8,58,5}
local labels={"Закрытая","Для изучения","С отчислениями","Свободная"}
local brands={"Орбита","Меридиан","Спектр","Полюс","Контур","Исток","Вектор","Кварц"}
local function cycle(n,d,size) return (n+d-1)%size+1 end
local function toggle(text,on,fn)
    button(text..(on and "   /   да" or "   /   нет"),fn,on)
end
local function sales(s,state)
    adjust("Лицензия",labels[licence+1],function(d) licence=(licence+d)%4 refresh() end)
    if licence==2 then line("После миллиона клиентов автору причитается 10 % выручки.","muted") end
    if state.mode==1 then line("В этом сценарии свои релизы всегда открытые.","muted") end
    if s.project or s.side then
        for i,v in ipairs(prices) do
            adjust(c.Ways[i],v..(i==3 and " %" or " $"),function(d)
                prices[i]=math.clamp(v+d*(i==3 and 2 or 1),0,i==3 and 100 or 1000000) refresh()
            end)
        end
        for i,name in ipairs({"Главная","Вторая"}) do
            local p=if i==1 then s.project else s.side
            if p then
                line(name.." команда   ·   "..(p.auto and "автовыпуск" or "ручной выпуск"))
                button("Задать условия и выпустить автоматически",function() send("Sell",i,prices,licence,true) end)
                button("Задать условия без автовыпуска",function() send("Sell",i,prices,licence,false) end)
            end
        end
    end
end
local function workshop(s,state)
    line("Вторая команда","title")
    if s.side then
        meter("До выпуска   ·   "..s.side.left.." мес.",1-s.side.left/s.side.months)
        if s.side.left==0 then button("Выпустить вторую модель",function() send("Launch",false,2) end,true) end
    end
    toggle("Автовыпуск второй команды",s.ship,function() send("Second",s.rescue or 0,not s.ship) end)
    adjust("Если задание недоступно",({"Ждать","Пропустить","Очистить очередь"})[(s.rescue or 0)+1],
        function(d) send("Second",((s.rescue or 0)+d)%3,s.ship) end)
    if s.line and #s.line>0 then
        line("В очереди   ·   "..#s.line.."    /    "..s.models[s.line[1].base].name)
        if s.block then line(s.block,"warn") end
        button("Очистить очередь",function() send("Queue",0) end)
    end
    if #s.models>0 then
        pick=math.min(pick,#s.models)
        local m=s.models[pick]
        adjust("Основа",m.name,function(d) pick=cycle(pick,d,#s.models) form=nil refresh() end)
        adjust("Специализация",c.SkillNames[skill].."   ·   "..m.scores[skill],function(d) skill=cycle(skill,d,11) refresh() end)
        button("Дообучить модель",function() send("Tune",pick,skill) end,true)
        button("В очередь   /   дообучение",function() send("Queue",pick,"Tune",skill) end)
        button("Обновить оригинал   ·   от 8 мес.",function() send("Update",pick) end)
        button("В очередь   /   обновление",function() send("Queue",pick,"Update") end)
        form=form or {m.design[29],m.design[30],m.home}
        for i=1,3 do
            local k=settings[28+i]
            adjust(k.Name,k.Levels[form[i]+1].Name,function(d) form[i]=(form[i]+d)%#k.Levels refresh() end)
        end
        button("Пересобрать в другой форме",function() send("Recast",pick,form) end)
        if m.home==0 and not m.owner then
            button("Обучить меньшую модель   ·   "..c.Where[form[3]+1],function() send("Make",pick,form[3]) end)
            button("В очередь   /   меньшая модель",function() send("Queue",pick,"Make",form[3]) end)
        end
    else line("Выпустите первую модель, чтобы создавать производные.","muted") end
    line("Условия продаж","title")
    sales(s,state)
    if #s.models>0 then
        local m=s.models[pick]
        if not m.owner then
            button("Применить лицензию к «"..m.name.."» навсегда",function() send("Release",pick,licence) end)
            button("После нового поколения   ·   "..labels[licence+1],function() send("Wish",pick,licence) end)
            if m.wish then line("Запланировано   /   "..labels[m.wish+1]) end
        end
        line("Инструменты   /   "..m.name,"title")
        line("Для каждого рынка команда выбирает самые выгодные из разрешённых инструментов.","muted")
        for i,t in ipairs(c.Kits) do
            if t.From<=state.month then
                local on=not (m.barred and m.barred[t.Code])
                toggle(t.Name,on,function() send("Equip",pick,i,not on) end)
                line(t.About,"muted")
            end
        end
    end
    line("Открытые модели","title")
    for _,m in ipairs(state.library) do
        if m.licence>=2 then button(m.studio.."   /   "..m.name.."    ·    "..labels[m.licence+1],function() send("Take",m.author,m.index) end) end
    end
end
local function experiments(s,state)
    line("Лаборатория","title")
    toggle("Помощник лаборатории",s.helper,function() send("Lab",not s.helper,s.hide) end)
    toggle("Скрывать ранние открытия",s.hide,function() send("Lab",s.helper,not s.hide) end)
    adjust("Доля выручки на исследователей",string.format("%.0f %%",100*(s.fund or 0)),function(d)
        send("Fund",math.clamp(math.round((s.fund or 0)*100)+5*d,0,100))
    end)
    line("Нулевая доля оставляет ручное управление штатом. Опыты занимают до половины исследователей и уточняют рекомендации инженера.","muted")
    while not settings[trial].Smooth do trial=cycle(trial,1,#settings) end
    adjust("Параметр",settings[trial].Name,function(d)
        repeat trial=cycle(trial,d,#settings) until trial>1 and settings[trial].Smooth
        refresh()
    end)
    button("Начать опыт   ·   изучено "..math.round(100*((s.insight or {})[tostring(trial)] or 0)).." %",function() send("Try",trial) end)
    for _,t in ipairs(s.trials or {}) do meter(settings[t.knob].Name,t.done/t.need) end
    for i,x in ipairs(studies) do
        if x.From>state.month and s.known[x.Code] and not state.public[x.Code] then
            button("Опубликовать для всех   /   "..x.Name,function() send("Publish",i) end)
        end
    end
    line("Название студии","title")
    adjust("Выберите название",brands[brand],function(d) brand=cycle(brand,d,#brands) refresh() end)
    button("Переименовать студию",function() send("Rename",brand) end)
end
return workshop,experiments
end
