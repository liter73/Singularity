-- Single outstanding proposal per sender. Re-check the actual assets on acceptance.
return function(c,studies,int,average)
local P={}
local function valid(w,s,t,kind,i)
    if kind=="peace" then return true end
    if kind=="compute" then return int(i,1,10000) and s.pf-(s.given or 0)-(s.export or 0)-s.busy*1.15>=i end
    if kind=="equity" then return w.mode~=3 and int(i,1,20) and s.owned-i/100>=.2 end
    if kind=="science" then return int(i,1,#studies) and s.known[studies[i].Code] and not t.known[studies[i].Code] end
    if kind=="licence" and int(i,1,#s.models) and not s.models[i].owner and #t.models<200 then
        for _,m in ipairs(t.models) do if m.source==s.models[i].uid and m.source then return false end end
        return true
    end
    return false
end
function P.command(w,id,s,op,x,y,z,h)
    if w.people<2 then return nil end
    if op=="Offer" and int(x,1,w.people) and x~=id and not s.offer then
        local t=w.firms[x]
        if t.closed then return "Студия закрыта" end
        local kind=z or "aid"
        if kind=="aid" then
            local limit=math.floor(average(s.sales,12)*1.2)
            if w.month<(s.nextAid or 0) or not int(y,1,math.min(limit,s.cash)) then return "Проверьте сумму и срок помощи" end
        elseif not valid(w,s,t,kind,h) or not int(y,kind=="peace" and 0 or 1,1000000000) or (kind=="peace" and y~=0) then
            return "Проверьте предмет и цену сделки"
        end
        w.serial=(w.serial or 0)+1
        s.offer={to=x,cash=y,id=w.serial,untilMonth=w.month+3,kind=kind,item=(kind=="aid" or kind=="peace") and 0 or h}
    elseif op=="Undo" and s.offer and s.offer.id==x then s.offer=nil
    elseif (op=="Agree" or op=="Decline") and int(x,1,w.people) then
        local from=w.firms[x]
        local o=from.offer
        if not o or o.id~=y or o.to~=id or from.closed or o.untilMonth<=w.month then return "Предложение недействительно" end
        from.offer=nil
        if op=="Decline" then return "Отклонено" end
        local kind,i=o.kind,o.item
        if kind=="aid" then
            if from.cash<o.cash then return "Не хватает средств у отправителя" end
            from.cash,s.cash=from.cash-o.cash,s.cash+o.cash
            from.nextAid=w.month+12
        else
            if not valid(w,from,s,kind,i) or s.cash<o.cash then return "Условия сделки изменились" end
            if kind=="peace" then
                from.truces,s.truces=from.truces or {},s.truces or {}
                from.truces[tostring(id)],s.truces[tostring(x)]=w.month+12,w.month+12
            elseif kind=="compute" then
                w.deals=w.deals or {}
                table.insert(w.deals,{from=x,to=id,pf=i,due=w.month+12})
                from.export,s.import=(from.export or 0)+i,(s.import or 0)+i
            elseif kind=="equity" then
                from.owned=from.owned-i/100
                s.holdings=s.holdings or {}
                s.holdings[tostring(x)]=(s.holdings[tostring(x)] or 0)+i/100
            elseif kind=="science" then
                s.known[studies[i].Code]=true
            elseif kind=="licence" then
                local original=from.models[i]
                original.uid=x.."/"..i
                local copy=table.clone(original)
                for _,key in ipairs({"prices","design","gift","scores","barred"}) do copy[key]=table.clone(original[key] or {}) end
                copy.uid,copy.source,copy.name=nil,original.uid,original.name.." · "..s.name
                copy.owner,copy.parent,copy.royalty=x,i,.1
                copy.shares,copy.clients,copy.income,copy.total,copy.buzz={},0,0,0,0
                copy.off,copy.open,copy.licence,copy.out,copy.wish=w.mode==2 and copy.home==0,false,0,w.month,nil
                table.insert(s.models,copy)
            end
            from.cash,s.cash=from.cash+o.cash,s.cash-o.cash
        end
    else return nil end
    return "Выполнено"
end
function P.settle(w)
    if not w.deals then return end
    for i=#w.deals,1,-1 do
        local d=w.deals[i]
        local giver,taker=w.firms[d.from],w.firms[d.to]
        if d.due<=w.month or giver.closed or taker.closed then
            giver.export,taker.import=giver.export-d.pf,taker.import-d.pf
            table.remove(w.deals,i)
        end
    end
end
return P
end
