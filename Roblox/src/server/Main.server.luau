local players=game:GetService("Players")
-- This place has a full-screen interface and no playable avatar.
players.CharacterAutoLoads=false
local shared=game:GetService("ReplicatedStorage"):WaitForChild("Singularity")
local config=require(script.Parent.Config)
local c=require(shared.Data.Catalog)
local settings=require(shared.Data.Settings)
local studies=require(shared.Data.Research)
local C=require(script.Parent.Campaign)(c,settings,studies,require(shared.Model),require(shared.Market))
local saves=require(script.Parent.Saves)(config,c.Schema)
require(script.Parent.Supporter)(config.SupporterPassId)

local remote=Instance.new("RemoteEvent")
remote.Name="Command"
local sessions,rooms,waiting,pending={},{},{},{}
local function attach(player)
    if sessions[player] then return end
    local a={player=player,credits=12,last=os.clock()}
    sessions[player]=a
    a.profile=saves.load(player.UserId)
    if sessions[player]~=a then return end
    for room in pairs(rooms) do
        if not room.w.over and room.members[player.UserId] then
            a.room=room a.id=room.members[player.UserId]
            room.w.firms[a.id].away=false
        end
    end
end
local function changed(a)
    if a.slot then a.profile.dirty=a.profile.dirty+1 end
end
local function send(a,note)
    if not a.profile then return end
    local msg={note=note,status=a.profile.status,slots={},queue=waiting[a]~=nil}
    for key,w in pairs(a.profile.slots) do msg.slots[key]={month=w.month,mode=w.mode,over=w.over} end
    local room=a.room
    if not room then
        for r in pairs(rooms) do if r.members[a.player.UserId] and not r.w.over then msg.resume=true end end
    end
    if room then
        local w,id=room.w,a.id
        local s=w.firms[id]
        msg.me=table.clone(s)
        msg.me.models={}
        msg.me.echo=nil
        msg.vote=w.vote
        msg.goal=w.goal or 1
        msg.winner=C.winner(w)
        msg.paused=room.paused
        msg.seat=id
        msg.allowance=math.floor(s.pause or 300)
        msg.turnover=w.turnover or {}
        for i,m in ipairs(s.models) do
            local item=table.clone(m)
            item.shares=nil
            msg.me.models[i]=item
        end
        msg.month,msg.over,msg.mode,msg.quote=w.month,w.over,w.mode,w.quote
        msg.speed,msg.multi,msg.ready=room.speed,w.people>1,room.ready[id]==true
        msg.ranks={}
        msg.public=w.public or {}
        msg.library={}
        msg.inbox={}
        local recent=0
        for j=math.max(1,#s.sales-11),#s.sales do recent=recent+s.sales[j] end
        msg.aid=math.floor(math.min(s.cash,1.2*recent/math.max(1,math.min(12,#s.sales))))
        msg.people=w.people
        for i,f in ipairs(w.firms) do
            if f.offer and f.offer.to==id and not f.closed then
                table.insert(msg.inbox,{id=f.offer.id,from=i,cash=f.offer.cash,name=f.name,kind=f.offer.kind,item=f.offer.item})
            end
            if i~=id and not f.closed then
                for index,m in ipairs(f.models) do
                    if not m.owner and (m.open or (not m.off and m.home==0 and i<=w.people)) then
                        table.insert(msg.library,{author=i,index=index,studio=f.name,name=m.name,licence=m.licence or (m.open and 3 or 0)})
                    end
                end
            end
            table.insert(msg.ranks,{id=i,name=f.name,team=f.team,engineers=f.engineers,researchers=f.researchers,income=f.income,own=i==id,standing=f.standing,closed=f.closed,away=f.away,clients=f.clients})
        end
        table.sort(msg.ranks,function(x,y) return x.standing>y.standing end)
        msg.plan=C.suggest(w,s,w.mode==2 and 32 or 1)
    end
    remote:FireClient(a.player,msg)
end
local function broadcast(room)
    for _,a in pairs(sessions) do if a.room==room then send(a) end end
end
local function leave(a)
    waiting[a]=nil
    local room=a.room
    if not room then return end
    if room.w.people>1 then
        room.w.firms[a.id].away=true
        room.ready[a.id]=nil
        if room.paused==a.id then room.paused=nil end
    end
    a.room,a.slot,a.id=nil,nil,nil
    for _,b in pairs(sessions) do if b.room==room then broadcast(room) return end end
    rooms[room]=nil
end
local function roomFor(w)
    local room={w=w,elapsed=0,speed=w.people>1 and 1 or 0,ready={},members={}}
    rooms[room]=true
    return room
end
local function match(queue)
    local team,names={},{}
    for a,entry in pairs(waiting) do
        if entry.goal~=queue.goal or entry.mode~=queue.mode then continue end
        table.insert(team,a)
        table.insert(names,"Студия "..#team)
        if #team==4 then break end
    end
    if #team<(queue.goal==2 and 4 or 2) then return end
    local room=roomFor(C.new(queue.mode-1,2,4,names))
    room.w.goal=queue.goal
    for i,a in ipairs(team) do
        a.room,a.id=room,i
        if queue.goal>1 then room.w.firms[i].team=queue.goal==2 and (i-1)%2+1 or 1 end
        room.members[a.player.UserId]=i
        waiting[a]=nil
    end
    broadcast(room)
end
local function step(room)
    C.step(room.w)
    room.elapsed,room.ready=0,{}
    for _,a in pairs(sessions) do if a.room==room then changed(a) end end
    broadcast(room)
end
local function valid(n,k) return type(n)=="number" and n>=1 and n<=k and n%1==0 end
local function receive(player,op,x,y,z,h)
    local a=sessions[player]
    if not a or not a.profile or type(op)~="string" or #op>20 then return end
    local now=os.clock()
    a.credits=math.min(12,a.credits+(now-a.last)*6)
    a.last=now
    if a.credits<1 then return end
    a.credits=a.credits-1
    if op=="Sync" then send(a) return end
    if op=="Menu" then leave(a) send(a) task.spawn(saves.flush,a.profile) return end
    local room=a.room
    if not room then
        if op=="Resume" then
            for r in pairs(rooms) do
                local id=r.members[player.UserId]
                if id and not r.w.over then
                    waiting[a]=nil a.room,a.id=r,id
                    r.w.firms[id].away=false broadcast(r) return
                end
            end
            send(a) return
        end
        if op=="JoinQueue" then
            for r in pairs(rooms) do
                if r.members[player.UserId] and not r.w.over then send(a) return end
            end
            if waiting[a] then waiting[a]=nil
            elseif valid(x,3) and valid(y,5) then waiting[a]={at=now,goal=x,mode=y} end
            send(a) return
        end
        if not valid(x,3) then return end
        local key=tostring(x)
        local w=a.profile.slots[key]
        if op=="New" and not w and valid(y,5) and valid(z,3) and valid(h,#c.States) then
            w=C.new(y-1,z,h,{"Ваша студия"})
            a.profile.slots[key]=w
        elseif op=="Erase" and w then
            a.profile.slots[key]=nil a.profile.dirty=a.profile.dirty+1 send(a) return
        elseif op~="Load" or not w then return end
        waiting[a]=nil
        a.room,a.slot,a.id=roomFor(w),key,1
        changed(a) send(a) return
    end
    local w=room.w
    if w.over then send(a) return end
    if op=="Pause" and w.people>1 then
        local s=w.firms[a.id]
        if room.paused==a.id then room.paused=nil
        elseif not room.paused and not s.closed and (s.pause or 300)>0 then room.paused=a.id end
        broadcast(room) return
    elseif op=="Next" then
        if w.people==1 then step(room) else room.ready[a.id]=not room.ready[a.id] send(a) end
        return
    elseif op=="Speed" and w.people==1 and (x==0 or valid(x,5)) then
        room.speed=x send(a) return
    elseif op=="Suggest" and valid(x,#c.Niches) then
        remote:FireClient(player,{design=C.suggest(w,w.firms[a.id],x)}) return
    end
    local response=C.command(w,a.id,op,x,y,z,h)
    changed(a) send(a,response)
    if w.people>1 then
        for _,b in pairs(sessions) do if b~=a and b.room==room then send(b) end end
    end
end
remote.OnServerEvent:Connect(receive)
remote.Parent=shared
players.PlayerAdded:Connect(attach)
for _,p in ipairs(players:GetPlayers()) do task.spawn(attach,p) end
local function close(p)
    pending[p]=true
    while p.writing do task.wait(.1) end
    saves.flush(p)
    pending[p]=nil
end
players.PlayerRemoving:Connect(function(player)
    local a=sessions[player]
    if a then
        leave(a) sessions[player]=nil
        if a.profile then close(a.profile) end
    end
end)
game:BindToClose(function()
    for _,a in pairs(sessions) do if a.profile then task.spawn(close,a.profile) end end
    while next(pending) do task.wait(.1) end
end)
local last,saveAt=os.clock(),os.clock()+60
while task.wait(.25) do
    local now=os.clock()
    local checked={}
    for _,q in pairs(waiting) do
        local key=q.goal*10+q.mode
        if now-q.at>=6 and not checked[key] then checked[key]=true match(q) end
    end
    for room in pairs(rooms) do
        local w=room.w
        if not w.over and room.paused then
            local s=w.firms[room.paused]
            s.pause=math.max(0,(s.pause or 300)-(now-last))
            if s.pause==0 then room.paused=nil broadcast(room) end
        elseif not w.over then
            room.elapsed=room.elapsed+(now-last)*room.speed
            local ready=w.people>1
            for i=1,w.people do
                local s=w.firms[i]
                if not s.away and not s.closed and not room.ready[i] then ready=false end
            end
            local limit=w.people==1 and config.SoloSeconds or w.month==c.Starts[w.mode+1].From and 180 or config.MatchSeconds
            if (ready and room.elapsed>=1) or room.elapsed>=limit then step(room) end
        end
    end
    last=now
    if now>=saveAt then
        for _,a in pairs(sessions) do if a.profile then task.spawn(saves.flush,a.profile) end end
        saveAt=now+60
    end
end
