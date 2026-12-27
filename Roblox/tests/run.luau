local c=require("../generated/Catalog")
local settings=require("../generated/Settings")
local studies=require("../generated/Research")
local reference=require("./Reference")
local model=require("../src/shared/Model")
local market=require("../src/shared/Market")
local count=0
local function equal(x,y,label)
    assert(math.abs(x-y)<=1e-8*math.max(1,math.abs(y)),label.." "..tostring(x).." vs "..tostring(y))
    count=count+1
end
assert(c.Schema==1 and #settings==31 and #c.States==48 and #c.Commands==48 and #c.Starts==5)
for i,row in ipairs(reference.cases) do
    local t,s,n=model(c,row.Set,row.bend,row.done)
    for k,v in ipairs(row.minds) do equal(t[k],v,"trait "..i.."/"..k) end
    for k,v in ipairs(row.tests) do equal(s[k],v,"score "..i.."/"..k) end
    for k,v in pairs(row.needs) do equal(n[k],v,"need "..i.."/"..k) end
end
for _,row in ipairs(reference.markets) do
    local size,fit=market.demand(c.Niches[row.n+1],c.Sorts[row.k+1],row.at,row.scores)
    equal(size,row.size,"market size")
    equal(fit,row.fit,"market fit")
end
print("Domain vs Luau:",count,"checks,",#reference.cases,"designs,",#reference.markets,"segments,",#studies,"studies")

math.randomseed(73)
local C=require("../src/server/Campaign")(c,settings,studies,model,market)
local function train(w,id)
    local s=w.firms[id]
    if not s.project then
        local plan=C.suggest(w,s,w.mode==2 and 32 or 1)
        local result=C.command(w,id,"Start",plan)
        assert(s.project,result)
        plan[1]=-1
        assert(s.project.design[1]>=0,"server must own its copy")
    end
end
for mode=0,4 do
    local w=C.new(mode,2,4,{"Solo"})
    local s=w.firms[1]
    local bad=C.suggest(w,s,1)
    bad[1]=0/0
    assert(not C.preview(w,s,bad))
    local cash=s.cash
    C.command(w,1,"Rent",-1)
    C.command(w,1,"Fill",0)
    assert(s.cash==cash and s.rent==0)
    train(w,1)
    while not w.over and s.project.left>0 do C.step(w) end
    C.command(w,1,"Launch",false)
    assert(#s.models==1 and (mode~=1 or s.models[1].open) and (mode~=2 or s.models[1].home>0))
    if mode==3 then C.command(w,1,"Raise",12) assert(s.owned==1) end
    C.step(w)
    assert(s.clients>0,"No clients for mode "..mode)
    C.command(w,1,"Direct",true)
    while not w.over do
        C.step(w)
        if w.month%24==0 then print("year",w.month,s.cash,s.income,s.expense,s.pf,s.rent,s.clients) end
    end
    print("campaign",mode,w.month,s.projects,s.cash)
    assert(w.month==c.Last and not s.closed and s.cash==s.cash,"campaign did not reach December 2030")
end
local w=C.new(0,2,4,{"A","B","C","D"})
for i=1,4 do train(w,i) end
for i=1,4 do w.firms[i].auto=true end
for month=1,144 do
    C.step(w)
    for i=2,4 do equal(w.firms[i].cash,w.firms[1].cash,"equal decisions, equal cash") end
end
assert(w.over and w.month==c.Last and not w.firms[1].closed and w.firms[1].projects>0)
print("four studios",w.month,w.firms[1].projects)

-- A transfer can only be claimed by the recipient, exactly once. No money minted.
local match=C.new(0,2,4,{"First","Second","Third"})
local a,b=match.firms[1],match.firms[2]
a.sales={10000}
local before=a.cash+b.cash
C.command(match,1,"Offer",2,1000000)
assert(not a.offer)
C.command(match,1,"Offer",2,5000)
local offer=a.offer.id
C.command(match,3,"Agree",1,offer)
assert(a.offer)
C.command(match,2,"Agree",1,offer)
C.command(match,2,"Agree",1,offer)
assert(not a.offer and b.cash==2505000 and a.cash+b.cash==before)
train(match,1)
C.command(match,1,"Hurryup")
assert(a.project.left>0)
C.step(match)
C.step(match)
C.command(match,1,"Hurryup")
assert(a.project.left==0 and a.project.done<1)
print("agreement, replay protection, partial training OK")

-- Extended orders. Keep the clock and budget explicit to isolate each action.
local sim=C.new(0,3,4,{"Orchid","Pine","Oak"})
local one,two,three=sim.firms[1],sim.firms[2],sim.firms[3]
local function act(op,...) return C.command(sim,1,op,...) end
local function tick(n) for _=1,n do C.step(sim) end end
one.cash,two.cash=1000000000,1000000000
act("Rename",1)
assert(one.name=="Орбита")
act("Hire",25,20)
assert(one.engineers==25 and one.researchers==20)
act("Divide",70)
assert(one.train==.7)
act("Found",1,10,1,true)
assert(#one.sites==1 and one.sites[1].work)
act("Abandon",1)
assert(#one.sites==0)
act("Found",1,10,1,true)
tick(2)
assert(one.sites[1].mw==1)
act("Fill",1,1,4)
assert(one.pf==5 and one.sites[1].pf==4)
act("Give",2,6)
act("Give",1,24)
assert(one.given==2 and one.returnAt==8)
act("Leave",1)
assert(#one.sites==1)
tick(6)
assert(not one.given)
act("Sign",1,6)
act("Rent",2)
act("Lend",3)
assert(one.lease==1 and one.rent==2 and one.boost==3)
act("Expand",1,5)
tick(1)
assert(one.sites[1].mw==1.5)
local k=2
while not settings[k].Smooth do k=k+1 end
act("Try",k)
assert(#one.trials==1)
tick(2)
assert(one.insight[tostring(k)]==.65)
for i,x in ipairs(studies) do
    if not one.known[x.Code] then
        act("Pursue",i)
        if one.study then
            act("Drop") assert(not one.study)
            one.known[x.Code]=true
            act("Publish",i)
            assert(two.known[x.Code] and sim.public[x.Code])
            break
        end
    end
end
assert(next(sim.public))
act("Lab",true,true)
act("Fund",5)
assert(one.fund==.05 and one.helper and one.hide)
act("Lab",false,true) act("Fund",0)
tick(8)
act("Swap",1,2)
assert(one.sites[1].pf==10)
act("Leave",1)
assert(one.pf==1 and #one.sites==0)
act("Found",2,50,1,false)
assert(one.sites[1].work.bill>0)
tick(20)
assert(one.sites[1].mw==5)
act("Refit",1)
tick(4)
assert(one.sites[1].cooling==2)
act("Lend",0)
act("Rent",10)
train(sim,1)
act("Sell",1,{9,6,40,4},2,true)
assert(one.project.auto and one.project.prices[3]==.4)
tick(one.project.left+1)
local first=one.models[1]
assert(first and first.licence==2 and first.prices[1]==9)
local taken=C.command(sim,2,"Take",1,1)
assert(two.models[1] and two.models[1].owner==1 and two.models[1].gift~=first.gift,taken)
C.command(sim,2,"Take",1,1)
assert(#two.models==1)
act("Equip",1,1,false)
assert(first.barred[c.Kits[1].Code])
act("Equip",1,1,true)
assert(not first.barred[c.Kits[1].Code])
act("Charge",1,120)
act("Withdraw",1,true)
assert(first.off and first.prices[1]~=9)
act("Withdraw",1,false)
act("Wish",1,3)
assert(first.wish==3)
act("Second",0,true)
act("Tune",1,1)
assert(one.side and one.side.tunes==1)
act("Queue",1,"Tune",2)
assert(#one.line==1)
tick(one.side.left)
assert(#one.models==2 and one.side and #one.line==0)
tick(one.side.left)
act("Make",1,0)
assert(one.side and one.side.design[1]<first.design[1])
tick(one.side.left)
local squeeze=first.design[29]==0 and 1 or 0
for _,x in ipairs(studies) do one.known[x.Code]=true end
act("Recast",1,{squeeze,first.design[30],0})
assert(one.side and one.side.design[29]==squeeze)
tick(one.side.left+8)
act("Update",1)
assert(one.side and first.updated)
tick(one.side.left)
act("Release",1,3)
assert(first.licence==3)
act("Raise",10)
assert(one.owned==.9)
act("Shield",true,true)
assert(one.guard and one.loyal)
assert(not two.closed)
two.engineers=10
act("Poach",2,false)
assert(two.engineers==8)
act("Push",1)
assert(one.drives["1"])
act("Halt",1)
assert(not one.drives["1"])
local duel=C.new(0,2,4,{"A","B","C"})
duel.month=24
local a1,a2=duel.firms[1],duel.firms[2]
a1.cash,a2.cash=10000000,10000000
a2.rent=20
train(duel,2)
a2.project.left=0
C.command(duel,2,"Launch",false)
a2.models[1].gift[1]=1000
train(duel,1)
C.command(duel,1,"Distil",2,1)
assert(a1.echo and a1.project.echo)
C.step(duel)
assert(not a1.echo)
a2.standing=1e14
C.command(duel,1,"Accuse",2)
assert(duel.vote)
C.command(duel,3,"Accuse",2)
assert(not duel.vote and a2.curb==duel.month+12)
C.command(duel,2,"Rent",9999)
assert(a2.rent~=9999)
print("workshop, trials, sites, licences, cloud and rivalry OK")

local deals=C.new(0,2,4,{"Blue","Red"})
local u,v=deals.firms[1],deals.firms[2]
local function deal(kind,item)
    local before=u.cash+v.cash
    local r=C.command(deals,1,"Offer",2,10000,kind,item)
    assert(u.offer,r)
    local serial=u.offer.id
    C.command(deals,2,"Agree",1,serial)
    local after=u.cash
    C.command(deals,2,"Agree",1,serial)
    assert(not u.offer and u.cash==after and u.cash+v.cash==before)
end
deal("compute",1)
assert(u.export==1 and v.import==1)
for _=1,12 do C.step(deals) end
assert(u.export==0 and v.import==0)
deal("equity",10)
assert(u.owned==.9 and v.holdings["1"]==.1)
u.known[studies[#studies].Code]=true
deal("science",#studies)
assert(v.known[studies[#studies].Code])
train(deals,1)
u.project.left=0
C.command(deals,1,"Launch",false)
deal("licence",1)
assert(v.models[1].royalty==.1)
C.command(deals,1,"Offer",2,0,"peace")
C.command(deals,2,"Decline",1,u.offer.id)
assert(not u.offer and not u.truces)
C.command(deals,1,"Offer",2,0,"peace")
C.command(deals,1,"Undo",u.offer.id)
assert(not u.offer)
local teams=C.new(0,2,4,{"A","B","C","D"})
teams.goal=2
for i=1,4 do teams.firms[i].team=(i-1)%2+1 teams.firms[i].standing=i*10000 end
assert(C.winner(teams)=="Рыжие")
teams.goal=3
teams.firms[1].standing=1e15
assert(C.winner(teams)=="Игроки")
print("term expiry, equity, patents, private licences, voting and team scores OK")
