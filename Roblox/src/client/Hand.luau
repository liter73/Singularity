--!nocheck
--!optimize 2
-- The small set of tools that all screens draw with: boxes, letters, lines, buttons, lines to type in and sliders. On a computer Godot
-- does this work (Desk.cs, Fields.cs, Shell.cs), here Paint does. Everything above it is translated from the C# files.
return function(D,R,Paint)
local Main,Hits=D.Main,D.Main_Hits
local max,min,floor=math.max,math.min,math.floor
local color,v2=R.color,R.v2

Main.sans="sans" Main.bold="bold" Main.mono="mono"
local hexes={}
function Main.Hex(n)
	local had=hexes[n]
	if not had then had=color(n//65536/255,n//256%256/255,n%256/255) hexes[n]=had end
	return had
end
local none=color(0,0,0,0)
local nightTop,nightLow=Main.Hex(0x232b32),Main.Hex(0x171d22)
local ramp={nightTop,nightLow}

-- ---- where the drawing goes
-- A pane is a layer of Paint with its own hits. The names of the panes and their places come from Deck.
function Main:On(name)
	local pane=self.panes[name] or self.panes.all
	self.pane=pane
	local m=pane.mouse
	self.mouse=m
	self.pointer=m
	self.shift=R.Vector2_Zero
	self.zoom=1
	self.nights=pane.nights
end
function Main:Place(at,scale)
	scale=scale or 1
	self.shift=at
	self.zoom=scale
	local m=self.mouse
	self.pointer=v2((m.X-at.X)/scale,(m.Y-at.Y)/scale)
end
function Main:Seen1_Rect2(box)
	local k,s,p,z=self.zoom,self.shift,box.Position,box.Size
	return R.rect(p.X*k+s.X,p.Y*k+s.Y,z.X*k,z.Y*k)
end
-- Numbers that only the owner of a studio sees, as in StudioStats.cs.
function Main:Seen1_String(code)
	if not Main.inner.m[code] then return true end
	for _,s in self.g.Studios do if not self:Bare(s) then return false end end
	return true
end
function Hits.new(m) return setmetatable({},{__index={Add=function(list,x) list[#list+1]={m:Seen1_Rect2(x[1]),x[2],m.pane,x[3]} end}}) end
function Main:Link(box,name,act)
	self.named[#self.named+1]={self:Seen1_Rect2(box),name,self.pane}
	self.hit:Add({box,act})
end

-- ---- shapes
function Main:Night(x,y)
	if self.overlay or Main.dusk then return false end
	local k,s=self.zoom,self.shift
	x=x*k+s.X y=y*k+s.Y
	for _,n in self.nights do
		local p,z=n.Position,n.Size
		if x>=p.X and y>=p.Y and x<p.X+z.X and y<p.Y+z.Y then return true end
	end
	return false
end
local function evening(c) return Main.evening.m[c] or c end
function Main:Box(x,y,w,h,fill,edge,radius,line)
	if self:Night(x+w/2,y+h/2) then fill=evening(fill) edge=evening(edge) end
	radius=radius or 10
	radius=if radius>=14 then 7 elseif radius>=8 then 4 else min(radius,3)
	local k,s=self.zoom,self.shift
	self.pane:Box(x*k+s.X,y*k+s.Y,w*k,h*k,fill,edge,min(radius,h/2)*k,(line or 1)*k)
end
function Main:Panel(x,y,w,h,dark)
	if not dark or self.overlay then self:Box(x,y,w,h,Main.panel(),Main.edge(),16) return end
	table.insert(self.nights,self:Seen1_Rect2(R.rect(x,y,w,h)))
	if Main.dusk then self:Box(x,y,w,h,Main.night(),Main.edge(),16) return end
	local k,s=self.zoom,self.shift
	self.pane:Box(x*k+s.X,y*k+s.Y,w*k,h*k,nightTop,nil,7*k,0,ramp)
end
function Main:R_(x,y,w,h,c)
	if h>70 and c==Main.panel() then self:Panel(x,y,w,h) return end
	if self:Night(x+w/2,y+h/2) then c=evening(c) end
	local k,s=self.zoom,self.shift
	self.pane:Box(x*k+s.X,y*k+s.Y,w*k,h*k,c,nil,0,0)
end
function Main:DrawRect(box,c)
	local p,z,k,s=box.Position,box.Size,self.zoom,self.shift
	self.pane:Box(p.X*k+s.X,p.Y*k+s.Y,z.X*k,z.Y*k,c,nil,0,0)
end
function Main:DrawCircle(c,r,tint)
	local k,s=self.zoom,self.shift
	self.pane:Box((c.X-r)*k+s.X,(c.Y-r)*k+s.Y,2*r*k,2*r*k,tint,nil,r*k,0)
end
function Main:Dot(x,y,r,c) self:DrawCircle(v2(x,y),r,if self:Night(x,y) then evening(c) else c) end
-- A slanted line of Roblox cannot be seen through, so its colour is mixed with what usually lies behind it.
local mixes={}
local function solid(self,c,p)
	if c.A>.99 then return c end
	local below=if not self.overlay and self:Night(p.X,p.Y) then nightLow else Main.panel()
	local had=mixes[below]
	if not had then had=setmetatable({},{__mode="k"}) mixes[below]=had end
	local m=had[c]
	if not m then m=color(below.R+(c.R-below.R)*c.A,below.G+(c.G-below.G)*c.A,below.B+(c.B-below.B)*c.A) had[c]=m end
	return m
end
function Main:DrawLine(a,b,c,width)
	width=if width and width>0 then width else 1
	local k,s=self.zoom,self.shift
	if a.X==b.X or a.Y==b.Y then
		local x,y,w,h=min(a.X,b.X),min(a.Y,b.Y),math.abs(a.X-b.X),math.abs(a.Y-b.Y)
		if w==0 then x-=width/2 w=width else y-=width/2 h=width end
		self.pane:Box(x*k+s.X,y*k+s.Y,w*k,h*k,c,nil,0,0)
	else self.pane:Path({a,b},solid(self,c,a),width*k,k,s.X,s.Y) end
end
function Main:DrawPolyline(points,c,width) if #points>1 then self.pane:Path(points,solid(self,c,points[1]),(width or 1)*self.zoom,self.zoom,self.shift.X,self.shift.Y) end end
function Main:DrawColoredPolygon(points,c) if #points>2 then self.pane:Area(points,c,self.zoom,self.shift.X,self.shift.Y) end end
function Main:DrawArc(c,r,from,to,count,tint,width)
	width=width or 1
	local k,s=self.zoom,self.shift
	if to-from>6.28 then
		local o=r+width/2
		self.pane:Box((c.X-o)*k+s.X,(c.Y-o)*k+s.Y,2*o*k,2*o*k,none,tint,o*k,width*k)
		return
	end
	if to-from<.001 then return end
	local n=max(3,min(count,math.ceil(count*(to-from)/4)))
	local points=table.create(n)
	for i=0,n-1 do local a=from+(to-from)*i/(n-1) points[i+1]={X=c.X+math.cos(a)*r,Y=c.Y+math.sin(a)*r} end
	self.pane:Path(points,solid(self,tint,c),width*k,k,s.X,s.Y)
end
function Main:DrawDashedLine(a,b,c,width,dash)
	dash=dash or 2
	local long=math.sqrt((b.X-a.X)^2+(b.Y-a.Y)^2)
	local at=0
	while at<long do
		local e=min(long,at+dash)
		self:DrawLine(v2(a.X+(b.X-a.X)*at/long,a.Y+(b.Y-a.Y)*at/long),v2(a.X+(b.X-a.X)*e/long,a.Y+(b.Y-a.Y)*e/long),c,width)
		at+=2*dash
	end
end

-- ---- letters
function Main:Put(face,text,x,y,size,c)
	if self:Night(x+2,y-3) then c=evening(c) end
	local k,s=self.zoom,self.shift
	self.pane:Text(face,text,x*k+s.X,y*k+s.Y,Main.Sized(size)*k,c)
end
function Main.Len(face,text,size) return Paint.width(face,text)*Main.Sized(size)/1000 end

-- ---- lines to type in. The letters are typed into an object of Roblox, so the keyboard of a phone and other languages work.
function Main:Field(name,x,y,w,h,get,set,limit,empty,enter,secret,enabled)
	if enabled==nil then enabled=true end
	local text=get()
	local on=enabled and self.typing==name
	local box=R.rect(x,y,w,h)
	local hover=enabled and box:HasPoint(self.pointer)
	self:Box(x,y,w,h,if on then Main.panel() else Main.navy(),if on or hover then Main.copper() else Main.edge(),8,if on then 2 else 1)
	local size=if h>=44 then 18 else 16
	if not enabled then
		self:Put("sans",if text~="" then Main.Raw(Main.Cut("sans",Main.Raw(text),w-28,size)) else empty or "",x+14,y+h/2+size*.36,size,if text~="" then Main.dim() else Main.faint())
		return
	end
	R.put(self.blanks,name,{Get=get,Set=set,Limit=limit,Enter=enter})
	self.blankOrder[#self.blankOrder+1]=name
	local k,s=self.zoom,self.shift
	self.pane:Entry(name,(x+14)*k+s.X,(y+2)*k+s.Y,(w-24)*k,(h-4)*k,text,Main.Sized(size)*k,if self:Night(x+w/2,y+h/2) then evening(Main.ink()) else Main.ink(),Main.Shown(empty or ""),Main.faint(),limit,secret,set,enter)
	self:Link(box,name,function() self:Fill(name) end)
end
-- The line gets the keys as soon as it is on the screen. On a phone this would bring up the keyboard, there the player touches the line.
function Main:Fill(name) self.typing=name self.focus=name end

-- ---- sliders. While one moves, the last value waits until the server has answered to the one before.
function Main:Slider(x,y,width,low,high,each,value,set)
	local key=x..":"..y..":"..low..":"..high
	local holds=self.slide~=nil and self.slideKey==key
	if holds then value=self.slideNow end
	local at=width*math.clamp((value-low)/max(1,high-low),0,1)
	self:Box(x,y-3,width,6,Main.edge(),Main.edge(),3)
	self:Box(x,y-3,max(6,at),6,Main.copper(),Main.copper(),3)
	self:Dot(x+at,y,if holds then 11 else 9,Main.copper())
	local shift,zoom,pane=self.shift.X,self.zoom,self.pane
	local function to(px)
		local v=math.clamp(low+R.round((px-x)/width*(high-low)/each)*each,low,high)
		if v==self.slideNow then return end
		self.slideNow=v
		self:Work("slide",function() set(v) end)
	end
	self.hit:Add({R.rect(x-14,y-18,width+28,36),function()
		self.slide=to self.slideAt=shift self.slideZoom=zoom self.slidePane=pane self.slideKey=key self.slideNow=nil
		to((pane.mouse.X-shift)/zoom)
	end,"slide"})
end

-- ---- the country. The outlines are scaled once for every size.
local sheets={}
function Main:Country(at,k,land,line,own)
	local all=sheets[k]
	if not all then
		all={}
		for _,s in D.UsaMap.Shapes() do
			local rings,closed={},{}
			for i,ring in s.Rings do
				local r=table.create(#ring+1)
				for j,p in ring do r[j]=v2(p.X*k,p.Y*k) end
				rings[i]=r
				local c=table.clone(r) c[#c+1]=r[1] closed[i]=c
			end
			all[#all+1]={s.Code,rings,closed}
		end
		sheets[k]=all
	end
	local z,dx,dy=self.zoom,at.X*self.zoom+self.shift.X,at.Y*self.zoom+self.shift.Y
	for _,s in all do
		local fill=own and own(s[1]) or land
		for _,ring in s[2] do self.pane:Area(ring,fill,z,dx,dy) end
	end
	local edge=solid(self,line,at)
	for _,s in all do for _,ring in s[3] do self.pane:Path(ring,edge,1.1*z,z,dx,dy) end end
end
end
