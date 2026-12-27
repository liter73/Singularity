--!nocheck
--!optimize 2
-- Windows that differ from the edition for computers: the frame of a hall, the main menu, the page of matches, settings, the shop and the best studios.
return function(D,R,Paint)
local Main=D.Main
local max,min=math.max,math.min
local v2=R.v2
local HOME,SOLO,NET,PAST,GUIDE,SETTINGS,BEST,SHOP=0,1,2,3,4,5,6,7
local Pages={{SOLO,"Одиночная игра"},{NET,"Сетевая игра"},{PAST,"Итоги партий"},{BEST,"Лучшие студии"},{GUIDE,"Как играть"},{SETTINGS,"Настройки"},{SHOP,"Магазин"}}

-- ---- the campaign
local Views={
	[1]={[0]="StudioMarket",[1]="StudioMarket",[2]="StudioMarket"},[2]={[0]="StudioModels",[1]="StudioGens",[2]="StudioTeaching",[3]="StudioTools",[4]="StudioOpen"},
	[3]={[0]="StudioMap",[1]="StudioAuto",[2]="StudioPool",[3]="StudioBourse"},[4]={[0]="StudioBooks",[1]="StudioCrew",[2]="StudioInvestors"},
	[5]={[0]="StudioRating",[1]="StudioTalents",[2]="StudioRace",[3]="StudioCard",[4]="StudioCatalog",[5]="StudioShares",[6]="StudioStudies",[7]="StudioNews"},
	[6]={[0]="StudioScience",[1]="StudioLab",[2]="StudioPapers"},[8]={[0]="StudioPlayers",[1]="StudioDeals",[2]="StudioStrikes",[3]="StudioTalk",[4]="StudioRules"}}
local function page(self)
	local name=Views[self.hall] and Views[self.hall][self.shelf] or "StudioMaker"
	self[name](self)
	if not self.footed then self:Foot(self:Status(),not self:Poor(),{}) end
end
local function home(self)
	self:DrawHeader()
	if self.g:Over() then self:StudioFinale() else self:StudioHome() end
	if not self.footed then self:Foot(self:Status(),not self:Poor(),{}) end
end
local function tabs(self,left,y,h)
	local names=Main.Halls[self.hall+1][4]
	for i,name in names do
		local width=R.trunc(Main.Len("bold",name,15))+34
		local box=R.rect(left,y,width,h)
		local on=i-1==self.shelf
		local face=if on then "bold" else "sans"
		self:Put(face,name,left+(width-Main.Len(face,name,15))/2,y+23,15,if on or box:HasPoint(self.pointer) then Main.ink() else Main.dim())
		if on then self:DrawRect(R.rect(left+6,y+33,width-12,4),Main.copper()) end
		self:Link(box,name,function() self:OpenHall(self.hall,i-1) end)
		left+=width
	end
	return left
end
function Main:DrawWindow()
	local h=Main.Halls[self.hall+1]
	self.footed=false
	self:Stage(self.windows.m[self.hall] or R.Vector2_Zero)
	local x,y,w,t=-84,30,1364,748
	local dim=R.color(0,0,0,.03)
	for i=1,7 do self:Box(x-i*3,y-i*2+5,w+i*6,t+i*5,dim,dim,16) end
	self:Box(x,y,w,t,Main.paper(),Main.mark(),18,1)
	self:Box(x+1,y+1,w-2,44,Main.bar(),Main.bar(),17)
	self:DrawRect(R.rect(x+1,y+24,w-2,50),Main.bar())
	self:R_(x+1,y+74,w-2,1,Main.edge())
	self:Icon(h[3],x+30,y+23,.95,Main.copper(),1.9)
	self:Put("bold",h[1],x+52,y+29,18,Main.ink())
	self:Put("sans",h[2],x+64+Main.Len("bold",h[1],18),y+29,14,Main.dim())
	local grip=R.rect(x+8,y+2,w-66,34)
	self.named[#self.named+1]={self:Seen1_Rect2(grip),"Передвинуть окно",self.pane}
	self.hit:Add({grip,function()
		local id,from=self.hall,self.panes.all.mouse
		local at=self.windows.m[id] or R.Vector2_Zero
		self.haul=function(to) R.put(self.windows,id,v2(math.clamp(at.X+to.X-from.X,-900,1180),math.clamp(at.Y+to.Y-from.Y,-6,690))) end
	end})
	self:CloseCross(x+w-46,y+4)
	if self.hall==7 then self:DrawSteps(y+38) else tabs(self,x+24,y+38,36) end
	page(self)
	self:Place(R.Vector2_Zero)
end
local top=Main.DrawTop
function Main:DrawStudio()
	if self.phone then self:DrawPhone() return end
	self:On("all")
	if self.hall==0 then
		self:DrawRect(Main.Canvas,Main.paper())
		self:Stage(v2(11,4)) self.footed=false home(self)
	else
		-- The home screen behind a window is drawn again only when something in it has changed.
		local s=self:Us()
		local key=table.concat({self.g.Month,#self.g.Notes,s.Cash,s.Project and s.Project.Name or "",#s.Models,self.note,tostring(Main.dusk),tostring(Main.large),Main.accent or 0,#self.pins,self.panes.all.scale,self.panes.all.left,self:Online() and "m" or ""},"|")
		if self.underKey~=key or self.panes.under.off then
			self.underKey=key
			local pane=self.panes.under
			pane:Clear() table.clear(pane.nights)
			self:On("under")
			self:DrawRect(Main.Canvas,Main.paper())
			self:Stage(v2(11,4)) self.footed=false home(self)
			table.clear(self.hit) table.clear(self.named)
			self.hint=""
			self:On("all")
		end
		self:DrawRect(Main.Canvas,R.veil(Main.veil(),.34))
	end
	self:Place(R.Vector2_Zero)
	-- The buttons of Roblox stand in the corner where the name of the game is.
	if self.brand>0 then self.Put=function(m,face,text,x,...) return Main.Put(m,face,text,if text=="Singularity" then x+self.brand else x,...) end end
	top(self)
	self.Put=nil
	self:DrawRail()
	if self.hall~=0 then self:DrawWindow() end
	self:DrawPins()
end

-- ---- the campaign on a phone
local function Dates_(self) return D.Dates.Name(self.g.Month)..", "..(1+R.trunc(self.day)) end
local foot=Main.Foot
function Main:Foot(status,good,buttons)
	if not self.phone then foot(self,status,good,buttons) return end
	self.footed=true
	self.below={status,good,buttons}
end
local function below(self)
	local b=self.below or {"",true,{}}
	self:On("foot")
	local pane=self.pane
	local w=pane.w/pane.scale
	self:DrawRect(R.rect(0,0,w,40),Main.bar()) self:DrawRect(R.rect(0,0,w,1),Main.edge())
	local x=w-6
	for i,q in b[3] do
		if q[1]==nil then continue end
		local text=q[1]
		local width=min(w*.45,max(84,Main.Len("bold",text,14)+26))
		x-=width
		self:Button(text,x,4,width,32,q[2],i==1,q[3])
		x-=6
	end
	local fresh=self.note~=""
	self:DrawCircle(v2(12,20),4,if fresh then Main.copper() elseif b[2] then Main.cyan() else Main.gold())
	local text=if fresh then self.note else b[1]
	self:Put("sans",Main.Cut("sans",text,x-24,13),22,25,13,if fresh then Main.ink() else Main.dim())
	self:Tip(0,0,x,40,text)
end
local function above(self)
	self:On("top")
	local pane=self.pane
	local w=pane.w/pane.scale
	self:DrawRect(R.rect(0,0,w,40),Main.bar()) self:DrawRect(R.rect(0,39,w,1),Main.edge())
	local x=w-max(6,(self.inset.right or 0)/pane.scale+6)
	local function button(text,width,act,on,enabled,name) x-=width self:Button(text,x,4,width,32,act,on or false,enabled~=false,name) x-=5 end
	button("Меню",56,function() self.menu=true self.pace=0 self.settled="" end)
	if self:Online() then
		-- The common month is drawn as on a computer, only smaller.
		local k=.84
		self:Place(v2(x-1332*k,4+26*k-0),k)
		x=self:DrawMonth(1332,-34)*k+(x-1332*k)
		self:Place(R.Vector2_Zero)
	else
		local over,running=self.g:Over(),self.pace>0
		button("Месяц ›",70,function() self:NextMonth() end,false,not over,"Месяц  ›")
		button(R.whole(self.gear).."х",38,function() self:Shift(self.gear%5+1) end,false,not over)
		button(if running then "Пауза" else "Пуск",64,function() self:Run(not running) end,running,not over)
		local date=Dates_(self)
		local width=Main.Len("bold",date,13)+16
		x-=width self:Put("bold",date,x+8,25,13,Main.ink()) x-=2
	end
	local cash=Main.Usd(self:Us().Cash)
	local width=Main.Len("mono",cash,13)+16
	x-=width
	self:Put("mono",cash,x+8,25,13,if self:Poor() then Main.gold() else Main.cyan())
	self:Tip(x,0,width,40,self:Purse().." Через месяц останется примерно "..Main.Usd(self.g:Forecast(self:Us()))..".")
	x-=6
	local ready=self:Ready()
	local p=self:Us().Project
	if self:Online() and #self.toasts>0 then
		local s=self.toasts[1]
		self:Put("sans",Main.Cut("sans",(if s[1]=="" then "" else s[1]..": ")..s[2],x-12,13),8,25,13,Main.ink())
		self:Link(R.rect(0,0,x,40),"Новое сообщение",function() local tab=s[4] self:OpenHall(8,tab) R.removeAll(self.toasts,function(m) return m[4]==tab end) end)
	elseif #ready>0 and not self.g:Over() and x>110 then
		local m=ready[#ready]
		local text="Выпустить «"..Main.Cut("bold",m.Name,max(40,x-130),13).."»"
		local wide=min(x-6,Main.Len("bold",text,14)+22)
		self:Button(text,x-wide,4,wide,32,function() self:Present(m) end,true)
	elseif p and x>120 then
		local part=p:Part()
		local wide=min(x-6,200)
		local now=p:Now()
		self:Put("sans",Main.Cut("sans",(if now then D.Project.Names[now.Kind+1] else "Готовится").." «"..p.Name.."»",wide-44,12),x-wide,19,12,Main.ink())
		self:Put("sans",Main.Pct(part),x-34,19,12,Main.dim())
		self:Box(x-wide,26,wide-4,4,Main.track(),Main.track(),2)
		self:Box(x-wide,26,max(4,(wide-4)*part),4,Main.copper(),Main.copper(),2)
		self:Link(R.rect(x-wide,2,wide,36),"Ход обучения",function() self:OpenHall(2,2) end)
	end
end

function Main:DrawPhone()
	self:On("page")
	self:DrawRect(R.rect(-400,-200,2100,1300),Main.paper())
	self:Stage(R.Vector2_Zero) self.footed=false
	if self.hall==0 then home(self) else page(self) end
	self:DrawPins()
	if self.hall~=0 then
		self:On("tabs")
		self:DrawRect(R.rect(-400,40,2400,100),Main.bar()) self:DrawRect(R.rect(-400,self.pane.top+self.pane.h/self.pane.scale-1,2400,1),Main.edge())
		if self.hall==7 then self:DrawSteps(66) self.tabsEnd=-84+22+188*#Main.Halls[8][4] else self.tabsEnd=tabs(self,-76,66,36)+8 end
	end
	below(self)
	above(self)
	self:On("rail")
	local rail=self:Rail()
	local pane=self.pane
	local h=pane.h/pane.scale
	local w,step=54,h/#rail
	self:DrawRect(R.rect(-100,0,154,h),Main.panel()) self:DrawRect(R.rect(53,0,1,h),Main.edge())
	for i,k in rail do
		local y=(i-1)*step
		local on=k==self.hall
		local mid=y+step/2
		if on then self:Box(2,y+1,50,step-2,Main.copper(),Main.copper(),8) end
		self:Icon(Main.Halls[k+1][3],27,mid-6,.82,if on then Main.onAccent() elseif k==7 then Main.copper() else Main.dim(),1.5)
		local name=Main.Halls[k+1][1]
		local size=if Main.large then 8 else 10
		self:Put(if k==7 then "bold" else "sans",name,27-Main.Len(if k==7 then "bold" else "sans",name,size)/2,mid+15,size,if on then Main.onAccent() else Main.ink())
		if not on and self:Alarm(k) then self:DrawCircle(v2(44,mid-14),4,Main.gold()) end
		self:Link(R.rect(-100,y,154,step),name,function() self:GoHall(k) end)
	end
	-- There is more of the page beside the screen.
	self:On("page")
	pane=self.pane
	local l=self.limits.page
	local width=pane.w/pane.scale
	local function jump(right)
		local x=if right then pane.left+width-34 else pane.left+4
		local y=pane.top+pane.h/pane.scale/2-26
		self:Box(x,y,30,52,Main.copper(),Main.copper(),8)
		local a=if right then 1 else -1
		local c=Main.onAccent()
		self:DrawLine(v2(x+15-4*a,y+18),v2(x+15+4*a,y+26),c,2.4) self:DrawLine(v2(x+15+4*a,y+26),v2(x+15-4*a,y+34),c,2.4)
		self:Link(R.rect(x-4,y-6,38,64),if right then "Правее" else "Левее",function() self:Keep("page",if right then l[3] else l[1],pane.top) end)
		-- It lies above everything else on the page.
		table.insert(self.hit,1,table.remove(self.hit))
	end
	self:Place(R.Vector2_Zero)
	if pane.left+width<l[3]-60 then jump(true) end
	if pane.left>l[1]+60 then jump(false) end
end

-- ---- menus over a campaign
local function rows(self,x,y)
	return function(text,act,on,stays) self:Button(text,x,y,288,46,function() if not stays then self.menu=false end act() end,on or false) y+=52 return y end
end
local function cover(self) self.overlay=true table.clear(self.hit) table.clear(self.named) self.hint="" self:Veil() end
function Main:StudioMenu()
	cover(self)
	local w=self.g
	local code=D.Codes.Of(w)
	self:Panel(364,150,344,if code~="" then 430 else 378)
	self:T("Меню",392,196,26,Main.ink())
	local row=rows(self,392,214)
	row("Продолжить",function() end,true)
	row("Помощь",function() self.guide=true end)
	row("Настройки",function() self.settings=true end)
	row(if self:Us().Name=="Ваша студия" then "Назвать студию" else "Название: "..self:Us().Name,function()
		self:Ask("Как назвать студию?",if self:Us().Name=="Ваша студия" then "" else self:Us().Name,20,"Название видно в статистике и новостях. Сменить его можно в любой момент.",D.World.NameBlock,function(s)
			if self:Go(function() return "Rename",self:Us(),s end) then self.note="Теперь ваша студия называется «"..self:Us().Name.."»." else self.note="Такое название не подходит." end
		end)
	end)
	if code~="" then row("Код мира: "..code,function() self:Clip(code,"Код мира","Друг введёт его в новой партии и получит такой же мир.") end) end
	row("В главное меню",function() self:Welcome() end)
end
function Main:MatchMenu()
	cover(self)
	self:Panel(364,166,344,if self.party.Leads then 424 else 372)
	self:T("Меню",392,212,26,Main.ink())
	local row=rows(self,392,232)
	row("Вернуться в партию",function() end,true)
	row("Помощь",function() self.guide=true end)
	row("Правила партии",function() self:OpenHall(8,4) end)
	row("Настройки",function() self.settings=true end)
	local sure=self.settled=="покинуть"
	local y=row(if sure then "Нажмите ещё раз" else "Выйти из партии",function()
		if not sure then self.settled="покинуть" return end
		self.settled="" self.menu=false self:QuitParty()
	end,false,true)
	self:Para(if self.party.Leads then "Партия продолжится без вас, хозяином станет другой игрок. Вашей студией займётся автоматика." else "Вашей студией займётся автоматика. Пока партия идёт, в неё можно вернуться.",392,y+20,288,14,Main.dim())
end
function Main:ShutBox()
	cover(self)
	self:Panel(300,250,560,210)
	self:Put("bold","Партия закончилась",332,304,24,Main.ink())
	self:Para(self.shut,332,340,496,16,Main.ink())
	self:Button("В меню",698,396,130,46,function() self.shut="" self:QuitParty() end,true)
end
function Main:DrawReturning() end
-- A text to take away. Roblox gives games no way to the clipboard, so the player copies it by hand.
function Main:Clip(text,title,say)
	if text=="друзья" then self:Invite_() return end
	self.telling={text,title or "Скопируйте этот текст",say or "Отправьте его другу."}
	self.focus="Текст"
end
function Main:TellBox()
	cover(self)
	local t=self.telling
	self:Panel(300,250,560,250)
	self:Put("bold",t[2],332,300,22,Main.ink())
	self:Field("Текст",332,322,496,48,function() return t[1] end,function() end,4000,"",nil,"fixed")
	self:Para(if self.touch then "Удерживайте палец на тексте и выберите «Копировать». "..t[3] else "Нажмите на строку, затем Ctrl+C. "..t[3],332,398,496,15,Main.dim())
	self:Button("Готово",698,440,130,44,function() self.telling=nil end,true)
end

-- ---- the menu
function Main:DrawWelcome()
	if self.phone then
		self:On("page")
		self:DrawRect(R.rect(-700,-500,2800,1900),if self.page==HOME and not self.party then Main.night() else Main.paper())
		self:Place(Main.Canvas.Position)
	else self:On("all") self:DrawRect(Main.Canvas,Main.paper()) self:Place(Main.Canvas.Position) end
	if self.party~=nil then
		if self.brand>0 and self.party.Room~=nil and self.party.Stand==2 then
			local by=self.brand
			self.Field=function(m,name,x,...) return Main.Field(m,name,if name=="Название комнаты" then x+by else x,...) end
			self.Put=function(m,face,text,x,y,...) return Main.Put(m,face,text,if y<=42 and x<1000 then x+by else x,y,...) end
			self:DrawRoom()
			self.Field=nil self.Put=nil
		else self:DrawRoom() end
		if self.phone then self:On("foot") self:Place(Main.Canvas.Position) self:RoomBar() end
	else
		local p=self.page
		if p==HOME then self:DrawHome() elseif p==SOLO then self:DrawSolo() elseif p==NET then self:DrawNet() elseif p==PAST then self:DrawPasts() elseif p==GUIDE then self:DrawGuide()
		elseif p==BEST then self:DrawBest() elseif p==SHOP then self:DrawShop()
		else self:PageHead("Настройки","Всё начинает действовать сразу.") self:SettingsPane(384,150,1168,650) end
		self:DrawNav()
	end
	self:Place(R.Vector2_Zero)
end
local function carry(self)
	local first=not self:Resumable()
	local c=self.cards[self.slot+1]
	return first,if first then "Начать первую партию" else "Продолжить",if first then "" else c.Name..(if c.Over then ", партия завершена" else ", "..D.Dates.Name(c.Month))
end
function Main:DrawNav()
	local first,name,say=carry(self)
	if self.phone then
		self:On("rail")
		local h=self.pane.h/self.pane.scale
		self:DrawRect(R.rect(-200,0,370,h),Main.bar()) self:DrawRect(R.rect(169,0,1,h),Main.edge())
		local x=max(12,(self.inset.left or 0)/self.pane.scale-(self.inset.safe or 0)/self.pane.scale+4)
		self:Put("bold","Singularity",min(x,60),26,19,Main.copper())
		self:Link(R.rect(0,0,170,38),"Главная",function() self:ShowPage(HOME) end)
		self:Box(8,40,154,44,Main.copper(),Main.copper(),8)
		local size=Main.Snug("bold",name,138,15)
		self:Put("bold",name,18,if first then 67 else 59,size,Main.onAccent())
		if not first then self:Put("sans",Main.Cut("sans",say,138,11),18,75,11,Main.onAccent()) end
		self:Link(R.rect(8,40,154,44),name,function() self:Carry() end)
		local step=min(40,(h-92)/#Pages)
		for i,p in Pages do
			local y=90+(i-1)*step
			if p[1]==self.page then self:DrawRect(R.rect(-200,y,369,step),Main.pick()) self:DrawRect(R.rect(0,y,4,step),Main.copper()) end
			self:Put(if p[1]==self.page then "bold" else "sans",p[2],18,y+step/2+5,14,Main.ink())
			self:Link(R.rect(-200,y,369,step),p[2],function() self:ShowPage(p[1]) end)
		end
		return
	end
	self:DrawRect(R.rect(0,0,336,836),Main.bar()) self:DrawRect(R.rect(336,0,1,836),Main.edge())
	local title=R.rect(32,56,272,50)
	self:Put("bold","Singularity",40,98,36,if title:HasPoint(self.pointer) then Main.copper() else Main.ink())
	self:Link(title,"Главная",function() self:ShowPage(HOME) end)
	self:Para("Своя студия искусственного интеллекта, 2019–2030 годы",40,126,250,15,Main.dim())
	local go=R.rect(24,176,288,74)
	local fill=if go:HasPoint(self.pointer) then Main.deep() else Main.copper()
	self:Box(24,176,288,74,fill,fill,10)
	self:Put("bold",name,44,if first then 220 else 206,if first then 18 else 19,Main.OnFill(fill))
	if not first then self:Put("sans",Main.Cut("sans",say,248,15),44,232,15,Main.OnFill(fill)) end
	self:Link(go,name,function() self:Carry() end)
	for i,p in Pages do
		local y=268+(i-1)*50
		local box=R.rect(0,y,336,46)
		local on=p[1]==self.page
		if on or box:HasPoint(self.pointer) then self:DrawRect(box,if on then Main.pick() else Main.over()) end
		if on then self:DrawRect(R.rect(0,y,5,46),Main.copper()) end
		self:Put(if on then "bold" else "sans",p[2],44,y+30,18,Main.ink())
		self:Link(box,p[2],function() self:ShowPage(p[1]) end)
	end
	self:Put("sans",self.saving or "",44,772,14,if self.unsaved then Main.gold() else Main.dim())
	self:Put("sans","Версия "..self.version,44,800,14,Main.dim())
end
-- The home page shows the last campaign even while its world is still on the way.
local sky=Main.DrawHome
function Main:DrawHome()
	local c=self.cards[self.slot+1]
	if self.g~=nil or c==nil or c.Month<0 then sky(self) return end
	self:DrawRect(R.rect(337,0,1263,836),Main.night())
	table.insert(self.nights,self:Seen1_Rect2(R.rect(337,0,1263,836)))
	local at=v2(390,36)
	self:Country(at,1.2,Main.landNight(),Main.lineNight())
	self:Lights(at,1.2,c.Lamps,c.Seat,9,max(1,c.Month))
	self:Put("bold",Main.Cut("bold",c.Name,420,30),390,690,30,Main.ink())
	self:Put("sans",if c.Closed then "Студия закрылась" else Main.Capital(D.Dates.Name(c.Month))..", "..c.Place.."-е место из "..c.Of,390,720,17,Main.dim())
end

-- ---- campaigns of one player. A larger archive has more places than the list shows, they are turned like pages.
function Main:DrawSolo()
	self:PageHead("Одиночная игра","Девять соперников и пять разных начал. Игра сама записывает каждый ваш шаг.")
	local per=5
	self.shelfAt=math.clamp(self.shelfAt or 0,0,(self.slots-1)//per)
	for i=self.shelfAt*per,min(self.slots,(self.shelfAt+1)*per)-1 do
		local y=150+(i%per)*112
		local c=self.cards[i+1]
		local box=R.rect(384,y,344,100)
		local on,hover=self.slotAt==i,box:HasPoint(self.pointer)
		self:Box(384,y,344,100,if on then Main.pick() elseif hover then Main.over() else Main.panel(),if on or hover then Main.copper() else Main.edge(),10,if on then 2 else 1)
		if on then self:Box(384,y+14,4,72,Main.copper(),Main.copper(),2) end
		self:Put("bold",if c==nil then "Свободное место" else Main.Cut("bold",c.Name,300,18),406,y+34,18,if c==nil then Main.dim() else Main.ink())
		self:Put("sans",if c==nil then "Новая партия" elseif c.Month<0 then "Сохранение другой версии" elseif c.Closed then "Студия закрылась" elseif c.Over then "Партия завершена" else Main.Capital(D.Dates.Name(c.Month)),406,y+60,15,Main.dim())
		if c and c.Month>=0 and not c.Closed then self:Put("sans",c.Place.."-е место из "..c.Of,406,y+83,15,Main.copper()) end
		self:Link(box,"Партия "..(i+1),function()
			if self.brew then return end
			self.slotAt=i self.fresh=false self.settled=""
			if self.cards[i+1]==nil then self:Form() else self.typing="" end
		end)
	end
	if self.slots>per then
		for i=0,(self.slots-1)//per do self:Button((i*per+1).."–"..min(self.slots,(i+1)*per),384+i*90,722,82,36,function() self.shelfAt=i end,i==self.shelfAt) end
	elseif self.shop and self.shop.archive>0 then self:Word("Больше мест в «Архиве»",384,742,15,function() self:ShowPage(SHOP) end) end
	self:Panel(752,150,800,650)
	if self:Filling() then self:DrawForm(784,150,736,650) else self:DrawSaved(784,150,736,650,self.cards[self.slotAt+1]) end
end

-- ---- matches. Rooms live on the server of Roblox where the players already are, so there are no codes and addresses.
function Main:Invite_() self.link.Invite() end
function Main:Code() return "друзья" end
function Main:StopScout() end
function Main:DrawNet()
	self:PageHead("Сетевая игра","От двух до четырёх игроков в одном мире. Комнаты видят все, кто сейчас на этом сервере Roblox.")
	local w,y,h=372,150,650
	local a,b,c=384,384+w+26,384+2*(w+26)
	for _,x in {a,b,c} do self:Panel(x,y,w,h) end
	local wide=w-48
	local x=a+24
	self:Put("bold","Создать партию",x,y+38,20,Main.ink())
	self:Put("sans","Название вашей студии",x,y+72,15,Main.dim())
	self:Field("Ваша студия",x,y+82,wide,42,function() return self.studioDraft end,function(v) self.studioDraft=v end,20,"Можно выбрать в комнате")
	self:Put("sans","Кто может войти",x,y+156,15,Main.dim())
	self:Answers("Вход",x,y+168,wide,40,{"Все","Только друзья"},if self.closed then 1 else 0,function(i) self.closed=i==1 end)
	self:Para("Правила, соперников и состав команд вы выберете в комнате. Вы станете её хозяином.",x,y+242,wide,15,Main.dim())
	self:Button("Открыть комнату",x,y+300,wide,46,function() self:OpenRoom() end,true)
	if self.netTrouble~="" then self:Para(self.netTrouble,x,y+378,wide,15,Main.gold()) end
	x=b+24
	self:Put("bold","Войти в комнату",x,y+38,20,Main.ink())
	local ty=y+58
	local rooms=self.rooms or {}
	if #rooms==0 then self:Para("Пока никто не собирает партию. Откройте комнату сами, и её увидят остальные.",x,ty+18,wide,15,Main.dim()) end
	for i,r in rooms do
		if ty+78>y+h-14 then break end
		local box=R.rect(x,ty,wide,78)
		local full=not r.Mine and (r.Month>=0 or r.Players>=r.Seats)
		local can=not full and not r.Closed
		local hover=can and box:HasPoint(self.pointer)
		self:Box(x,ty,wide,78,if hover then Main.over() else Main.panel(),if hover or r.Mine then Main.copper() else Main.edge(),8)
		local count=r.Players.." из "..r.Seats
		self:Put("bold",Main.Cut("bold",r.Title,wide-36-Main.Len("bold",count,15),16),x+14,ty+28,16,if can then Main.ink() else Main.dim())
		self:Put("bold",count,x+wide-14-Main.Len("bold",count,15),ty+28,15,Main.copper())
		self:Put("sans",Main.Cut("sans","Хозяин "..r.Host,wide-28,15),x+14,ty+48,15,Main.dim())
		self:Put("sans",if r.Mine then "Ваша партия ждёт вас" elseif r.Month>=0 then "Уже идёт, "..D.Dates.Name(r.Month) elseif full then "Мест нет" elseif r.Closed then "Только для друзей хозяина" else "Собираются",x+14,ty+68,14,if r.Mine then Main.copper() else Main.dim())
		if can then self:Link(box,"Комната: "..r.Title,function() self:Enter_(r.Id) end) end
		ty+=86
	end
	x=c+24
	self:Put("bold","Как собраться",x,y+38,20,Main.ink())
	ty=y+72
	for i,text in {"Позовите друзей на этот сервер. Они примут приглашение или нажмут «Присоединиться» в вашем профиле.","Один из вас открывает комнату, остальные входят в неё из списка.","Когда все нажмут «Готов», хозяин начинает партию."} do
		self:Put("bold",tostring(i),x,ty,17,Main.copper())
		ty=self:Para(text,x+26,ty,wide-26,15,Main.dim())+12
	end
	self:Button("Позвать друзей",x,ty+4,wide,44,function() self:Invite_() end)
	ty+=88
	self:R_(x,ty-14,wide,1,Main.edge())
	self:Put("bold","Если выйти из партии",x,ty+20,18,Main.ink())
	self:Para("Студией займётся автоматика. Пока партия идёт на этом сервере, вы найдёте её в списке комнат и получите студию обратно. После выхода последнего игрока партия закрывается.",x,ty+50,wide,15,Main.dim())
end
function Main:DrawCalling()
	self:Panel(520,270,560,190)
	self:Put("bold","Входим в комнату"..string.rep(".",1+math.floor(self.t*2)%3),552,322,22,Main.ink())
	self:Para("Обычно это занимает секунду.",552,356,496,16,Main.dim())
	self:Button("Отмена",552,392,130,46,function() self:QuitParty() end)
end
function Main:DrawInvite(x,y,w,h,host)
	self:Panel(x,y,w,h)
	self:Put("bold","Позвать ещё кого-то",x+20,y+34,18,Main.ink())
	self:Para("Друзья придут на этот сервер и увидят комнату в списке сетевых игр.",x+20,y+60,w-40,15,Main.dim())
	if host~=nil then
		self:Button("Позвать друзей",x+20,y+h-54,170,38,function() self:Invite_() end,true)
		self:Answers("Вход",x+200,y+h-54,w-220,38,{"Все","Только друзья"},if self.party.Room.Closed then 1 else 0,function(i) host:SetClosed(i==1) end)
	else self:Button("Позвать друзей",x+20,y+h-54,170,38,function() self:Invite_() end) end
end
-- The lower bar of the room stays in sight on a phone.
function Main:RoomBar()
	local party=self.party
	if party.Room==nil or party.Stand~=2 then return end
	local pane=self.pane
	local low,right=764,pane.left+256+pane.w/pane.scale
	self:DrawRect(R.rect(-400,low,3000,80),Main.bar()) self:DrawRect(R.rect(-400,low,3000,1),Main.edge())
	local host=R.host(party)
	local me=party.Room.Chairs[party.Mine+1]
	local wait=if host then host:BeginBlock() elseif me.Ready then "Ждём, когда хозяин комнаты начнёт." else "Проверьте правила и место старта."
	local go=host and wait==""
	self:DrawCircle(v2(30,800),6,if go or me.Ready and not host then Main.cyan() else Main.gold())
	self:Put("sans",Main.Cut("sans",if wait=="" then "Все готовы, можно начинать." else wait,right-420,20),48,807,20,Main.ink())
	if host then self:Button("Начать партию",right-300,772,280,56,function() host:Begin() end,true,go)
	else self:Button(if me.Ready then "Я ещё не готов" else "Готов",right-300,772,280,56,function() local c=table.clone(me) c.Ready=not me.Ready self:Sit(c) end,not me.Ready) end
end

-- ---- the best studios of all players
function Main:DrawBest()
	self:PageHead("Лучшие студии","Доля основателей в среднем за последний год. В список попадают законченные партии одиночной игры.")
	local Starts=D.Starts
	local x=384
	self.bestAt=self.bestAt or 0
	for i,s in Starts.All do
		local width=R.trunc(Main.Len("bold",s.Name,15))+34
		self:Button(s.Name,x,150,width,40,function() self.bestAt=i-1 self:AskBest() end,self.bestAt==i-1)
		x+=width+8
	end
	self:Panel(384,206,1168,594)
	local list=self.best and self.best[self.bestAt]
	if not list then self:Put("sans","Загружаем…",416,256,17,Main.dim()) self:AskBest() return end
	if #list==0 then self:Para("Здесь ещё никого нет. Доиграйте партию с этим началом, и ваше имя появится первым.",416,256,700,17,Main.dim()) return end
	for i,q in list do
		if i>10 then break end
		local y=206+20+(i-1)*56
		local own=q.Own
		if own then self:Box(396,y,1144,50,Main.pick(),Main.pick(),6) end
		self:Put("bold",tostring(i),416,y+33,22,if i<4 then Main.copper() else Main.dim())
		self:Put("bold",q.Name,470,y+33,18,Main.ink())
		if q.Star then self:Put("bold","★",470+Main.Len("bold",q.Name,18)+8,y+33,16,Main.copper()) end
		local v=Main.Usd(q.Stake)
		self:Put("mono",v,1520-Main.Len("mono",v,18),y+33,18,Main.ink())
	end
end

-- ---- the shop: thanks and conveniences, nothing in it makes a studio stronger
function Main:DrawShop()
	self:PageHead("Магазин","Покупки меняют вид игры и число сохранений. На цены, модели и исход партии они не влияют.")
	local s=self.shop or {patron=0,archive=0,tips={}}
	local w=572
	local function card(x,y,h,title,say,button,act,enabled,done)
		self:Panel(x,y,w,h)
		self:Put("bold",title,x+28,y+44,22,Main.ink())
		local ty=y+78
		for _,line in say do ty=self:Para(line,x+28,ty,w-56,16,Main.dim())+6 end
		if done then self:Put("bold",done,x+28,y+h-36,17,Main.cyan())
		else self:Button(button,x+28,y+h-64,240,44,act,true,enabled) end
	end
	local function price(id) local p=self.prices and self.prices[id] return if p then "Купить за "..p.." R$" else "Купить" end
	card(384,150,316,"Меценат",{"Пять дополнительных оттенков оформления: золото, океан, лес, закат и графит.","Звезда рядом с именем в комнатах, в разговоре и в списке лучших студий.","Покупается один раз и остаётся навсегда."},if s.patron>0 then price(s.patron) else "Скоро",function() self.link.Buy("pass",s.patron) end,s.patron>0,if self.patron then "Спасибо! Оттенки ждут в настройках, раздел «Экран»." else nil)
	card(384+w+24,150,316,"Архив",{"Восемь мест для одиночных партий вместо трёх.","Удобно, если вы пробуете разные начала и хотите сравнивать партии.","Покупается один раз и остаётся навсегда."},if s.archive>0 then price(s.archive) else "Скоро",function() self.link.Buy("pass",s.archive) end,s.archive>0,if self.archive then "Спасибо! Все восемь мест открыты." else nil)
	self:Panel(384,490,1168,310)
	self:Put("bold","Поддержать разработку",412,534,22,Main.ink())
	self:Para("Просто спасибо авторам. Ваше имя появится в списке справа, больше ничего не изменится.",412,566,560,16,Main.dim())
	local y=622
	if #s.tips==0 then self:Put("sans","Скоро здесь появятся кнопки.",412,650,16,Main.faint()) end
	for i,q in s.tips do
		if i>4 then break end
		self:Button(q.name..(if self.prices and self.prices[q.id] then "  "..self.prices[q.id].." R$" else ""),412+((i-1)%2)*284,y+((i-1)//2)*58,272,46,function() self.link.Buy("product",q.id) end)
	end
	self:R_(1000,512,1,266,Main.edge())
	self:Put("bold","Больше всех помогли",1028,534,18,Main.ink())
	local list=self.thanks or {}
	if #list==0 then self:Put("sans","Станьте первым.",1028,566,15,Main.dim()) end
	for i,q in list do
		if i>7 then break end
		self:Put("bold",tostring(i),1028,564+(i-1)*31,15,Main.copper()) self:Put("sans",Main.Cut("sans",q.Name,300,16),1054,564+(i-1)*31,16,Main.ink())
		local v=q.Sum.." R$" self:Put("mono",v,1524-Main.Len("mono",v,15),564+(i-1)*31,15,Main.dim())
	end
end

-- ---- settings
Main.Accents={ -- light and dark: the colour, the same under the pointer, the soft fill
	{"Медь",{0xa9643a,0xd08a5c},{0x8c4f2b,0xe3a278},{0xf5e9e0,0x46342a}},
	{"Золото",{0x8f6a12,0xe0b64a},{0x75560c,0xf0c964},{0xf6eed8,0x433a20}},
	{"Океан",{0x1f6f9c,0x5fb4e0},{0x175a80,0x7cc6ee},{0xe0eef6,0x1f3a4a}},
	{"Лес",{0x3d7a3a,0x86c17c},{0x2f622d,0x9dd194},{0xe4f0e2,0x2a3f29}},
	{"Закат",{0xb0406a,0xf08bb0},{0x923255,0xf7a5c3},{0xf8e4ec,0x4a2a38}},
	{"Графит",{0x4d5a68,0xaab6c4},{0x3b4652,0xc0cad6},{0xe6eaee,0x333c46}}}
function Main.Wear(i)
	local a=Main.Accents[i+1] or Main.Accents[1]
	Main.accent=i
	local function pair(p) local light,dark=Main.Hex(p[1]),Main.Hex(p[2]) return function() return if Main.dusk then dark else light end end
	Main.copper=pair(a[2]) Main.deep=pair(a[3]) Main.pick=pair(a[4])
	Main.glow=Main.Hex(a[2][2])
	local e=Main.evening
	for _,q in Main.Accents do for k=2,4 do R.drop(e,Main.Hex(q[k][1])) end end
	for k=2,4 do R.put(e,Main.Hex(a[k][1]),Main.Hex(a[k][2])) end
end
local Shelves={{"Экран","screen"},{"Звук","sound"},{"Игра","play"},{"Управление","keys"},{"Данные","data"}}
function Main:SettingsPane(x,y,w,h)
	self:Panel(x,y,w,h) self:R_(x+232,y+1,1,h-2,Main.edge())
	for i,s in Shelves do
		local top=y+16+(i-1)*50
		local box=R.rect(x+12,top,208,44)
		local on=i-1==self.settingsAt
		if on or box:HasPoint(self.pointer) then local c=if on then Main.pick() else Main.over() self:Box(x+12,top,208,44,c,c,8) end
		if on then self:Box(x+12,top+8,4,28,Main.copper(),Main.copper(),2) end
		self:Put(if on then "bold" else "sans",s[1],x+32,top+28,16,Main.ink())
		self:Link(box,"Настройки: "..s[1],function() self.settingsAt=i-1 self.binding=-1 self.settled="" self.typing="" end)
	end
	self:RowsAt(x+264,y+24,w-296)
	local at=Shelves[self.settingsAt+1][2]
	if at=="screen" then self:ScreenRows() elseif at=="sound" then self:SoundRows() elseif at=="play" then self:PlayRows() elseif at=="keys" then self:KeyRows() else self:DataRows() end
end
function Main:ScreenRows()
	self:RowOf(Main.Raw("Язык / Language"),"",Main.Tongues,Main.tongue,function(i) self:Kept(function() Main.tongue=i end) end,360,true,60)
	self:RowOf("Цвета","Тёмная тема легче для глаз вечером.",{"Светлая","Тёмная"},self.theme,function(i) self:Kept(function() self.theme=i self:UseTheme(i==1) end) end,240)
	local y=self:Asked("Оттенок",if self.patron then "Вы открыли все оттенки. Спасибо!" else "Медь есть у всех, остальные открывает «Меценат» в магазине.",300,68)
	for i,a in Main.Accents do
		local x=self.rowX+self.rowW-300+(i-1)*50
		local own=i==1 or self.patron
		local box=R.rect(x,y+2,44,38)
		self:Box(x,y+2,44,38,Main.panel(),if Main.accent==i-1 then Main.ink() elseif box:HasPoint(self.pointer) then Main.copper() else Main.edge(),8,if Main.accent==i-1 then 2 else 1)
		self:DrawCircle(v2(x+22,y+21),11,R.veil(Main.Hex(a[2][if Main.dusk then 2 else 1]),if own then 1 else .45))
		self:Link(box,"Оттенок: "..a[1],function() if own then self:Kept(function() Main.Wear(i-1) end) else self.settings=false if self.opening then self:ShowPage(SHOP) else self:Welcome(SHOP) end end end)
	end
	self:RowYes("Крупный текст","Длинные названия сократятся, целиком их видно при наведении.",Main.large,function(v) self:Kept(function() Main.large=v end) end)
	self:RowYes("Меньше движения","Огни на карте и сообщения появляются сразу.",self.calm,function(v) self:Kept(function() self.calm=v end) end)
	if self.phone then
		local sizes={.8,1,1.2,1.4}
		local now=0
		for i,k in sizes do if math.abs(self.near-k)<.11 then now=i end end
		self:RowOf("Размер страницы","То же делают два пальца на экране.",{"Мельче","Обычный","Крупнее","Самый крупный"},now-1,function(i) self:Kept(function() self.near=sizes[i+1] end) end,420)
	end
end
function Main:SoundRows()
	self:RowLevel("Общая громкость","",self.masterLevel,function(v) self.masterLevel=v self:Levels() end)
	if self.link.Music then self:RowLevel("Музыка","",self.musicLevel,function(v) self.musicLevel=v self:Levels() end) end
	self:RowLevel("Звуки","Щелчки, готовые модели, деньги и новости.",self.signalLevel,function(v) self.signalLevel=v self:Levels() end)
	self:RowYes("Сигнал каждого месяца","Тихий звук, когда начинается новый месяц.",self.ticks,function(v) self:Kept(function() self.ticks=v end) end)
	self:RowYes("Сигналы сетевой партии","Кто-то вошёл, написал, предложил сделку или напал.",self.bells,function(v) self:Kept(function() self.bells=v end) end)
end
function Main:KeyRows()
	for i,a in Main.Acts do
		self:RowButton(a[1],a[2],if self.binding==i-1 then "Нажмите клавишу" else Main.KeyName(self.keys[i]),function() self.binding=if self.binding==i-1 then -1 else i-1 self.settled="" end,true,190,58)
	end
	self:Para(if self.settled~="" then self.settled else "Цифры открывают разделы, стрелки ← → переключают вкладки. На телефоне страницу двигают пальцем, а долгое нажатие объясняет, что под ним.",self.rowX,self.rowY+18,self.rowW,15,if self.settled~="" then Main.gold() else Main.dim())
end
function Main:DataRows()
	local y=self:Asked("Сохранения",self.saving or "Партии хранятся в облаке Roblox и открываются на любом устройстве.",10,68)
	self:Twice("Итоги партий",if #self.pasts==0 then "Список пуст." else Main.Count(#self.pasts,"партия","партии","партий").." в списке. Сохранения останутся.","Очистить список",function() table.clear(self.pasts) self:KeepPasts() end,#self.pasts>0)
	self:Twice("Обычные настройки","Сохранения и покупки останутся.","Вернуть обычные",function() self:ForgetSettings() end,true)
	self:Chapter("Об игре")
	self:Para("Singularity "..self.version..". Технологии, цены на серверы и даты до конца 2026 года взяты из жизни, числа и всё, что позже, придуманы для игры. Компании-соперники вымышлены.",self.rowX,self.rowY+6,self.rowW,15,Main.dim())
	self:Para("Границы штатов: us-atlas, лицензия ISC.",self.rowX,self.rowY+58,self.rowW,15,Main.dim())
end
end
