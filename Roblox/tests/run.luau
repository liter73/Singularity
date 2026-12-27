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
