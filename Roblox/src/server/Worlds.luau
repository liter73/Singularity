--!nocheck
--!optimize 2
-- Worlds on the server. Everybody who plays in a world has a copy; the server alone changes it and sends what has changed.
-- All functions that touch a world wait for their turn in Runner.
return function(D,S,R,Codec,Orders,Runner)
local Worlds={}
local World=D.World
local Encoding=game:GetService("EncodingService")
-- A whole world is large, so it travels compressed.
local function pressed(b) return Encoding:CompressBuffer(b,Enum.CompressionAlgorithm.Zstd,1) end
-- Every message about a world has a number that only grows, whatever world it is about. A client waits for the number that an answer names.
local count=0
local function number() count+=1 return count end
Worlds.Number=number

local Stage={}
Stage.__index=Stage
local function stage(w,seats) return setmetatable({world=w,mirror=Codec.mirror(w,S,R),seats=seats or {},seq=number()},Stage) end
-- seats: who sees the world, a function send(kind,...) for every one.
function Stage:Tell(kind,...) for _,send in self.seats do send(kind,...) end end
function Stage:Spread() self.seq=number() self:Tell("patch",self.seq,self.mirror:Changes()) return self.seq end
function Stage:Do(seat,name,with)
	local fine,good,seq=Runner.Do(function()
		if self.dead then return false end
		local good=Orders.Run(self.world,seat,name,with)
		return good,self:Spread()
	end)
	if fine then return good,seq end
	-- The command has failed in the middle. Whatever it has changed, everybody sees the same.
	return false,select(2,Runner.Do(function() if not self.dead then return self:Spread() end return nil end))
end
-- A month. False if the rules have failed: then the world cannot be trusted any more.
function Stage:Step()
	return Runner.Do(function()
		if self.dead or self.world:Over() then return nil end
		self.world:Step()
		return self:Spread()
	end)
end
-- Something that the server itself does with the world between two months.
function Stage:Change(f) return Runner.Do(function() if self.dead then return nil end f(self.world) return self:Spread() end) end
-- The whole world for somebody who has just come. join puts them on the list in the same moment, so that no change falls between.
function Stage:Show(send,seat,join)
	return select(2,Runner.Do(function()
		if self.dead then return nil end
		local b=pressed(self.mirror:Whole())
		if join then join() end
		send("world",self.seq,seat,b)
		return self.seq
	end))
end
function Stage:Pack() return select(2,Runner.Do(function() return Codec.pack(self.mirror,true) end)) end
function Stage:Ask(f) return select(2,Runner.Do(function() return f(self.world) end)) end

local function open(w,seats)
	local x=stage(w,seats)
	local b=pressed(x.mirror:Begin())
	for i,send in x.seats do send("world",x.seq,i-1,b) end
	return x
end
-- A campaign of one player.
function Worlds.New(code,name,send)
	local good,x=Runner.Do(function()
		local key=D.Codes.Read(code)
		if not key then return nil end
		return open(if name=="" then World.Create3(key) else World.Create3(key,name),{send})
	end)
	return if good then x else nil
end
function Worlds.Load(b,send)
	local good,x=Runner.Do(function()
		local w=Codec.unpack(b,D,S,S.Edition)
		if not w or w.Match~=nil then return nil end
		w.Seat=0
		return open(w,{send})
	end)
	return if good then x else nil
end
-- A match. who: entries, sends: functions in the order of the seats.
function Worlds.Gather(seed,rules,who,with,sends)
	local good,x=Runner.Do(function()
		local w=World.Gather(seed,rules,who)
		with(w)
		return open(w,sends)
	end)
	return if good then x else nil
end

-- ---- what the menu shows about a campaign
function Worlds.Card(w)
	local me=w:Me()
	local sites={}
	local order={me}
	for _,s in w.Studios do if s~=me and not s.Closed then order[#order+1]=s end end
	for _,s in order do
		if s.Closed then continue end
		local own={}
		for _,x in s.Sites do if x.MW>0 then own[#own+1]={x.State,x.MW,x.Since,table.find(w.Studios,s)-1} end end
		table.sort(own,function(a,b) return a[2]>b[2] end)
		for _,x in own do if #sites<120 then sites[#sites+1]=x end end
	end
	return {Name=me.Name,Month=w.Month,Place=w:Place(me),Of=#w.Studios,Cash=me.Cash,Models=#me.Models,Over=w:Over(),Closed=me.Closed,Seat=0,Mode=w.Mode,Code=D.Codes.Of(w),Sites=sites,Edition=S.Edition}
end
function Worlds.Past(w,seat,with)
	local s=w.Studios[seat+1]
	local made,largest=0,0
	for _,m in s:Made() do made+=1 largest=math.max(largest,m.Design:Size()) end
	local won=false
	if w.Match then for _,r in w:Results() do if r.Won and table.find(r.Studios,s) then won=true end end end
	return {Name=s.Name,Place=w:Place(s),Of=#w.Studios,Stake=w:Standing(s),Month=w.Month,Closed=s.Closed,Models=made,Largest=largest,Day=os.date("!%d.%m.%Y"),With=with or "",Won=won,Mode=w.Mode,Line=if w.Match then "" else D.Epilogue.Of(w):Encode(),Friends={}}
end
return Worlds
end
