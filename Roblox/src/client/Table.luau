--!nocheck
-- A match as one player sees it (Net/Party.cs). The server keeps the room and the clock, here is only their last state and the wishes of this player.
return function(D,R,link)
local Party={}
Party.__index=Party
local SEATED,PLAYING,CLOSED=2,3,5
function Party.new()
	return setmetatable({Stand=0,Trouble="",Room=nil,Mine=0,World=nil,Leads=false,Left=0,Halted=-1,Waiting=false,Rest=0,Ready={},Budget={},Talk={},signs={},wish=nil},Party)
end
-- ---- what the server says
function Party:Seen(room,mine)
	local old=self.Room
	setmetatable(room.Rules,D.Charter)
	-- The same rules stay the same object, so nobody is told about a change that did not happen.
	if old then
		local same=true
		for k,v in room.Rules do local w=old.Rules[k] if type(v)=="table" then if table.concat(v,"|")~=table.concat(w,"|") then same=false end elseif v~=w then same=false end end
		if same then room.Rules=old.Rules end
	end
	self.Room=room
	self.Mine=mine
	self.Leads=room.Host==mine
	if self.Stand~=CLOSED then self.Stand=if room.Playing then PLAYING else SEATED end
end
function Party:Clock(c)
	self.Left=c.Left self.Halted=c.Halted self.Waiting=c.Waiting self.Rest=c.Rest self.Ready=c.Ready self.Budget=c.Budget
end
function Party:Run(dt)
	if self.Stand~=PLAYING then return end
	if self.Halted>=0 then
		self.Rest=math.max(0,self.Rest-dt)
		if not self.Waiting and self.Budget[self.Halted+1] then self.Budget[self.Halted+1]=self.Rest end
	elseif self.Room.Rules.Seconds>0 then self.Left=math.max(0,self.Left-dt) end
end
function Party:Tell(sign,chair,text) self.signs[#self.signs+1]={Sign=sign,Chair=chair or -1,Text=text or ""} end
function Party:Hear(from,to,nick,text)
	self.Talk[#self.Talk+1]={From=from,To=to,Nick=nick,Text=text}
	if #self.Talk>300 then table.remove(self.Talk,1) end
	self:Tell(8,from,text)
end
function Party:Place(chair) for i,c in self.Room.Chairs do if c.Id==chair then return i-1 end end return -1 end

-- ---- what this player wants
function Party:Halt(on) link.Fire("halt",on==true) end
function Party:SetReady(on) self.Ready[self.Mine+1]=on==true link.Fire("ready",on==true,self.World and self.World.Month or 0) end
function Party:Say(text,to) link.Say(text,to or -1) end
-- Letters are sent when the player stops typing for a moment.
local function later(self,name,seconds,act)
	self.waits=self.waits or {}
	local mark={}
	self.waits[name]=mark
	task.delay(seconds,function() if self.waits[name]==mark then self.waits[name]=nil act() end end)
end
function Party:Wish(studio,home,team,ready)
	local me=self.Room.Chairs[self.Mine+1]
	local typed=studio~=me.Studio
	me.Home=home me.Team=team me.Ready=ready
	later(self,"wish",if typed then .6 else 0,function() link.Fire("wish",studio,home,team,ready) end)
end
-- Only the host.
function Party:SetTitle(v) self.Room.Title=v later(self,"title",.7,function() link.Fire("title",v) end) end
function Party:SetRules(c)
	if self.Stand~=SEATED or c:Block()~="" or c.Seats<#self.Room.Chairs then return false end
	self.Room.Rules=c
	link.Fire("rules",R.bare(c))
	return true
end
function Party:SetTeam(seat,team) self.Room.Chairs[seat+1].Team=team link.Fire("team",seat,team) end
function Party:SetOdds(seat,odds) self.Room.Chairs[seat+1].Odds=odds link.Fire("odds",seat,odds) end
function Party:SetClosed(on) self.Room.Closed=on link.Fire("closed",on) end
function Party:Kick(seat) link.Fire("kick",seat) end
function Party:Free(seat) if not self.Room.Chairs[seat+1].Here then self.Room.Chairs[seat+1].Free=not self.Room.Chairs[seat+1].Free link.Fire("free",seat) end end
function Party:Again() link.Fire("again") end
function Party:BeginBlock()
	if self.Stand~=SEATED then return "Партия уже идёт" end
	local who={}
	for i,c in self.Room.Chairs do who[i]=D.Entry.new(c.Studio,c.Home,c.Team,c.Odds) end
	local bad=D.World.GatherBlock(self.Room.Rules,who)
	if bad~="" then return bad end
	for _,c in self.Room.Chairs do if not c.Ready then return "Ждём, пока все нажмут «Готов»" end end
	return ""
end
function Party:Begin()
	if self:BeginBlock()~="" then return false end
	link.Fire("begin")
	return true
end
return Party
end
