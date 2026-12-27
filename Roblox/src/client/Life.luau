--!nocheck
--!optimize 2
-- What happens between the pictures: the world comes from the server, commands go there, time runs, rooms open and close, settings are kept.
return function(D,R,Paint,tools)
local Main=D.Main
local Codec,S,Orders,Names,link,Party=tools.Codec,tools.S,tools.Orders,tools.Names,tools.link,tools.Party
local Tongue=tools.Tongue
local TRY="Сервер не ответил. Попробуйте ещё раз."

function Main:Start(version)
	self.link=link self.version=version
	self.t=0 self.named={} self.blanks=R.dict() self.blankOrder={}
	self.keys={} for i,a in Main.Acts do self.keys[i]=a[3] end
	self.masterLevel=100 self.musicLevel=50 self.signalLevel=70 self.ticks=true self.bells=true
	self.slots=3 self.pasts={} self.seq=0 self.opening=true self.patron=false self.archive=false
	self.phoneLarge=false
	Main.Wear(0)
	link.Heard(function(kind,...) local act=self["Heard_"..kind] if act then act(self,...) end self:Wake() end)
end

-- ---- the world
-- Long calculations that the screens repeat for every picture. Between two messages of the server the world stands still, so an answer holds until the next one.
local known={}
for _,name in {"Lasts","Forecast","Improve"} do
	local act=D.World[name]
	D.World[name]=function(w,a,b,c,d,...)
		if select("#",...)>0 or w~=known.world then return act(w,a,b,c,d,...) end
		local at=known[name]
		if not at then at={} known[name]=at end
		for _,k in {a==nil and "-" or a,b==nil and "-" or b,c==nil and "-" or c} do local deeper=at[k] if not deeper then deeper={} at[k]=deeper end at=deeper end
		local key=if d==nil then "-" else d
		local had=at[key]
		if not had then had=table.pack(act(w,a,b,c,d)) at[key]=had end
		return table.unpack(had,1,had.n)
	end
end
local function forget(w) table.clear(known) known.world=w end
function Main:Heard_world(seq,seat,b)
	self.reader=Codec.reader(D,S)
	self.world=self.reader:Apply(b)
	self.world.Seat=seat
	forget(self.world)
	self.seq=seq
	if self.party then self.party.World=self.world end
end
function Main:Heard_patch(seq,b)
	forget(self.world)
	if self.reader then self.reader:Apply(b) if self.memos then R.wipe(self.memos) end end
	self.seq=seq
end
function Main:Until(seq)
	local from=os.clock()
	while self.seq<seq do if os.clock()-from>15 then return false end task.wait() end
	return true
end
-- A command of the player. The server decides, the answer comes together with the changed world.
function Main:Go(call)
	local args=table.pack(call())
	if self.world==nil or self.g~=self.world then return false end
	local with=Orders.Pack(self.g,args[1],table.unpack(args,2,args.n))
	local good,seq,why=link.Ask("do",args[1],with)
	self.refused=why
	if good==nil then self.note=TRY return false end
	if seq then self:Until(seq) end
	return good==true
end
function Main:Firm(code,text,act,block,after)
	return {if self.confirm==code then "Подтвердить: "..text else text,function()
		if self.twice and self.confirm~=code then self.confirm=code self.note="Нажмите ещё раз, чтобы подтвердить." return end
		self.confirm=""
		if self:Go(act) then self.note="Готово." if after then after() end elseif self.note~=TRY then self.note="Сейчас это невозможно." end
	end,block=="" and not self.g:Over()}
end

-- ---- time
function Main:RunStudio(dt)
	if self.stepping or self.g==nil then return end
	if self.g:Over() or self.launching~=nil then self.skip=false return end
	if self.skip then self.day+=dt*30 elseif self.pace==0 then return else self.day+=dt*self.pace*30/Main.MonthSeconds end
	if self.day>=30 then self.skip=false self:StepStudio() end
end
function Main:NextMonth() if not self.g:Over() then self.skip=true end end
function Main:StepStudio()
	self.stepping=true self.day=29.99
	local g=self.g
	self:Work("act",function()
		if self.g~=g or self:Online() then self.stepping=false return end
		local from,had=#g.Notes,#self:Us().Models
		local good,seq=link.Ask("step")
		if good and self:Until(seq) then self:Stepped(from,had) else self.pace=0 self.note=TRY end
		self.stepping=false
	end)
end
-- The second half of a month: what the news say.
function Main:Stepped(from,had)
	local g,us=self.g,self:Us()
	self.day=0 self.confirm=""
	local fresh,quiet={},nil
	for i=from+1,#g.Notes do
		local n=g.Notes[i]
		if not n.Quiet and (n.Studio=="" or n.Studio==us.Name) then fresh[#fresh+1]=n end
		if n.Studio==us.Name then quiet=n end
	end
	local stop=false
	if self.halts then for _,n in fresh do if self:Halts(n) then stop=true break end end end
	if g:Over() or stop then self.pace=0 end
	self:Signal(self:Heard(fresh))
	if #fresh>0 then self.note=fresh[#fresh].Text elseif quiet then self.note=quiet.Text end
	if g:Over() then self:OpenHall(0) self:KeepPast()
	elseif self.halts and self.stops[1] then
		for i=#us.Models,had+1,-1 do local m=us.Models[i] if m:Fresh() and not D.World.Waits(us,m) then self:Present(m) break end end
	end
end

-- ---- places for campaigns. The server keeps them, here are only their cards.
local function lamps(sites)
	local middle,used,all={},{},{}
	for _,s in D.UsaMap.Shapes() do middle[s.Code]=s.Label end
	for _,x in sites do
		local n=(used[x[1]] or -1)+1
		used[x[1]]=n
		local turn,far=n*2.4,if n==0 then 0 else 5+4*math.sqrt(n)
		all[#all+1]=D.Main_Lamp.new(middle[x[1]]+R.v2(math.cos(turn)*far,math.sin(turn)*far),x[2],x[3],x[4])
	end
	return all
end
function Main:Heard_profile(p)
	self.slots=p.slots
	Main.Slots=p.slots
	self.kept={}
	for i=1,p.slots do
		local c=p.cards[tostring(i-1)]
		if c then
			local card=table.clone(c)
			card.Lamps=lamps(c.Sites or {})
			self.kept[i]=setmetatable(card,D.Main_Saved)
		end
	end
	self.pasts={}
	for i,x in p.pasts do local q=table.clone(x) q.Friends=x.Friends and table.clone(x.Friends) or {} self.pasts[i]=setmetatable(q,D.Main_Past) end
	self.patron=p.patron self.archive=p.archive
	if not self.patron and (Main.accent or 0)~=0 then Main.Wear(0) end
	self:ReadCards()
end
function Main:Heard_saved(say,trouble) self.saving=say self.unsaved=trouble end
function Main:Heard_say(text) self.note=text self.netTrouble=text end
function Main:ReadCards()
	self.cards={}
	for i=1,self.slots do
		self.cards[i]=self.kept and self.kept[i] or nil
		if i-1==self.slot and self.g~=nil and self.g.Match==nil then self.cards[i]=Main.CardOf(self.g) end
	end
end
function Main:ReadPasts() end
function Main:KeepPast() end -- the server has already put the campaign on the list
function Main:KeepPasts()
	if #self.pasts==0 then link.Fire("forget") return end
	local lines={}
	for i,p in self.pasts do lines[i]=p.Friends or {} end
	link.Fire("friends",lines)
end
function Main:Anew()
	self:Welcome(1)
	local free
	for i=1,self.slots do if self.cards[i]==nil then free=i-1 break end end
	if free then self.slotAt=free else self.fresh=true end
	self.shelfAt=self.slotAt//5
	self:Form()
end
function Main:SaveStudio() end
function Main:LoadStudio()
	local good,seq=link.Ask("load",self.slot)
	if not good or not self:Until(seq) then return false end
	self:BeginStudio(self.world)
	self.gear=self.firstGear
	return true
end
-- The last campaign is loaded behind the menu: its servers shine on the map.
function Main:Recall()
	if self.party or self.g~=nil then return end
	local c=self.cards[self.slot+1]
	if c==nil or c.Month<0 then return end
	if self:LoadStudio() then self.opening=true self.within=false end
end
function Main:Carry()
	if self.g==nil and self:Resumable() then self.settled="жду" if not self:LoadStudio() then self.netTrouble=TRY return end end
	if self.g~=nil and self:Resumable() then
		self.opening=false self.typing=""
		if not self.within then self.pace=0 end
		self:KeepSettings()
	else self:ShowPage(1) end
end
function Main:StartCampaign()
	if self.brew or self:FormBlock()~="" then return end
	self.typing=""
	self.brew=true self.settled=""
	self:Wake()
	local at=self.slotAt
	local good,seq,why=link.Ask("new",at,self.codeDraft,R.trim(self.nameDraft))
	self.brew=nil
	if not good or not self:Until(seq) then self.settled="мир" Main.trouble=why return end
	self.slot=at
	self:BeginStudio(self.world)
	self.gear=self.firstGear
	self:KeepSettings()
	self:Signal("money")
	local first=self:Ready()[1]
	if first then self:Present(first) end
end
function Main:ContinueCampaign()
	local c=self.cards[self.slotAt+1]
	if c==nil or c.Month<0 then return end
	if self.slotAt==self.slot and self.g~=nil then self.opening=false self.typing="" return end
	local from=self.slot
	self.slot=self.slotAt
	if self:LoadStudio() then self.opening=false self:KeepSettings() else self.slot=from self.settled="мир" end
end
function Main:Erase(at)
	if link.Ask("erase",at) then
		if self.kept then self.kept[at+1]=nil end
		self.cards[at+1]=nil
		if at==self.slot then self.g=nil self.world=nil self.within=false end
	end
end

-- ---- settings live in the profile of the player
-- The language belongs to the player, the first time it is the one of Roblox.
Main.Tongues={"Русский","English","Español"}
local codes={"ru","en","es"}
local spoken={}
local function home() local l=string.sub(string.lower(link.Locale or "ru"),1,2) return if l=="es" then 2 elseif l=="ru" or l=="be" or l=="uk" or l=="kk" then 0 else 1 end
Main.tongue=0
function Main.Raw(text) return Tongue.Mark..text end
function Main.Speak(text)
	if Main.tongue==0 then return Tongue.Bare(text) end
	local t=spoken[Main.tongue]
	if not t then t=Tongue.new(codes[Main.tongue+1],tools.Table()) spoken[Main.tongue]=t end
	return t:Say(text)
end
local flags={"twice","patient","calm","ticks","bells","halts"}
local numbers={theme={0,1},slot={0,7},firstGear={1,5},masterLevel={0,100},musicLevel={0,100},signalLevel={0,100},near={.62,1.7}}
function Main:KeepSettings()
	self.settingsMark=(self.settingsMark or 0)+1
	local mark=self.settingsMark
	task.delay(1.5,function()
		if self.settingsMark~=mark then return end
		local s={tongue=Main.tongue,large=Main.large,accent=Main.accent or 0,keys=table.clone(self.keys),stops=table.clone(self.stops),studio=self.studioDraft,home=self.homeDraft,rules=R.bare(self.charter)}
		for _,k in flags do s[k]=self[k]==true end
		for k in numbers do s[k]=self[k] end
		link.Fire("settings",s)
	end)
end
function Main:OpenSettings(s)
	Main.tongue=if type(s)=="table" and (s.tongue==0 or s.tongue==1 or s.tongue==2) then s.tongue else home()
	if type(s)~="table" then Main.large=self.phoneLarge self:UseTheme(false) self:Levels() return end
	for _,k in flags do if type(s[k])=="boolean" then self[k]=s[k] end end
	for k,l in numbers do if type(s[k])=="number" then self[k]=math.clamp(s[k],l[1],l[2]) end end
	Main.large=s.large==true
	if type(s.keys)=="table" then for i,k in self.keys do if type(s.keys[i])=="string" then self.keys[i]=s.keys[i] end end end
	if type(s.stops)=="table" then for i in self.stops do if type(s.stops[i])=="boolean" then self.stops[i]=s.stops[i] end end end
	if type(s.studio)=="string" then self.studioDraft=s.studio end
	if type(s.home)=="string" then self.homeDraft=s.home end
	if type(s.rules)=="table" then
		local c=D.Charter.new()
		for k,v in c do if type(s.rules[k])==type(v) then c[k]=s.rules[k] end end
		local good,bad=pcall(function() return c:Block() end)
		if good and bad=="" then self.charter=c end
	end
	self.slot=math.min(self.slot,self.slots-1)
	self.gear=self.firstGear
	self:UseTheme(self.theme==1)
	Main.Wear(if self.patron and type(s.accent)=="number" then math.clamp(s.accent//1,0,#Main.Accents-1) else 0)
	self:Levels()
end
function Main:ForgetSettings()
	self.masterLevel=100 self.musicLevel=50 self.signalLevel=70 self.ticks=true self.bells=true self.theme=0 self.calm=false self.halts=true
	for i in self.stops do self.stops[i]=i<5 end
	for i,a in Main.Acts do self.keys[i]=a[3] end
	self.firstGear=1 self.twice=true self.patient=false self.near=1 Main.large=self.phoneLarge
	self:UseTheme(false) Main.Wear(0) self:Levels() self:KeepSettings()
end
function Main:Levels() link.Levels((self.masterLevel/100)^2*(self.musicLevel/100)^2,(self.masterLevel/100)^2*(self.signalLevel/100)^2) end
function Main:Signal(name)
	self.sounded=true
	if name=="month" and not self.ticks then return end
	link.Sound(name)
end

-- ---- rooms
local function seat(self)
	self.party=Party.new()
	self.g=nil self.world=nil self.netTrouble="" self.ruleShelf=0 self.opening=true self.menu=false self.settings=false self.guide=false self.page=2 self.typing="" self.heardRules=nil
	table.clear(self.toasts)
end
function Main:OpenRoom()
	seat(self)
	local party=self.party
	self:KeepSettings()
	local good,why=link.Ask("open",R.trim(self.studioDraft),self.homeDraft,R.bare(self.charter),self.closed==true)
	if not good and self.party==party then self:QuitParty(why or TRY) end
end
function Main:Enter_(id)
	seat(self)
	local party=self.party
	local good,why=link.Ask("join",id,R.trim(self.studioDraft),self.homeDraft)
	if not good and self.party==party then self:QuitParty(why or TRY) end
end
function Main:QuitParty(why)
	link.Fire("quit")
	if self:Online() then self.g=nil end
	self.party=nil self.world=nil self.shut="" self.launching=nil
	table.clear(self.toasts)
	self.opening=true
	self:Welcome(2)
	self.netTrouble=why or ""
	task.spawn(function() task.wait(.5) self:Recall() self:Wake() end)
end
function Main:Heard_rooms(list) self.rooms=list end
function Main:Heard_room(room,mine) if self.party then self.party:Seen(room,mine) end end
function Main:Heard_clock(c) if self.party then self.party:Clock(c) end end
function Main:Heard_sign(sign,chair,text)
	local p=self.party
	if not p then return end
	if sign==12 then p.Stand=5 end
	if sign==10 then p.World=nil end
	p:Tell(sign,chair,text)
end
function Main:Heard_talk(from,to,nick,text) if self.party then self.party:Hear(from,to,nick,text) end end
function Main:RunParty(dt)
	local p=self.party
	if not p then return end
	p:Run(dt)
	while self.party==p and p.signs[1] do self:Meet(table.remove(p.signs,1)) self:Wake() end
	if #self.toasts>0 then
		local s=self.toasts[1]
		s[5]-=dt*(if #self.toasts>1 then 1.6 else 1)
		if s[5]<=0 then table.remove(self.toasts,1) self:Wake() end
	end
	if self:Online() then self:ListenMatch() end
end
-- The host has begun again: everybody sits at the table, the world of the last match is gone.
local back=Main.BackToRoom
function Main:BackToRoom() if self.party and self.party.Room then back(self) else self:QuitParty() end end

-- ---- shop and lists
function Main:Heard_shop(s) self.shop=s self.link.Prices(s,function(p) self.prices=p self:Wake() end) end
function Main:Heard_thanks(list) self.thanks=list end
function Main:Heard_best(mode,list) self.best=self.best or {} self.best[mode]=list end
function Main:AskBest()
	self.bestAsked=self.bestAsked or {}
	local at=self.bestAt
	if self.bestAsked[at] and self.t-self.bestAsked[at]<60 then return end
	self.bestAsked[at]=self.t
	link.Fire("best",at)
end

-- ---- every frame
function Main:Tick(dt)
	self.t+=dt
	if not self.ready then return end
	local day=math.floor(self.day)
	self:RunParty(dt)
	if not self.opening and self.g~=nil and not self:Online() then self:RunStudio(dt) end
	self:Glide(dt)
	if math.floor(self.day)~=day then self:Wake() end
	-- Things that move by themselves: lights that come on, a clock of a match, an explanation that waits.
	self.beat=(self.beat or 0)+dt
	if self.beat>(if self.opening and self.t-self.opened<2.4 and not self.calm then .05 elseif self:Online() then .33 else 1) then
		self.beat=0
		if self:Online() or self.opening and (self.t-self.opened<2.6 or self.party~=nil or self.brew) then self:Wake() end
	end
	if self.patient and self.hint~="" and self.t-self.moved>.7 and self.t-dt-self.moved<=.7 then self:Wake() end
	if self.hold and not self.hold.moves and not self.hold.asked and os.clock()-self.hold.since>.42 then self.hold.asked=true self:Wake() end
	-- A slow device draws less often, the rest of its time belongs to the game.
	local now=os.clock()
	if self.dirty and now>=(self.nextDraw or 0) then
		self.dirty=false
		self:Draw()
		self.cost=os.clock()-now
		self.nextDraw=now+math.max(1/60,self.cost*2.5)
	end
end

-- ---- words that are different in this edition
local Words={
	["Щёлкните по штату, чтобы начать там"]="Нажмите на штат, чтобы начать там",["Скопирован"]="Показать ещё раз",["Код скопирован"]="Позвать друзей",["Скопировать код"]="Показать код",
	["Код скопирован, его можно отправить другу."]="Отправьте код другу, и он начнёт в таком же мире.",["Соперники проживают годы до вашего прихода…"]="Соперники проживают годы до вашего прихода…",
	["Скопировать"]="Показать",["Скопировать итог"]="Показать итог",["Код для тех, кто потерял связь или ещё не вошёл:"]="Друг может вернуться в партию из списка комнат.",
	["Внутри партии помощь по каждой вкладке открывает"]="",
	["Щёлкните по графику, чтобы поставить размер."]="Нажмите на график, чтобы поставить размер.",["Щёлкните по графику, чтобы поставить значение."]="Нажмите на график, чтобы поставить значение.",
	["Остальные входят по коду."]="Остальные входят из списка комнат.",
	["Игрок вышел. Он вернётся по тому же коду, или место можно отдать другому."]="Игрок вышел. Он может вернуться из списка комнат, или место можно отдать другому.",
	["Место отдано: его займёт первый, кто войдёт по коду."]="Место отдано: его займёт первый, кто войдёт из списка комнат.",
	["Правила с тех пор изменились. Эту партию можно доиграть в той версии игры, которая её записала."]="Правила с тех пор изменились, эту партию больше не открыть. Место можно занять новой.",
	["Прежняя партия осталась на диске, но правила с тех пор изменились. Доиграть её можно в прошлой версии игры."]="Правила с тех пор изменились, прежнюю партию больше не открыть.",
	["Esc"]="Q",["закрыть окно или вернуться на Главную"]="закрыть окно",
}
local FAILED="Не получилось создать мир. Попробуйте другой код."
local function word(text) if text==FAILED and Main.trouble then text=Main.trouble end return Names.Show(Main.Speak(Words[text] or text)) end
Main.Shown=word
local put,len,para,cut,fit,wrap,button,bubble=Main.Put,Main.Len,Main.Para,Main.Cut,Main.Fit,Main.Wrap,Main.Button,Main.Bubble
function Main:Put(face,text,...) return put(self,face,word(text),...) end
function Main.Len(face,text,size) return len(face,word(text),size) end
function Main:Para(text,...) return para(self,word(text),...) end
function Main.Cut(face,text,...) return cut(face,word(text),...) end
function Main:Fit(text,...) return fit(self,word(text),...) end
function Main.Wrap(text,...) return wrap(word(text),...) end
function Main:Bubble(text) bubble(self,word(text)) end
function Main:Button(text,x,y,w,h,act,on,enabled,name)
	-- In a match friends come from the list of rooms, a code would lead nowhere.
	if text=="Скопировать код" and self:Online() then text="Позвать друзей" end
	return button(self,text,x,y,w,h,act,on,enabled,name)
end
function Main.Texts()
	local g=Main.Guide_
	g[4][2][3][2]="Начните партии с одним кодом. В конце игра даст строку с итогом. Друг вставит её в «Итогах партий» и увидит обе студии на одном графике."
	g[1][2][2][2]="Пуск и пауза наверху, скорость от 1х до 5х. На первой месяц длится сорок секунд. Время само остановится, когда случится что-то важное."
	g[5]={"Партия с друзьями",{{"Соберитесь на одном сервере.","Пригласите друзей кнопкой «Позвать друзей» или пусть они нажмут «Присоединиться» в вашем профиле Roblox."},{"Хозяин открывает комнату.","«Сетевая игра», «Открыть комнату». Он выбирает правила, остальные входят из списка и нажимают «Готов»."},{"Если кто-то вышел.","Партия идёт дальше, а студией занимается автоматика. Вернуться можно из того же списка комнат, пока партия идёт на этом сервере."},{"Если вышел хозяин.","Хозяином становится следующий игрок, ничего собирать заново не нужно."}}}
	R.put(Main.Lessons,"Разговор",{"Переписка игроков. Сообщение можно отправить всем, команде или одному.","Клавиша Enter из любого окна ведёт прямо к строке ввода. Сообщения проходят обычную проверку Roblox."})
	R.put(Main.Lessons,"Сила моделей",{"Как сильны конкретные модели в каждой задаче.","Слева задача, сверху вид графика. Наведите указатель на точку или подержите на ней палец, чтобы узнать модель."})
end
end
