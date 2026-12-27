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
