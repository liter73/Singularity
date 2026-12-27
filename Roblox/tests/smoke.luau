-- Runs the actual entry points with a tiny in-process Roblox service double.
-- Validates event wiring and rendered choices, not pixels, engine API permissions or persistence.
math.randomseed(73)
local function signal()
    return {Connect=function(self,f) self.fire=f end}
end
local function obj()
    return {WaitForChild=function(self,k) return assert(self[k],k) end}
end
local function same(x) return x end
local UDim,UDim2,Vector2,Color3={new=same},{new=same,fromOffset=same,fromScale=same},{zero=0},{fromHex=same}
local Enum=setmetatable({},{__index=function() return setmetatable({},{__index=function(_,k) return k end}) end})
local task={spawn=function(f,...) f(...) end,wait=function(seconds) if seconds==.25 then return coroutine.yield() end return false end}
local time=0
local os={clock=function() time=time+1 return time end}
local player=obj()
player.UserId=73
player.PlayerGui={}
function player:GetAttribute() return nil end
function player:GetAttributeChangedSignal() return signal() end
local players={LocalPlayer=player,PlayerAdded=signal(),PlayerRemoving=signal(),GetPlayers=function() return {player} end}
local shared=obj()
local game={
    Players=players, ReplicatedStorage={Singularity=shared,WaitForChild=shared.WaitForChild},
    RunService={IsStudio=function() return true end},DataStoreService={},HttpService={},MarketplaceService={},
    BindToClose=function() end,GetService=function(self,key) return assert(self[key],key) end,
}
shared.Data=obj()
shared.Data.Catalog=require("../generated/Catalog")
shared.Data.Settings=require("../generated/Settings")
shared.Data.Research=require("../generated/Research")
shared.Model=require("../src/shared/Model")
shared.Market=require("../src/shared/Market")
local last
local inbox={}
local all={}
local Instance={}
function Instance.new(class)
    local x={class=class,Activated=signal(),AbsoluteSize={X=WIDTH,Y=HEIGHT}}
    table.insert(all,x)
    function x:GetChildren()
        local items={}
        for _,child in ipairs(all) do if child.Parent==self and not child.removed then table.insert(items,child) end end
        return items
    end
    function x:IsA(k) return k=="GuiObject" and (class=="TextLabel" or class=="TextButton" or class=="Frame") end
    function x:GetPropertyChangedSignal() return signal() end
    function x:Destroy() self.removed=true end
    if class=="RemoteEvent" then
        x.OnClientEvent=signal() x.OnServerEvent=signal()
        function x:FireServer(...) self.OnServerEvent.fire(player,...) end
        function x:FireClient(p,msg)
            if p~=player then inbox[p]=msg return end
            if not msg.design then last=msg end
            self.OnClientEvent.fire(msg)
        end
        shared.Command=x
    end
    return x
end
local function click(label)
    for i=#all,1,-1 do
        local x=all[i]
        if x.class=="TextButton" and not x.removed and string.find(x.Text,label,1,true) then
            x.Activated.fire()
            return
        end
    end
    error("missing button "..label)
end
local require=same
local script={Parent=obj()}
-- MODULES
local function server()
-- SERVER
end
local function client()
-- CLIENT
end
local loop=coroutine.create(server)
local function advance()
    time=time+7
    local ok,err=coroutine.resume(loop,true)
    assert(ok,err)
end
advance()
client()
click("1    Начать")
assert(last.me and last.month==0)
click("Собрать первую")
click("Инженер")
click("Начать обучение")
assert(last.me.project,last.note)
for _=1,20 do
    if last.me.project.left<=0 then break end
    click("Месяц")
end
click("Выпустить тихо")
click("Месяц")
assert(last.me.clients>0)
for _,tab in ipairs({"Модели","Рынок","Наука","Мощность","Финансы","Настройки"}) do click(tab) end
click("Площадки")
click("Арендовать зал")
assert(last.me.sites[1].work)
click("Остановить работы")
assert(#last.me.sites==0)
click("Игроки")
click("Лаборатория")
click("Начать опыт")
assert(#last.me.trials==1)
click("Мастерская")
click("В очередь   /   дообучение")
assert(#last.me.line==1)
click("Месяц")
assert(last.me.side and #last.me.line==0)
click("Настройки")
click("Тема   /")
click("Вернуться в меню")
assert(not last.me and last.slots["1"])
click("Продолжить")
assert(last.me.clients>0)
print("client/server smoke",WIDTH,HEIGHT,last.me.clients)

-- Exercise the production queue and remote routing with a second session.
click("Меню")
local guest={UserId=74}
players.PlayerAdded.fire(guest)
local function receive(...) shared.Command.OnServerEvent.fire(guest,...) end
click("Найти соперников")
receive("JoinQueue",1,1)
advance()
assert(last.multi and inbox[guest].multi and last.seat~=inbox[guest].seat)
click("Пауза")
assert(last.paused==last.seat)
receive("Pause")
assert(last.paused==last.seat)
click("Продолжить")
click("Готов")
receive("Next")
advance()
assert(last.month==1 and inbox[guest].month==1)
receive("Menu")
assert(inbox[guest].resume)
receive("Resume")
assert(inbox[guest].multi and inbox[guest].month==1)
click("Игроки")
click("Удержание сотрудников")
assert(last.me.loyal)
click("Финансы")
click("Предложить   /")
assert(last.me.offer and inbox[guest].inbox[1].kind=="peace")
receive("Agree",last.seat,last.me.offer.id)
assert(last.me.truces[tostring(inbox[guest].seat)]==13)
print("server matchmaking, readiness, pause, rejoin and pact OK")
-- A purchase notification alone cannot grant the palette.
local market=game.MarketplaceService
market.PromptGamePassPurchaseFinished=signal()
player.Parent=players
local attributes={}
function player:SetAttribute(k,v) attributes[k]=v end
local owns=false
function market:UserOwnsGamePassAsync(user,pass)
    assert(user==73 and pass==42)
    return owns
end
script.Parent.Supporter(42)
local finished=market.PromptGamePassPurchaseFinished.fire
finished(player,42,true)
assert(not attributes.SingularityGold)
owns=true
finished(player,41,true)
finished(player,42,false)
assert(not attributes.SingularityGold)
finished(player,42,true)
assert(attributes.SingularityGold)
-- Simulate two servers loading the same revision, plus a failed read.
local store={}
local disk,blob
function store:GetAsync(key) assert(key=="u73") return disk end
function store:UpdateAsync(_,change)
    local result=change(disk)
    if result then disk=result end
    return result
end
function game.DataStoreService:GetDataStore(name)
    assert(name=="SingularityStudio_1")
    return store
end
function game.HttpService:JSONEncode(data) blob=data return "copy" end
function game.HttpService:JSONDecode() return blob end
local db=script.Parent.Saves({SaveInStudio=true},1)
local first,stale=db.load(73),db.load(73)
first.dirty,stale.dirty=1,1
first.slots["1"]={month=80}
stale.slots["1"]={month=20}
db.flush(first)
db.flush(stale)
assert(first.rev==1 and not stale.online and disk.slots["1"].month==80)
function store:GetAsync() error("simulated failure") end
local failed=db.load(73)
failed.dirty=1
db.flush(failed)
assert(not failed.online and disk.rev==1)
print("pass ownership, stale saves and failed reads OK")
