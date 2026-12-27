--!nocheck
--!optimize 2
-- Matches of two to four players on one server of Roblox: the table where they gather, the common clock, pauses, leaving and coming back (Net/Host.cs).
-- The host only decides about the rules. The world lives on the server, so a match does not end when the host leaves: the next player takes the role.
return function(D,S,R,Orders,Worlds,Words,hooks)
local Rooms={}
-- The shortest month when everybody is ready, how long a match waits for somebody who has lost the connection, the first moments of a match, how long an empty match stays.
Rooms.Shortest=3 Rooms.Patience=180 Rooms.Remembering=60 Rooms.Empty=60
local CAME,LEFT,BACK,GIVEN,BEGAN,MONTH,HALTED,RESUMED,RULES,CHANGED,OVER,CLOSED=0,1,2,3,4,5,6,7,9,10,11,12
local NICK,TITLE,NAME=16,30,D.World.NameLimit or 20
local all={}
Rooms.All=all
local count,chairs=0,0
local Room={}
Room.__index=Room

local function cut(s,most) return if utf8.len(s) and utf8.len(s)>most then string.sub(s,1,utf8.offset(s,most+1)-1) else s end
local function index(room,s) for i,c in room.chairs do if c.s==s and s~=nil then return i end end return nil end
local function lower(s) return R.lower(s) end

-- ---- what the players hear
function Room:Tell(kind,...) for _,c in self.chairs do if c.s then c.s.send(kind,...) end end end
function Room:Sign(sign,chair,text,but) for _,c in self.chairs do if c.s and c~=but then c.s.send("sign",sign,chair or -1,text or "") end end end
function Room:Card()
	local list={}
	for i,c in self.chairs do list[i]={Id=c.id,Nick=c.nick,Studio=c.studio,Home=c.home,Team=c.team,Odds=c.odds,Ready=c.ready,Here=c.s~=nil,Ping=c.ping,Free=c.free,User=c.user,Star=c.star} end
	return {Id=self.id,Title=self.title,Rules=R.bare(self.rules),Chairs=list,Host=self.host-1,Closed=self.closed,Fixed=false,Playing=self.playing}
end
function Room:Show()
	local card=self:Card()
	for i,c in self.chairs do if c.s then c.s.send("room",card,i-1) end end
	hooks.listed()
end
function Room:Beat() self:Tell("clock",{Left=self.left,Halted=self.halted-1,Waiting=self.waiting,Rest=self.rest,Ready=table.clone(self.ready),Budget=table.clone(self.budget)}) end
function Rooms.List(s)
	local r={}
	for _,x in all do
		local here,mine=0,false
		for _,c in x.chairs do if c.s then here+=1 elseif c.user==s.player.UserId then mine=true end end
		if x.barred[s.player.UserId] or x.playing and x.over then continue end
		r[#r+1]={Id=x.id,Title=x.title,Host=x.chairs[x.host].nick,Players=here,Seats=if x.playing then #x.chairs else x.rules.Seats,Month=if x.playing then (if x.stage then x.stage.world.Month else 0) else -1,Closed=x.closed and not mine,Mine=mine or x.playing and x:Spare()~=nil}
	end
	table.sort(r,function(a,b) return a.Id<b.Id end)
	return r
end

-- ---- names
function Room:Taken(name,but)
	if D.World.NameBlock(name)~="" then return true end
	for _,c in self.chairs do if c~=but and lower(c.studio)==lower(name) then return true end end
	return false
end
function Room:Studio(wanted,nick,but)
	if wanted~="" and not self:Taken(wanted,but) then return wanted end
	local plain=cut("Студия "..nick,NAME-2)
	local name=plain
	for i=2,9 do if not self:Taken(name,but) then break end name=plain.." "..i end
	return name
end
function Room:Nick(player,but)
	local plain=cut(player.DisplayName,NICK)
	local name=plain
	for i=2,9 do
		local taken=false
		for _,c in self.chairs do if c~=but and lower(c.nick)==lower(name) then taken=true end end
		if not taken then break end
		name=cut(plain,NICK-2).." "..i
	end
	return name
end
local function home(code) for _,x in D.States.All do if x.Code==code then return code end end return "CA" end
local function chair(room,s,studio,where)
	chairs+=1
	local nick=room:Nick(s.player)
	local blue,red=0,0
	for _,c in room.chairs do if c.team==0 then blue+=1 else red+=1 end end
	return {id=chairs,user=s.player.UserId,s=s,nick=nick,studio=room:Studio(studio,nick),home=home(where),team=if blue>red then 1 else 0,odds=1,ready=false,ping=0,free=false,star=s.patron==true}
end

-- ---- the table
local function checked(s,studio)
	studio=Words.Clean(studio,NAME)
	local bad=Words.Fault(s.player,studio)
	return if bad=="" then studio else "",bad
end
function Rooms.Open(s,studio,where,rules,closed)
	if s.room then return false,"Вы уже в комнате." end
	rules=Orders.Read(rules,"Charter")
	if not rules or rules:Block()~="" then rules=D.Charter.new() end
	studio=checked(s,studio)
	if s.room or s.gone then return false end
	count+=1
	local room=setmetatable({id=count,title=cut("Партия "..s.player.DisplayName,TITLE),rules=rules,chairs={},host=1,closed=closed==true,playing=false,barred={},left=0,halted=0,waiting=false,rest=0,ready={},budget={},spent=0},Room)
	room.chairs[1]=chair(room,s,studio,where)
	room.chairs[1].ready=true
	s.room=room
	all[room.id]=room
	hooks.talk(room)
	room:Show()
	return true
end
-- The place that waits for a new player in a running match.
function Room:Spare() for i,c in self.chairs do if not c.s and c.free then return i end end return nil end
function Rooms.Join(s,id,studio,where)
	local room=all[id]
	if s.room then return false,"Вы уже в комнате." end
	if not room or room.playing and room.over then return false,"Эта партия уже закончилась." end
	local user=s.player.UserId
	if room.barred[user] then return false,"Хозяин закрыл вам вход в эту партию." end
	local at
	for i,c in room.chairs do if c.user==user and not c.s then at=i end end
	if not at and room.closed then
		local host=room.chairs[room.host].user
		local good,friend=pcall(function() return s.player:IsFriendsWithAsync(host) end)
		if not good or not friend then return false,"Эта комната только для друзей хозяина." end
	end
	studio=checked(s,studio)
	if s.room or s.gone or all[id]~=room then return false,"Комната уже закрылась." end
	if not room.playing then
		if #room.chairs>=room.rules.Seats then return false,"Все места уже заняты." end
		local c=chair(room,s,studio,where)
		room.chairs[#room.chairs+1]=c
		s.room=room
		hooks.talk(room)
		room:Show()
		room:Sign(CAME,c.id,c.nick,c)
		return true
	end
	at=if room.starting then nil elseif at and not room.chairs[at].s then at else room:Spare()
	if not at then return false,"Партия уже идёт. Хозяин может отдать вам место игрока, который вышел." end
	local c=room.chairs[at]
	c.s=s c.user=user c.nick=room:Nick(s.player,c) c.free=false c.star=s.patron==true
	s.room=room
	room.empty=nil
	if not room.chairs[room.host].s then room.host=at end
	-- Everybody hears that the studio has its player back, he himself gets the whole world.
	room.stage:Change(function(w) w.Match.Nicks[at]=c.nick w:Leave2_StudioBoolean(w.Studios[at],false) end)
	if c.s~=s then return false end
	room.stage:Show(s.send,at-1,function() room.stage.seats[at]=s.send end)
	if c.s~=s then room.stage.seats[at]=nil return false end
	hooks.talk(room)
	room:Show()
	if room.waiting then room:Wait() else room:Beat() end
	s.send("sign",BEGAN,-1,"")
	room:Sign(BACK,c.id,c.nick,c)
	return true
end

local function drop(room) all[room.id]=nil if room.stage then room.stage.dead=true end hooks.untalk(room) hooks.listed() end
local function pass(room) for i,c in room.chairs do if c.s then room.host=i c.ready=true return end end end
-- Somebody goes. polite: he has said so, nobody waits for him.
function Rooms.Leave(s,polite)
	local room=s.room
	if not room then return end
	s.room=nil
	local at=index(room,s)
	if not at then return end
	local c=room.chairs[at]
	c.s=nil c.ready=false c.ping=0
	if not room.playing then
		table.remove(room.chairs,at)
		if #room.chairs==0 then drop(room) return end
		if room.host==at then pass(room) elseif room.host>at then room.host-=1 end
		hooks.talk(room)
		room:Show()
		room:Sign(LEFT,c.id,c.nick)
		return
	end
	if room.host==at then pass(room) end
	if room.starting then return end -- the start itself will notice it
	room.stage.seats[at]=nil
	room.ready[at]=false
	local left=0
	for _,x in room.chairs do if x.s then left+=1 end end
	if left==0 then
		if room.over then drop(room) return end
		room.empty=Rooms.Empty
	end
	hooks.talk(room)
	room:Show()
	if not room.over and not room.stage.world.Studios[at].Closed then
		if room.rules.Absent==1 and not polite and left>0 then room.rest=Rooms.Patience room:Wait()
		else
			room:Gone(at)
			if room.halted==at then room:Resume() end
		end
	end
	room:Sign(LEFT,c.id,c.nick)
end
function Room:Gone(at) self.stage:Change(function(w) if not self.chairs[at].s then w:Leave2_StudioBoolean(w.Studios[at],true) end end) self:Sign(GIVEN) end

-- ---- wishes. Every one checks who asks and when.
local Wishes={}
local function whole(v,low,high) return type(v)=="number" and v%1==0 and v>=low and v<=high end
function Wishes.wish(room,s,c,studio,where,team,ready)
	if room.playing then return end
	local bad=""
	if type(studio)=="string" and studio~=c.studio then
		studio,bad=checked(s,studio)
		if room.playing or c.s~=s then return end
		c.studio=room:Studio(studio,c.nick,c)
	end
	c.home=home(where)
	if whole(team,0,1) then c.team=team end
	c.ready=ready==true or room.chairs[room.host]==c
	room:Show()
	if bad~="" then s.send("say",bad) end
end
function Wishes.title(room,s,c,text)
	if room.playing or room.chairs[room.host]~=c then return end
	text=Words.Clean(text,TITLE)
	local bad=Words.Fault(s.player,text)
	if room.playing then return end
	if text~="" and bad=="" then room.title=text end
	room:Show()
	if bad~="" then s.send("say",bad) end
end
function Wishes.rules(room,s,c,rules)
	rules=Orders.Read(rules,"Charter")
	if room.playing or room.chairs[room.host]~=c then return end
	if rules and rules:Block()=="" and rules.Seats>=#room.chairs then
		room.rules=rules
		-- New rules have to be accepted again.
		for _,x in room.chairs do x.ready=x==c end
		room:Show()
		room:Sign(RULES,nil,nil,c)
	else room:Show() end
end
function Wishes.team(room,_,c,seat,team) if not room.playing and room.chairs[room.host]==c and whole(seat,0,#room.chairs-1) and whole(team,0,1) then room.chairs[seat+1].team=team room:Show() end end
function Wishes.odds(room,_,c,seat,odds) if not room.playing and room.chairs[room.host]==c and whole(seat,0,#room.chairs-1) and table.find(D.Charter.Odds,odds) then room.chairs[seat+1].odds=odds room:Show() end end
function Wishes.closed(room,_,c,on) if room.chairs[room.host]==c then room.closed=on==true room:Show() end end
function Wishes.kick(room,_,c,seat)
	if room.chairs[room.host]~=c or not whole(seat,0,#room.chairs-1) then return end
	local x=room.chairs[seat+1]
	if x==c or not x.s then return end
	local s=x.s
	room.barred[x.user]=true
	s.send("sign",CLOSED,-1,"Хозяин убрал вас из партии.")
	Rooms.Leave(s,true)
end
function Wishes.free(room,_,c,seat)
	if room.chairs[room.host]~=c or not room.playing or not whole(seat,0,#room.chairs-1) then return end
	local x=room.chairs[seat+1]
	if not x.s then x.free=not x.free room:Show() end
end
function Room:Block()
	if self.playing then return "Партия уже идёт" end
	local who={}
	for i,c in self.chairs do who[i]=D.Entry.new(c.studio,c.home,c.team,c.odds) if not c.ready then return "Ждём, пока все нажмут «Готов»" end end
	return D.World.GatherBlock(self.rules,who),who
end
function Wishes.begin(room,_,c)
	if room.chairs[room.host]~=c or room.starting then return end
	local bad,who=room:Block()
	if bad~="" then room:Show() return end
	room.starting=true
	room.playing=true room.over=false
	local sends,nicks,keys={},{},{}
	for i,x in room.chairs do sends[i]=x.s.send nicks[i]=x.nick keys[i]="" end
	local stage=Worlds.Gather(math.random(1,999999),room.rules,who,function(w)
		local m=w.Match
		m.Tag="" m.Room=room.id m.Title=room.title m.Nicks=nicks m.Keys=keys
	end,sends)
	room.starting=nil
	if not stage then room.playing=false room:Show() room:Tell("say","Не получилось начать партию. Попробуйте ещё раз.") return end
	room.stage=stage
	room.ready={} room.budget={}
	for i in room.chairs do room.ready[i]=false room.budget[i]=room.rules.Pause end
	room.spent=0 room.halted=0 room.waiting=false room.rest=0
	-- Time to look around and to put the first model together.
	room.left=if room.rules.Seconds==0 then 0 else math.max(room.rules.Seconds,room.rules.Prepare)
	room:Show() room:Beat()
	room:Sign(BEGAN)
	-- Somebody may have gone while the world was made.
	for i,x in room.chairs do if not x.s then stage.seats[i]=nil room:Gone(i) else hooks.played(x.s) end end
	local left=0
	for _,x in room.chairs do if x.s then left+=1 end end
	if left==0 then room.empty=Rooms.Empty end
end
-- The same people sit down to a new match.
function Wishes.again(room,_,c)
	if not room.playing or room.chairs[room.host]~=c or room.starting then return end
	room.stage.dead=true
	room.stage=nil room.playing=false room.over=false room.turning=false room.halted=0 room.waiting=false
	local stay={}
	for _,x in room.chairs do if x.s then x.ready=x==c x.free=false stay[#stay+1]=x end end
	room.chairs=stay
	room.host=table.find(stay,c)
	hooks.talk(room)
	room:Show()
	room:Sign(CHANGED)
end
function Wishes.ready(room,_,c,on,month)
	if not room.playing or not room.stage or month~=room.stage.world.Month then return end
	room.ready[table.find(room.chairs,c)]=on==true
	room:Beat()
end
function Wishes.halt(room,_,c,on)
	if not room.playing or not room.stage or room.over then return end
	local at=table.find(room.chairs,c)
	if on then
		if room.halted>0 or room.budget[at]<1 then return end
		room.halted=at room.waiting=false room.rest=room.budget[at]
		room:Beat() room:Sign(HALTED,c.id)
	elseif room.halted>0 and (room.halted==at or room.host==at) then
		if room.waiting then room:Give() else room:Resume() end
	end
end
function Rooms.Wish(s,kind,...)
	local room=s.room
	local act=Wishes[kind]
	if not act then return false end
	local at=room and index(room,s)
	if at then act(room,s,room.chairs[at],...) end
	return true
end

-- ---- the common clock
function Room:Missing()
	for i,c in self.chairs do local x=self.stage.world.Studios[i] if not c.s and not x.Away and not x.Closed then return i end end
	return nil
end
function Room:Wait()
	local who=self:Missing()
	if not who then self:Resume() return end
	local fresh=not self.waiting
	self.halted=who self.waiting=true
	self:Beat()
	if fresh then self:Sign(HALTED,self.chairs[who].id) end
end
function Room:Give()
	for i,c in self.chairs do local x=self.stage.world.Studios[i] if not c.s and not x.Away and not x.Closed then self:Gone(i) end end
	self:Resume()
end
function Room:Resume() self.halted=0 self.waiting=false self.rest=0 self:Beat() self:Sign(RESUMED) end
function Room:Busy()
	for i,c in self.chairs do if c.s and not self.stage.world.Studios[i].Closed and not self.ready[i] then return true end end
	return false
end
function Room:Turn()
	self.turning=true
	local stage=self.stage
	local good,seq=stage:Step()
	if self.stage~=stage then return end
	self.turning=false
	if not good then
		self:Sign(CLOSED,-1,"В партии случилась ошибка, продолжить её нельзя.")
		for _,c in table.clone(self.chairs) do if c.s then c.s.room=nil end end
		drop(self)
		return
	end
	if not seq then return end
	for i in self.chairs do self.ready[i]=false end
	self.left=self.rules.Seconds self.spent=0
	self:Beat()
	self:Sign(MONTH)
	if stage.world:Over() then
		self.over=true
		local nicks={}
		for i,c in self.chairs do nicks[i]=c.nick end
		for i,c in self.chairs do
			if not c.s then continue end
			local with=table.clone(nicks)
			table.remove(with,i)
			local past=stage:Ask(function(w) return Worlds.Past(w,i-1,table.concat(with,", ")) end)
			if past and c.s then hooks.finished(c.s,past) end
		end
		self:Sign(OVER)
	end
	hooks.listed()
end
function Room:Run(dt)
	if self.empty then self.empty-=dt if self.empty<=0 then drop(self) end return end
	if self.over or self.turning or not self.stage then return end
	if self.halted>0 then
		self.rest-=dt
		if not self.waiting then self.budget[self.halted]=math.max(0,self.rest) end
		if self.rest<=0 then if self.waiting then self.rest=0 self:Give() else self:Resume() end end
		return
	end
	self.spent+=dt
	local timed=self.rules.Seconds>0
	if timed then self.left=math.max(0,self.left-dt) end
	if timed and self.left<=0 or self.spent>=Rooms.Shortest and not self:Busy() then self:Turn() end
end
local beat=0
function Rooms.Run(dt)
	for _,room in table.clone(all) do if room.playing then task.spawn(room.Run,room,dt) end end
	beat+=dt
	if beat>4 then
		beat=0
		for _,room in all do
			local moved=false
			for _,c in room.chairs do
				if c.s then local p=math.round(c.s.player:GetNetworkPing()*1000) if math.abs(p-c.ping)>math.max(20,c.ping/4) then c.ping=p moved=true end end
			end
			if moved and not room.starting then room:Show() end
		end
	end
end
return Rooms
end
