-- Single source of arithmetic for forecasts and clearing the market.
local Market={}
local exp,min,max=math.exp,math.min,math.max
function Market.demand(n,b,month,scores,scale)
    if n.From>month then return 0,0 end
    local years=(month-n.From)/12
    local size=n.Crowd*n.Peak/(n.Crowd+(n.Peak-n.Crowd)*exp(-1.15*years))*b.Heads*(scale or 1)
    local points=0
    for i,weight in ipairs(n.Needs) do points=points+scores[i]*weight end
    return size,math.clamp((points-n.Floor-n.Rise*years-b.Shift*n.Span)/(n.Span*b.Span),0,b.Cap)
end

-- Buyers first choose a studio, then split between its models. All seats see the same clearing.
function Market.clear(c,w)
    local month=w.month
    local habit=c.Months[month+1].Habit
    local shops={}
    for _,s in ipairs(w.firms) do
        s.income,s.clients,s.busy=0,0,0
        if not s.closed then
            table.insert(shops,s)
            for _,m in ipairs(s.models) do m.clients,m.income=0,0 end
        end
    end
    for i,n in ipairs(c.Niches) do
        if n.From<=month and (not n.Only or n.Only==w.mode) then
            local scale=w.scale
            if n.Home>0 and w.mode==2 then scale=scale*(1+4*math.clamp((month-84)/60,0,1)) end
            for k,b in ipairs(c.Sorts) do
                local budget=n.Budget*b.Budget
                local key=tostring(i*10+k)
                local total=exp(.22/b.Heat)
                local offers={}
                local usage=n.Usage*b.Usage*habit
                for _,s in ipairs(shops) do
                    local own,top={},-math.huge
                    local crowd,buzz=0,0
                    for _,m in ipairs(s.models) do
                        if not m.off and m.home==n.Home then
                            local size,fit=Market.demand(n,b,month,m.scores,scale)
                            crowd=size
                            if fit>0 then
                                local ease=(1-n.Haste*max(0,1-m.speed/45))*(1.1-.0042*(m.care-6)^2)
                                local worth=budget*fit*ease*(.8+.4*s.trust)
                                local gain,pay=-math.huge,0
                                for way,price in ipairs(m.prices) do
                                    local suit=c.Suit[i][way]
                                    if way==1 then suit=suit*min(1,2/max(.00001,usage))
                                    elseif way==3 then suit=suit*min(1.1,.5+.7*s.trust) end
                                    local cost=way==2 and price*usage or way==3 and price*worth*suit or price
                                    local value=worth*suit-cost
                                    if price>0 and suit>0 and value>gain then gain,pay=value,cost end
                                end
                                if pay>0 then
                                    local g=gain/budget+math.log(math.clamp(fit/.3,.001,1))*b.Heat
                                    if g>top then top,buzz=g,m.buzz end
                                    table.insert(own,{m=m,g=g,pay=pay,was=m.shares[key] or 0})
                                else m.shares[key]=nil end
                            else m.shares[key]=nil end
                        end
                    end
                    if #own>0 then
                        local pull=exp(top/b.Heat)
                        total=total+pull
                        table.insert(offers,{s=s,own=own,pull=pull,top=top,crowd=crowd,buzz=buzz})
                    end
                end
                for _,shop in ipairs(offers) do
                    local function stir(g,buzz) return min(1,b.Habit+.35*buzz+2*max(0,-g-.1)) end
                    local rate=stir(shop.top,shop.buzz)
                    local before,kept,weight=0,0,0
                    for _,q in ipairs(shop.own) do
                        q.keep=q.was*(1-max(rate,stir(q.g,0)))
                        q.weight=exp((q.g-shop.top)/(.15*b.Heat))
                        before,kept,weight=before+q.was,kept+q.keep,weight+q.weight
                    end
                    local free=before+rate*(shop.pull/total-before)-kept
                    for _,q in ipairs(shop.own) do
                        local m=q.m
                        local part=q.keep+q.weight*free/weight
                        m.shares[key]=part
                        local count=math.floor(part*shop.crowd)
                        m.clients=m.clients+count
                        m.income=m.income+count*q.pay
                        shop.s.busy=shop.s.busy+count*m.load*usage/1000
                    end
                end
            end
        end
    end
    for _,s in ipairs(shops) do
        local service=s.busy>0 and min(1,s.serve/s.busy) or 1
        for _,m in ipairs(s.models) do
            m.clients=math.floor(m.clients*service)
            m.income=math.floor(m.income*service)
            m.total=m.total+m.income
            s.income,s.clients=s.income+m.income,s.clients+m.clients
            if service<1 then for key,v in pairs(m.shares) do m.shares[key]=v*(.5+.5*service) end end
            m.buzz=m.buzz<.02 and 0 or m.buzz*.82
        end
        if #s.models>0 then s.trust=math.clamp(s.trust+(service<.9 and -.04 or .01),0,1) end
    end
end
return Market
