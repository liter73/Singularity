--!nocheck
-- The server of the game. It keeps the worlds, carries out the commands of the players and writes the campaigns down.
-- Questions come through Ask and get an answer, wishes come through Wish, everything else goes to the client through News in the order in which it happens.
local Players=game:GetService("Players")
local Shared=game:GetService("ReplicatedStorage"):WaitForChild("Singularity")
Players.CharacterAutoLoads=false

local function remote(class,name) local x=Instance.new(class) x.Name=name x.Parent=Shared return x end
local Ask,Wish,News=remote("RemoteFunction","Ask"),remote("RemoteEvent","Wish"),remote("RemoteEvent","News")

local Settings=require(Shared.Settings)
local R=require(Shared.Kernel)
R.recall=setmetatable({},{__mode="k"})
local Rules=Shared.Rules
local D=R.build(require(Rules.Index),function(name) return require(Rules[name]) end)
require(Shared.Extras)(D,R)
local S=require(Rules.Shape)
local Codec=require(Shared.Codec)
local Orders=require(Shared.Orders)(D,S,R)
local Runner=require(script.Parent.Runner)(R)
local Store=require(script.Parent.Store)(Settings)
local Words=require(script.Parent.Words)
local Worlds=require(script.Parent.Worlds)(D,S,R,Codec,Orders,Runner)
local Talk=require(script.Parent.Talk)

local sessions={}
local FEW,MANY=3,8
local shop
local listing=false
local function send(player,kind,...) if player.Parent then News:FireClient(player,kind,...) end end
local function changed(s) -- the profile as the menu shows it
	local cards={}
	for k,c in s.profile.data.cards do
		cards[k]=c
		if c.Edition~=S.Edition then cards[k]=table.clone(c) cards[k].Month=-1 end
	end
	s.send("profile",{slots=if s.archive then MANY else FEW,cards=cards,pasts=s.profile.data.pasts,patron=s.patron==true,archive=s.archive==true})
end
local function told(s) s.send("saved",s.profile.say,s.profile.trouble~=nil or s.profile.lost==true) end

local Rooms
Rooms=require(script.Parent.Rooms)(D,S,R,Orders,Worlds,Words,{
	talk=function(room) Talk.Seat(room) end,
	untalk=function(room) Talk.Close(room) end,
	listed=function()
		if listing then return end
		listing=true
		task.delay(.5,function() listing=false for _,s in sessions do if s.ready and not s.room then s.send("rooms",Rooms.List(s)) end end end)
	end,
	played=function(s) shop.Award(s.player.UserId,"Match") end,
	finished=function(s,past) s.keep(past) end,
})
shop=require(script.Parent.Shop)(Settings,Store,{
	session=function(player) return sessions[player] end,
	changed=function(s) if s.ready then changed(s) end end,
	thanked=function() for _,s in sessions do if s.ready then s.send("thanks",shop.Thanks()) end end end,
})

-- ---- campaigns of one player
local function card(s,solo)
	local c=solo.stage:Ask(Worlds.Card)
	if c then s.profile.data.cards[tostring(solo.slot)]=c end
end
-- Writes the campaign down if something has changed. All ways that lead here wait for each other.
local function save(s,leave)
	while s.saving do task.wait(.1) end
	if s.profile==nil then return end
	s.saving=true
	local solo=s.solo
	-- First the mark in the profile: a server that has lost the profile must not write a world either.
	local good=Store.Keep(s.profile) or not s.profile.online and not s.profile.lost
	if good and solo and solo.dirty then
		solo.dirty=false
		local b=solo.stage:Pack()
		if b then
			solo.copy=b
			card(s,solo)
			good=Store.Put(s.profile,solo.slot,b)
		else good=false end
		if not good then solo.dirty=true end
	end
	if (leave or solo and good) and not Store.Keep(s.profile,leave) and s.profile.online then good=false end
	s.saving=false
	if s.gone or leave then return end
	if s.profile.lost then s.player:Kick("Партия открыта на другом сервере Roblox. Чтобы не потерять сохранения, играйте там.") return end
	if s.profile.online then s.profile.say=if good then "Партии хранятся в облаке Roblox. Последняя запись только что." else "Последняя запись не удалась, скоро будет новая попытка." s.send("saved",s.profile.say,not good) end
end
local function close(s) -- the campaign is put away before another world opens
	local solo=s.solo
	if not solo then return end
	if solo.dirty then save(s) end
	solo.stage.dead=true
	if s.solo==solo then s.solo=nil end
end
local function slot(s,v) return type(v)=="number" and v%1==0 and v>=0 and v<(if s.archive then MANY else FEW) end

local Answers={}
Answers["do"]=function(s,name,with)
	if not Orders.Known(name) or type(with)~="table" then return false end
	-- Names that the player has typed.
	for i,how in S.Orders[name] do
		if i==1 then continue end
		local box=with[i-1]
		local v=type(box)=="table" and box.v
		local texts={}
		if how[1]=="s" and (name=="Start" or name=="Recast" or name=="Rename") then texts[1]=v
		elseif how[1]=="Follow" and type(v)=="table" then texts[1]=v.Base
		elseif type(how[1])=="table" and how[1][2]=="Follow" and type(v)=="table" then for j,x in v do if j>32 then return false end if type(x)=="table" then texts[#texts+1]=x.Base end end end
		for _,t in texts do
			if type(t)~="string" or t=="" then continue end
			if #t>200 or Words.Clean(t,60)~=string.gsub(string.gsub(t,"^%s+",""),"%s+$","") then return false,nil,Words.Bad end
			local bad=Words.Fault(s.player,t)
			if bad~="" and not (bad==Words.Down and not s.room) then return false,nil,bad end
		end
	end
	local room=s.room
	if room then
		if not room.stage or room.over then return false end
		local at
		for i,c in room.chairs do if c.s==s then at=i end end
		if not at then return false end
		return room.stage:Do(at-1,name,with)
	end
	local solo=s.solo
	if not solo then return false end
	local good,seq=solo.stage:Do(0,name,with)
	if good then solo.dirty=true end
	return good,seq
end
function Answers.step(s)
	local solo=s.solo
	if s.room or not solo or solo.stepping then return false end
	solo.stepping=true
	local good,seq=solo.stage:Step()
	solo.stepping=false
	if not good then
		-- The rules have failed in the middle of a month. The world goes back to the last record.
		solo.stage.dead=true
		local b=solo.copy
		local stage=b and Worlds.Load(b,s.send)
		if stage then s.solo={stage=stage,slot=solo.slot,copy=b,dirty=false} else s.solo=nil end
		s.send("say","В партии случилась ошибка. Она вернулась к последнему сохранению.")
		return false
	end
	if not seq then return false end
	solo.dirty=true
	if solo.stage.world:Over() and s.solo==solo then
		local past=solo.stage:Ask(function(w) return Worlds.Past(w,0) end)
		if past then
			s.keep(past)
			local id=s.player.UserId
			shop.Award(id,"Finish")
			if past.Place==1 and not past.Closed then shop.Award(id,"First") end
			if not past.Closed then task.spawn(shop.Finished,id,past.Mode,past.Stake) end
		end
		task.spawn(save,s)
	end
	return true,seq
end
function Answers.load(s,at)
	if s.room or not slot(s,at) then return false end
	if s.solo and s.solo.slot==at then
		local seq=s.solo.stage:Show(s.send,0)
		return seq~=nil,seq
	end
	close(s)
	local b,trouble=Store.Load(s.profile,at)
	if not b then if trouble then s.send("say",trouble) end return false end
	if s.gone or s.room then return false end
	local stage=Worlds.Load(b,s.send)
	if not stage then
		local c=s.profile.data.cards[tostring(at)]
		if c then c.Edition=0 changed(s) end
		return false
	end
	s.solo={stage=stage,slot=at,copy=b,dirty=false}
	return true,stage.seq
end
function Answers.new(s,at,code,name)
	if s.room or not slot(s,at) or type(code)~="string" or #code>64 then return false end
	name=Words.Clean(name,D.World.NameLimit or 20)
	local bad=Words.Fault(s.player,name)
	if bad==Words.Bad then return false,nil,bad end
	if s.solo and s.solo.slot==at then s.solo.stage.dead=true s.solo=nil else close(s) end
	if s.gone or s.room then return false end
	local stage=Worlds.New(code,name,s.send)
	if not stage then return false end
	s.solo={stage=stage,slot=at,dirty=true}
	task.spawn(function() save(s) if not s.gone then changed(s) end end)
	return true,stage.seq
end
function Answers.erase(s,at)
	if type(at)~="number" or at%1~=0 or at<0 or at>=MANY then return false end
	while s.saving do task.wait(.1) end
	if s.solo and s.solo.slot==at then s.solo.stage.dead=true s.solo=nil end
	s.profile.data.cards[tostring(at)]=nil
	local good=Store.Drop(s.profile,at)
	task.spawn(save,s)
	return good
end
function Answers.open(s,studio,home,rules,closed) close(s) return Rooms.Open(s,studio,home,rules,closed) end
function Answers.join(s,id,studio,home) close(s) return Rooms.Join(s,id,studio,home) end

-- ---- wishes without an answer
local Quiet={}
function Quiet.quit(s) Rooms.Leave(s,true) s.send("rooms",Rooms.List(s)) changed(s) end
-- Settings are only kept, the client reads them itself. They must be small and plain.
local function small(v,deep)
	if type(v)=="table" then
		if deep>3 then return nil end
		local r,n={},0
		for k,x in v do
			n+=1
			if n>64 or type(k)~="string" and type(k)~="number" or type(k)=="string" and #k>40 then return nil end
			r[k]=small(x,deep+1)
		end
		return r
	elseif type(v)=="string" then return if #v<=200 and utf8.len(v) then v else nil
	elseif type(v)=="number" then return if v==v and math.abs(v)<1e15 then v else nil
	elseif type(v)=="boolean" then return v end
	return nil
end
function Quiet.settings(s,v) if type(v)=="table" then s.profile.data.settings=small(v,0) end end
function Quiet.forget(s) table.clear(s.profile.data.pasts) end
-- Lines of friends next to own campaigns. Only real lines are kept, and a name in them is checked like any other.
function Quiet.friends(s,lines)
	local pasts=s.profile.data.pasts
	if type(lines)~="table" or #lines~=#pasts then return end
	for i,p in pasts do
		if type(lines[i])~="table" then continue end
		local r={}
		for j=1,math.min(4,#lines[i]) do
			local text=lines[i][j]
			local e=if type(text)=="string" and #text<2500 then D.Epilogue.Read(text) else nil
			if e and Words.Fault(s.player,e.Name)=="" then r[#r+1]=text end
		end
		p.Friends=r
	end
end
function Quiet.best(s,mode) if type(mode)=="number" and D.Starts.All[mode+1] then s.send("best",mode,shop.Best(s,mode)) end end

-- ---- how much one player may ask: a store of tokens that fills again
local costs={["do"]=1,step=1,load=6,new=10,erase=6,open=6,join=6,best=4,settings=2,friends=4}
local function may(s,kind)
	local now=os.clock()
	s.tokens=math.min(60,s.tokens+(now-s.asked)*20)
	s.asked=now
	local cost=costs[kind] or 1
	if s.tokens<cost then return false end
	s.tokens-=cost
	return true
end
Ask.OnServerInvoke=function(player,kind,...)
	local s=sessions[player]
	local act=type(kind)=="string" and Answers[kind]
	if not s or not s.ready or not act or not may(s,kind) then return nil end
	-- Questions of one player wait for each other, a new world does not open while the old one is being written down.
	if s.busy then
		if #s.line>=12 then return nil end
		s.line[#s.line+1]=coroutine.running()
		coroutine.yield()
	end
	s.busy=true
	local got
	if s.gone then got={n=1} else
		got=table.pack(pcall(act,s,...))
		if not got[1] then warn("Singularity, "..kind..": "..tostring(got[2])) got={n=1} end
	end
	s.busy=false
	local other=table.remove(s.line,1)
	if other then s.busy=true task.defer(other) end
	return table.unpack(got,2,got.n)
end
Wish.OnServerEvent:Connect(function(player,kind,...)
	local s=sessions[player]
	if type(kind)=="string" and kind=="hello" and s then s.hello=true return end
	if not s or not s.ready or type(kind)~="string" or not may(s,kind) then return end
	if Quiet[kind] then Quiet[kind](s,...) else Rooms.Wish(s,kind,...) end
end)

-- ---- players come and go
local function come(player)
	if sessions[player] then return end
	local s={player=player,tokens=60,asked=os.clock(),line={}}
	sessions[player]=s
	function s.send(...) send(player,...) end
	function s.keep(past)
		local d=s.profile.data
		d.pasts[#d.pasts+1]=past
		while #d.pasts>60 do table.remove(d.pasts,1) end
		changed(s)
	end
	s.profile=Store.Open(player.UserId,function() return s.gone or not player.Parent end)
	if not s.profile then return end
	shop.Greet(s)
	-- The client says when it can listen.
	local from=os.clock()
	while not s.hello and not s.gone and os.clock()-from<60 do task.wait(.1) end
	if s.gone then return end
	s.ready=true s.wrote=os.clock()
	s.send("shop",shop.Card())
	told(s)
	changed(s)
	s.send("begin",s.profile.data.settings)
	s.send("rooms",Rooms.List(s))
	task.spawn(function() s.send("thanks",shop.Thanks()) end)
end
local function go(player)
	local s=sessions[player]
	if not s or s.gone then return end
	s.gone=true
	Rooms.Leave(s,false)
	if s.profile then
		save(s,true)
		if s.solo then s.solo.stage.dead=true end
	end
	sessions[player]=nil
end
Players.PlayerAdded:Connect(come)
Players.PlayerRemoving:Connect(go)
for _,p in Players:GetPlayers() do task.spawn(come,p) end
game:BindToClose(function()
	local left=0
	for player in table.clone(sessions) do left+=1 task.spawn(function() go(player) left-=1 end) end
	-- Those who are already going are waited for as well.
	local from=os.clock()
	while (left>0 or next(sessions)) and os.clock()-from<27 do task.wait(.1) end
end)

-- Campaigns are written down from time to time, one player after another.
task.spawn(function()
	while true do
		task.wait(5)
		for _,s in table.clone(sessions) do
			if s.ready and not s.gone and os.clock()-s.wrote>=Store.Every then
				s.wrote=os.clock()
				task.spawn(save,s)
			end
		end
	end
end)
game:GetService("RunService").Heartbeat:Connect(Rooms.Run)
