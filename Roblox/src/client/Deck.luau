--!nocheck
--!optimize 2
-- The place of everything on the screen, the pointer, the finger and the keys.
-- A computer and a tablet show the whole picture of the game at once. On a phone it is cut into parts: a bar above, the halls on the left,
-- the tabs, the main action below, and the page itself, which moves under the finger and grows between two fingers.
return function(D,R,Paint)
local Main=D.Main
local max,min,floor=math.max,math.min,math.floor
local v2=R.v2
local AWAY=v2(-99999,-99999)
local WIDE,TALL,LEFT,TOP=1600,836,-256,-34
local ORDER={"under","all","page","tabs","foot","top","rail","over","tip"}

function Main:Deck(gui)
	self.gui=gui
	self.panes={}
	for z,name in ORDER do
		local pane=Paint.layer(gui,name,z+1)
		pane.nights={} pane.mouse=AWAY pane.off=true pane.clip.Visible=false
		self.panes[name]=pane
	end
	self.pan={}
	self.W=1600 self.H=836
	self.inset={left=0,right=0,top=0,height=0,low=0}
	self.jobs={}
	self.dirty=true
	self.near=1
	self:On("all")
end
-- Everything that has to be drawn again only sets a mark, the picture is made at most once a frame.
function Main:Wake() self.dirty=true end

-- ---- places
local function show(pane,on) if pane.off==on then pane.off=not on pane.clip.Visible=on end end
function Main:Fits() return min(self.W/WIDE,self.H/TALL) end
local function lay(self)
	local W,H,p,i=self.W,self.H,self.panes,self.inset
	local fit=self:Fits()
	self.phone=fit<.58
	Main.finger=self.touch
	if not self.phone then
		-- The picture stands at the bottom, so that the buttons of Roblox get the free place above.
		local slack=H-TALL*fit
		local top=if slack>i.height then i.height+(slack-i.height)/2 else slack
		local x,y=LEFT-(W/fit-WIDE)/2,TOP-top/fit
		self.brand=if top<i.height-8 then max(0,i.left/fit+x-LEFT) else 0
		for _,name in {"under","all","over","tip"} do p[name]:Place(0,0,W,H,x,y,fit) end
		show(p.under,not self.opening and self.hall~=0) show(p.all,true)
		for _,name in {"page","tabs","foot","top","rail","over","tip"} do show(p[name],false) end
		return
	end
	self.brand=0
	show(p.under,false) show(p.all,false) show(p.page,true) show(p.over,true) show(p.tip,true)
	local u=math.clamp(min(W/760,H/360),.8,1.7)
	self.unit=u
	local safe=max(i.safe or 0,0)
	local z=u*.72*self.near
	local page=p.page
	local key,x0,y0,x1,y1
	local X,E=safe,W
	if self.opening and self.party~=nil then
		show(p.tabs,false) show(p.top,false) show(p.rail,false) show(p.foot,true)
		local bar=min(1,(E-X)/1240)*.86
		p.foot:Place(0,H-72*bar,W,72*bar,LEFT-X/bar,730,bar)
		x0,y0,x1,y1=LEFT+12,TOP,LEFT+1588,TOP+762 key="room"
		page:Place(X,0,E-X,H-72*bar,page.left,page.top,z)
	elseif self.opening then
		show(p.tabs,false) show(p.top,false) show(p.foot,false) show(p.rail,true)
		local w=170*u
		p.rail:Place(0,0,X+w,H,-X/u,0,u)
		key="menu"..self.page
		if self.page==0 then x0,y0,x1,y1=LEFT+337,TOP,LEFT+1600,TOP+836 z=max(H/836,(E-X-w)/1263) else x0,y0,x1,y1=LEFT+370,TOP+48,LEFT+1566,TOP+816 end
		page:Place(X+w,0,E-X-w,H,page.left,page.top,z)
	else
		local bar,side,tabs,foot=40*u,54*u,if self.hall~=0 then 32*u else 0,40*u
		show(p.tabs,self.hall~=0) show(p.top,true) show(p.rail,true) show(p.foot,true)
		local from=max(X,i.left)
		p.top:Place(from,0,W-from,bar,0,0,u)
		p.rail:Place(0,max(bar,i.low),X+side,H-max(bar,i.low),-X/u,0,u)
		p.tabs:Place(X+side,bar,W-X-side,tabs,p.tabs.left,66,u*.84)
		p.foot:Place(X+side,H-foot,W-X-side,foot,0,0,u)
		page:Place(X+side,bar+tabs,E-X-side,H-bar-tabs-foot,page.left,page.top,z)
		x0,y0,x1,y1=-90,if self.hall==0 then 18 else 101,if #self.pins>0 then 1344 else 1286,706
		if #self.pins>0 then y0=if self.hall==0 then 30 else 100 end
		key=self.hall.."/"..self.shelf
	end
	-- A new page starts at its beginning.
	if self.pageKey~=key then
		self.pageKey=key
		page:Move(x0,y0)
		if string.find(key,"/",1,true) and not string.find(key,"^"..tostring(self.tabsOf).."/") then self.tabsOf=self.hall p.tabs:Move(-84,66) end
		if key=="room" then page:Move(LEFT+12,TOP) end
	end
	if key~="menu0" then x1+=(i.right or 0)/z end
	self.limits={page={x0,y0,x1,y1},tabs={-84,66,max(-84+p.tabs.w/p.tabs.scale,self.tabsEnd or 0),66+p.tabs.h/p.tabs.scale}}
	self:Keep("page",page.left,page.top) self:Keep("tabs",p.tabs.left,p.tabs.top)
	p.tip:Place(0,0,W,H,0,0,u*.9)
end
-- Moves a page, but not further than its edges. What is smaller than its window stands in the middle.
function Main:Keep(name,left,top)
	local pane,l=self.panes[name],self.limits and self.limits[name]
	if not l then return end
	local w,h=pane.w/pane.scale,pane.h/pane.scale
	left=if l[3]-l[1]<=w then l[1]-(w-(l[3]-l[1]))/2 else math.clamp(left,l[1],l[3]-w)
	top=if l[4]-l[2]<=h then l[2] else math.clamp(top,l[2],l[4]-h)
	pane:Move(left,top)
end
-- A dialog on a phone stands in the middle and moves too, if it does not fit.
local function float(self)
	local pane=self.panes.over
	if pane.n==0 then show(pane,false) self.overKey=nil return end
	local x0,y0,x1,y1=math.huge,math.huge,-math.huge,-math.huge
	for j=1,pane.n do local o=pane.ops[j] if o.k==1 then x0=min(x0,o.x) y0=min(y0,o.y) x1=max(x1,o.x+o.w) y1=max(y1,o.y+o.h) end end
	x0-=10 y0-=10 x1+=10 y1+=10
	local z=math.clamp(min(self.W/(x1-x0),self.H/(y1-y0)),.74*self.unit,1.1*self.unit)
	pane:Place(0,0,self.W,self.H,pane.left,pane.top,z)
	local key=floor(x0)..":"..floor(x1)
	self.limits.over={x0,y0,x1,y1}
	if self.overKey~=key then self.overKey=key pane:Move(x0,y0) end
	self:Keep("over",pane.left,pane.top)
	if (y1-y0)*z<self.H then pane:Move(pane.left,(y0+y1)/2-self.H/z/2) end
end

-- ---- the picture
local function under(self,x,y) -- the pane below the pointer
	for z=#ORDER-1,1,-1 do local pane=self.panes[ORDER[z]] if not pane.off and pane:Holds(x,y) and not (ORDER[z]=="over" and pane.n==0) then return pane end end
	return nil
end
function Main:Point()
	local at=self.at
	local top=if at then under(self,at.X,at.Y) else nil
	for name,pane in self.panes do
		if at and (pane==top or name=="tip") then pane.mouse=v2(pane:Point(at.X,at.Y)) elseif name=="under" and at then pane.mouse=AWAY else pane.mouse=AWAY end
	end
	return top
end
function Main:Draw()
	lay(self)
	self:Point()
	self.overlay=false self.hint=""
	table.clear(self.hit) table.clear(self.named) R.wipe(self.blanks) table.clear(self.blankOrder)
	for name,pane in self.panes do if name~="under" then pane:Clear() table.clear(pane.nights) end end
	self.gui.Backing.BackgroundColor3=Color3.new(Main.paper().R,Main.paper().G,Main.paper().B)
	self:On("all")
	if self.opening then self:DrawWelcome() else self:DrawStudio() end
	if not self.opening and self:Online() then self:DrawReturning() end
	self:On(if self.phone then "over" else "all") self.veiled=false
	if self.telling then self:TellBox()
	elseif self:Asking() then self:AskBox()
	elseif self.settings then self:SettingsBox()
	elseif self.shut~="" then self:ShutBox()
	elseif not self.opening and self.menu then if self:Online() then self:MatchMenu() else self:StudioMenu() end
	elseif self.guide then self:HelpBox()
	elseif not self.opening and self.launching~=nil then self:LaunchBox()
	elseif self.hint~="" and (not self.patient or self.t-self.moved>.7) and self.at then self:Bubble(self.hint) end
	if self.typing~="" and self.blanks.m[self.typing]==nil then self.typing="" end
	if self.phone then
		float(self)
		self.panes.over.clip.BackgroundTransparency=if self.veiled then .35 else 1
		self.panes.over.clip.BackgroundColor3=Color3.new(.05,.07,.09)
	end
	for _,pane in self.panes do if not pane.off then pane:Show() end end
	if self.focus then
		local name=self.focus
		self.focus=nil
		if not self.touch then for _,pane in self.panes do if not pane.off and pane:Focus(name) then break end end end
	end
	Paint.tidy()
end
-- Dialogs darken everything behind them. A rectangle at the edge of the picture goes on to the edge of the screen.
function Main:Veil() self.veiled=true if not self.phone then self:DrawRect(Main.Canvas,Main.veil()) end end
local plain=Main.DrawRect
local function spread(pane,x,y,w,h)
	local e,b=x+w,y+h
	if w>=WIDE or h>=TALL then
		local s=pane.scale
		if x<=LEFT then x=min(x,pane.left) end
		if e>=LEFT+WIDE then e=max(e,pane.left+pane.w/s) end
		if y<=TOP then y=min(y,pane.top) end
		if b>=TOP+TALL then b=max(b,pane.top+pane.h/s) end
	end
	return x,y,e-x,b-y
end
function Main:DrawRect(box,c)
	local p,z,k,s=box.Position,box.Size,self.zoom,self.shift
	local x,y,w,h=spread(self.pane,p.X*k+s.X,p.Y*k+s.Y,z.X*k,z.Y*k)
	self.pane:Box(x,y,w,h,c,nil,0,0)
end
local flat=Main.R_
function Main:R_(x,y,w,h,c)
	if w>=WIDE then local a,b,d,e=spread(self.pane,x+self.shift.X,y+self.shift.Y,w,h) self.pane:Box(a,b,d,e,c,nil,0,0) return end
	flat(self,x,y,w,h,c)
end

-- ---- work. Buttons are pressed one after another: some of them wait for the server.
function Main:Work(kind,act)
	if self.working then
		if kind=="slide" then self.slideRest=act elseif #self.jobs<4 then self.jobs[#self.jobs+1]=act end
		return
	end
	self.working=true
	task.spawn(function()
		local job=act
		while job do
			local good,why=xpcall(job,debug.traceback)
			if not good then warn("Singularity: "..tostring(why)) end
			self:Wake()
			job=table.remove(self.jobs,1)
			if not job then job=self.slideRest self.slideRest=nil end
		end
		self.working=false
	end)
end
function Main:HitAt()
	local pane=self:Point()
	if not pane then return nil end
	local m=pane.mouse
	for _,h in self.hit do if h[3]==pane and h[1]:HasPoint(m) then return h end end
	return nil
end
function Main:Press(h)
	self.pane=h[3]
	self.mouse=h[3].mouse
	local act=h[2]
	self:Work("act",function()
		self.note="" self.sounded=false self.refused=nil
		act()
		if self.refused then self.note=self.refused end
		if not self.sounded and self.slide==nil and self.haul==nil then self:Signal("click") end
	end)
	-- The same place is not pressed twice before the picture has changed.
	table.clear(self.hit)
	self:Wake()
end

-- ---- the pointer
local HOLD,DRAG=.42,9
function Main:Down(x,y,touch)
	self.touch=touch
	self.at={X=x,Y=y} self.moved=self.t
	self.near_=nil
	local h=self:HitAt()
	if h and h[4]=="slide" then self:Press(h) return end
	if not touch and not self.phone then if h then self:Press(h) end return end
	-- On a phone the same touch may press, move the page or ask what this is.
	local pane=self:Point()
	self.hold={x=x,y=y,since=os.clock(),pane=pane,left=pane and pane.left,top=pane and pane.top,hit=h}
	self.fling=nil
	self:Wake()
end
local function scrolls(self,pane) return self.phone and pane~=nil and (pane==self.panes.page or pane==self.panes.tabs or pane==self.panes.over) end
function Main:Move(x,y)
	self.at={X=x,Y=y} self.moved=self.t
	if self.haul then self:Point() self.haul(self.panes.all.mouse) self:Wake() return end
	if self.slide then
		local px=self.slidePane:Point(x,y)
		self.slide((px-self.slideAt)/self.slideZoom)
		self:Wake()
		return
	end
	local o=self.hold
	if o then
		if not o.moves and math.abs(x-o.x)+math.abs(y-o.y)>DRAG then o.moves=true end
		if o.moves and scrolls(self,o.pane) then
			local pane=o.pane
			self:Keep(pane.name,o.left-(x-o.x)/pane.scale,o.top-(y-o.y)/pane.scale)
			local now=os.clock()
			if o.last then local d=max(.004,now-o.last[3]) o.speed={(x-o.last[1])/d*.6+(o.speed and o.speed[1]*.4 or 0),(y-o.last[2])/d*.6+(o.speed and o.speed[2]*.4 or 0)} end
			o.last={x,y,now}
			self.at=nil
		end
		return
	end
	self:Wake()
end
function Main:Up(x,y)
	if self.haul then self.haul=nil self:Wake() return end
	if self.slide then
		self.slide=nil
		if self.settings or self.opening then self:KeepSettings() self:Signal("click") end
		if self.touch then self.at=nil end
		self:Wake()
		return
	end
	local o=self.hold
	self.hold=nil
	if not o then return end
	if o.moves then
		if o.speed and os.clock()-o.last[3]<.08 then self.fling={pane=o.pane,x=o.speed[1],y=o.speed[2]} end
		self.at=nil self:Wake()
		return
	end
	self.at={X=x,Y=y}
	local long=os.clock()-o.since>HOLD
	local h=self:HitAt()
	if h and not long then self:Press(h) self.at=nil end -- otherwise the explanation of this place stays until the next touch
	self:Wake()
end
function Main:Wheel(turn)
	if not self.phone then return end
	local pane=self:Point()
	if scrolls(self,pane) then self:Keep(pane.name,pane.left,pane.top-turn*70) self:Wake() end
end
-- Two fingers change the size of the page.
function Main:Pinch(k,first)
	self.hold=nil self.at=nil
	if first or not self.near_ then self.near_=self.near end
	self.near=math.clamp(self.near_*k,.62,1.7)
	self:Wake()
end
function Main:Glide(dt)
	local f=self.fling
	if not f then return end
	local pane=f.pane
	self:Keep(pane.name,pane.left-f.x*dt/pane.scale,pane.top-f.y*dt/pane.scale)
	local k=math.exp(-dt*5)
	f.x*=k f.y*=k
	if math.abs(f.x)+math.abs(f.y)<20 then self.fling=nil end
end

-- ---- an explanation next to the pointer, on a phone above the finger
function Main:Bubble(text)
	self:On(if self.phone then "tip" else "all")
	self:Place(R.Vector2_Zero)
	self.overlay=true
	local pane,m=self.pane,self.mouse
	local w,h=pane.w/pane.scale,pane.h/pane.scale
	local width=min(330,floor(Main.Len("sans",text,14))+32)
	local lines=Main.Lines3(text,width-30,14)
	local tall=lines*21+17
	local x=math.clamp(if self.phone then m.X-width/2 else m.X+16,pane.left+8,pane.left+w-8-width)
	local y=if self.phone then m.Y-tall-26 elseif m.Y+22+tall>pane.top+h-8 then m.Y-tall-13 else m.Y+22
	if y<pane.top+4 then y=m.Y+26 end
	self:Box(x,y,width,tall,Main.night(),Main.night(),10)
	self:Para(text,x+15,y+22,width-30,14,Main.onNight())
	self.overlay=false
end

-- ---- keys. Esc belongs to Roblox, so Q closes windows.
local Acts={
	{"Остановить и пустить время","В сетевой партии просит паузу для всех.","Space"},{"Месяц до конца","В сетевой партии говорит остальным, что вы готовы.","M"},
	{"Ускорить время","В сетевой партии время у всех общее.","Equals"},{"Замедлить время","","Minus"},{"Написать игрокам","Открывает разговор сетевой партии.","Return"},
	{"Помощь","Объясняет открытую вкладку.","H"},{"Закрыть окно","Клавиша Esc занята меню Roblox.","Q"}}
Main.Acts=Acts
local names={Space="Пробел",Equals="+",Minus="−",Return="Enter",Comma=",",Period=".",Slash="/",Backquote="Ё",Semicolon=";",LeftBracket="[",RightBracket="]"}
function Main.KeyName(k) return names[k] or k end
function Main:KeyOf(act) return if act==6 then "F11" else Main.KeyName(self.keys[act+1]) end
local taken={Left=true,Right=true,Up=true,Down=true,Tab=true,Escape=true,Backspace=true,Delete=true,LeftShift=true,RightShift=true,LeftControl=true,RightControl=true,LeftAlt=true,RightAlt=true,Unknown=true,F9=true,F11=true}
local digits={One=1,Two=2,Three=3,Four=4,Five=5,Six=6,Seven=7,Eight=8,Nine=9,Zero=0}
function Main:Bind(key)
	local at=self.binding
	if taken[key] or digits[key] then self.settled="Клавиша "..Main.KeyName(key).." занята. Выберите другую." return end
	local other=table.find(self.keys,key)
	self.settled=""
	if other and other~=at+1 then self.keys[other]=self.keys[at+1] self.settled="«"..Acts[other][1].."» теперь на клавише "..Main.KeyName(self.keys[other]).."." end
	self.keys[at+1]=key self.binding=-1
	self:KeepSettings()
end
function Main:Key(key)
	self.touch=false
	self:Wake()
	if self.binding>=0 then self:Bind(key) return end
	local act=table.find(self.keys,key)
	if key=="KeypadPlus" then act=3 elseif key=="KeypadMinus" then act=4 elseif key=="KeypadEnter" then act=5 end
	if self.telling then if act==7 or key=="Return" then self.telling=nil end return end
	if self:Asking() then if key=="Return" then self:Work("act",function() self:AskAccept() end) end return end
	if self.opening and not self.settings then
		if self.party~=nil then if key=="Return" and self.party.Stand==2 then self:Fill("Сообщение") end return end
		if act==7 then if self.page==1 and self.fresh then self.fresh=false elseif self.page==3 and self.pastAt>=0 then self.pastAt=-1 elseif self.page~=0 then self:ShowPage(0) elseif self.within then self.opening=false end
		elseif key=="Return" then self:Work("act",function() if self.page==0 then self:Carry() elseif self.page==1 then if self:Filling() then self:StartCampaign() else self:ContinueCampaign() end end end) end
		return
	end
	if act==6 and not self.settings and not self.menu then self.guide=not self.guide self.pace=0 return end
	if act==7 then
		if self.settings then self.settings=false self:KeepSettings() elseif self.guide then self.guide=false elseif self.menu then self.menu=false
		elseif self.launching~=nil then self.launching=nil elseif self.confirm~="" then self.confirm="" else self:OpenHall(0) end
		return
	end
	if self.settings or self.menu or self.guide or self.launching~=nil or self.shut~="" then return end
	local online=self:Online()
	if act==5 then if online then if self.hall~=8 or self.shelf~=3 then self:OpenHall(8,3) end self:Fill("Сообщение") end
	elseif online and act==1 then self.party:Halt(self.party.Halted<0)
	elseif online and act==2 then self:SetReadyMatch(not self:MyReady())
	elseif online and (act==3 or act==4) then return
	elseif act==1 then self:Run(self.pace==0)
	elseif act==3 and not self.g:Over() then self:Shift(self.gear+1)
	elseif act==4 and not self.g:Over() then self:Shift(self.gear-1)
	elseif act==2 then self:NextMonth()
	elseif digits[key] and self:Rail()[digits[key]] then self:GoHall(self:Rail()[digits[key]])
	elseif (key=="Left" or key=="Right") and #Main.Halls[self.hall+1][4]>1 then
		local count=if self.hall==7 then self:Reached()+1 else #Main.Halls[self.hall+1][4]
		self:OpenHall(self.hall,(self.shelf+(if key=="Right" then 1 else count-1))%count)
	end
end
end
