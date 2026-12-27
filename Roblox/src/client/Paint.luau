--!nocheck
--!optimize 2
-- Draws what the screens ask for with the objects of Roblox. A screen is drawn anew after every change, as on a computer, but here
-- a picture is only a list of shapes: the same objects are used again and only the properties that differ are written.
local Paint={}
local TextService=game:GetService("TextService")
local Widths=require(script.Parent.Widths)
local floor,round,max,min,abs=math.floor,math.round,math.max,math.min,math.abs

-- ---- letters
local faces={
	sans=Font.new("rbxasset://fonts/families/Roboto.json",Enum.FontWeight.Regular),
	bold=Font.new("rbxasset://fonts/families/Roboto.json",Enum.FontWeight.Bold),
	mono=Font.new("rbxasset://fonts/families/RobotoMono.json",Enum.FontWeight.Medium),
}
Paint.faces=faces
-- TextSize is the height of a line, the screens speak of the size of a letter. How they relate is measured once, until then the usual ratio stands.
local ratio={sans=1.172,bold=1.172,mono=1.319}
local lengths={sans={},bold={},mono={}}
function Paint.width(face,text) -- in thousandths of the size
	local had=lengths[face][text]
	if had then return had end
	local w,sum=Widths[face],0
	for _,c in utf8.codes(text) do sum+=w[c] or (if c>=0x2000 then 980 else 600) end
	lengths[face][text]=sum
	return sum
end
local kept=0
function Paint.tidy() kept+=1 if kept>200 then kept=0 for _,l in lengths do local n=0 for _ in l do n+=1 end if n>6000 then table.clear(l) end end end end
function Paint.measure()
	local sample="Студия искусственного интеллекта 2019–2030, 48 250 000 $"
	for name,face in faces do
		task.spawn(function()
			local good,size=pcall(function()
				local p=Instance.new("GetTextBoundsParams")
				p.Text=sample p.Font=face p.Size=50 p.Width=100000
				return TextService:GetTextBoundsAsync(p)
			end)
			if not good or size.X<=0 then return end
			local em=size.X/(Paint.width(name,sample)/1000)
			local r=50/em
			if r>.8 and r<2 and abs(r-ratio[name])>.01 then ratio[name]=r if Paint.changed then Paint.changed() end end
		end)
	end
end

-- ---- layers: a window on the screen with a sheet behind it, that can be moved and made larger
local Layer={}
Layer.__index=Layer
function Paint.layer(parent,name,z)
	local clip=Instance.new("Frame")
	clip.Name=name clip.BackgroundTransparency=1 clip.BorderSizePixel=0 clip.ClipsDescendants=true clip.ZIndex=z clip.Parent=parent
	local sheet=Instance.new("Frame")
	sheet.Name="Sheet" sheet.BackgroundTransparency=1 sheet.BorderSizePixel=0 sheet.Size=UDim2.fromOffset(1,1) sheet.Parent=clip
	return setmetatable({name=name,clip=clip,sheet=sheet,x=0,y=0,w=0,h=0,left=0,top=0,scale=1,ops={},n=0,pools={},used={},fields={},shown=0},Layer)
end
-- Where the layer stands on the screen, which point of the drawing is in its corner and how large one unit is.
function Layer:Place(x,y,w,h,left,top,scale)
	if self.x~=x or self.y~=y or self.w~=w or self.h~=h then self.x=x self.y=y self.w=w self.h=h self.clip.Position=UDim2.fromOffset(x,y) self.clip.Size=UDim2.fromOffset(w,h) end
	self.scale=scale
	self:Move(left,top)
end
function Layer:Move(left,top)
	self.left=left self.top=top
	local px,py=round(-left*self.scale),round(-top*self.scale)
	if self.px~=px or self.py~=py then self.px=px self.py=py self.sheet.Position=UDim2.fromOffset(px,py) end
end
function Layer:Holds(x,y) return x>=self.x and y>=self.y and x<self.x+self.w and y<self.y+self.h end
function Layer:Point(x,y) return (x-self.x)/self.scale+self.left,(y-self.y)/self.scale+self.top end
function Layer:Clear() self.n=0 end
function Layer:op(kind)
	local n=self.n+1
	self.n=n
	local o=self.ops[n]
	if not o then o={} self.ops[n]=o end
	o.k=kind
	return o
end
function Layer:Box(x,y,w,h,fill,edge,radius,line,shade)
	local o=self:op(1)
	o.x=x o.y=y o.w=w o.h=h o.c=fill o.e=edge o.r=radius o.t=line o.s=shade
end
function Layer:Text(face,text,x,y,size,color)
	if text=="" then return end
	local o=self:op(2)
	o.f=face o.s=text o.x=x o.y=y o.z=size o.c=color
end
-- A line through points and a filled outline. The points may be the same table every time, then they are made larger by k and moved by dx, dy here.
function Layer:Path(points,color,width,k,dx,dy)
	local o=self:op(3)
	o.p=points o.c=color o.t=width o.z=k or 1 o.x=dx or 0 o.y=dy or 0
end
function Layer:Area(points,color,k,dx,dy)
	local o=self:op(4)
	o.p=points o.c=color o.z=k or 1 o.x=dx or 0 o.y=dy or 0
end
function Layer:Entry(name,x,y,w,h,text,size,color,empty,faint,limit,secret,set,enter,face)
	local o=self:op(5)
	o.name=name o.x=x o.y=y o.w=w o.h=h o.s=text o.z=size o.c=color o.e=empty o.q=faint o.t=limit o.r=secret o.set=set o.enter=enter o.f=face
end

local cache=setmetatable({},{__mode="k"})
local function rgb(c) local had=cache[c] if not had then had=Color3.new(c.R,c.G,c.B) cache[c]=had end return had end
local function put(it,name,v) if it[name]~=v then it[name]=v it.i[name]=v end end
local function place(it,x,y,w,h)
	if it.x~=x or it.y~=y then it.x=x it.y=y it.i.Position=UDim2.fromOffset(x,y) end
	if it.w~=w or it.h~=h then it.w=w it.h=h it.i.Size=UDim2.fromOffset(w,h) end
end
local function frame(parent)
	local f=Instance.new("Frame")
	f.BorderSizePixel=0
	f.Parent=parent
	return f
end
local make={
	plain=function(l) return {i=frame(l.sheet)} end,
	round=function(l) local f=frame(l.sheet) local c=Instance.new("UICorner") c.Parent=f return {i=f,corner=c} end,
	edged=function(l)
		local f=frame(l.sheet)
		local c=Instance.new("UICorner") c.Parent=f
		local s=Instance.new("UIStroke") s.ApplyStrokeMode=Enum.ApplyStrokeMode.Border s.Parent=f
		return {i=f,corner=c,stroke=s}
	end,
	shaded=function(l) local f=frame(l.sheet) local c=Instance.new("UICorner") c.Parent=f local g=Instance.new("UIGradient") g.Rotation=90 g.Parent=f return {i=f,corner=c,ramp=g} end,
	text=function(l)
		local t=Instance.new("TextLabel")
		t.BackgroundTransparency=1 t.BorderSizePixel=0 t.TextXAlignment=Enum.TextXAlignment.Left t.TextYAlignment=Enum.TextYAlignment.Center t.TextWrapped=false
		t.Parent=l.sheet
		return {i=t}
	end,
	path=function(l) local p=Instance.new("Path2D") p.Parent=l.sheet return {i=p} end,
	entry=function(l)
		local t=Instance.new("TextBox")
		t.BackgroundTransparency=1 t.BorderSizePixel=0 t.TextXAlignment=Enum.TextXAlignment.Left t.ClearTextOnFocus=false t.TextWrapped=false t.ClipsDescendants=true
		t.Parent=l.sheet
		return {i=t}
	end,
}
function Layer:take(kind,z)
	local pool=self.pools[kind]
	if not pool then pool={} self.pools[kind]=pool end
	local n=(self.used[kind] or 0)+1
	self.used[kind]=n
	local it=pool[n]
	if not it then it=make[kind](self) pool[n]=it end
	if it.ZIndex~=z then it.ZIndex=z it.i.ZIndex=z end
	if not it.on then it.on=true it.i.Visible=true end
	return it
end
-- Rows of an outline that are filled. Neighbouring rows of the same width become one.
local fills={}
local fillCount=0
local keys=setmetatable({},{__mode="k"})
local function rows(points,s)
	local kept=keys[points]
	if kept and kept[1]==s and fills[kept[2]] then return fills[kept[2]],kept[2] end
	local n=#points
	local x0,y0=points[1].X,points[1].Y
	local sum=0
	for i,p in points do sum+=(p.X-x0)*(i%7+1)*1.37+(p.Y-y0)*(i%5+1)*2.11 end
	local key=n..":"..round(sum*64*s)..":"..round(s*4096)
	keys[points]={s,key}
	local had=fills[key]
	if had then return had,key end
	if fillCount>1200 then table.clear(fills) fillCount=0 end
	fillCount+=1
	local low,high=math.huge,-math.huge
	for _,p in points do local y=(p.Y-y0)*s low=min(low,y) high=max(high,y) end
	local step=if high-low>60 then 3 elseif high-low>24 then 2 else 1
	local r,open={},{}
	local y=floor(low)
	while y<high do
		local mid,cuts=y+step/2,{}
		local b=points[n]
		for _,a in points do
			local ay,by=(a.Y-y0)*s,(b.Y-y0)*s
			if (ay>mid)~=(by>mid) then local ax,bx=(a.X-x0)*s,(b.X-x0)*s cuts[#cuts+1]=(bx-ax)*(mid-ay)/(by-ay)+ax end
			b=a
		end
		table.sort(cuts)
		local now={}
		for i=1,#cuts-1,2 do
			local a,e=floor(cuts[i]+.5),floor(cuts[i+1]+.5)
			if e<=a then continue end
			local joined
			for _,q in open do if abs(q[1]-a)<=1 and abs(q[1]+q[3]-e)<=1 and q[2]+q[4]==y then joined=q break end end
			if joined then joined[4]+=step else joined={a,y,e-a,step} r[#r+1]=joined end
			now[#now+1]=joined
		end
		open=now
		y+=step
	end
	fills[key]=r
	return r,key
end
-- A filled outline is a small sheet of its own, so moving or colouring it again costs little.
function Layer:area(o,z)
	local s=self.scale*o.z
	local r,key=rows(o.p,s)
	local shelf=self.areas
	if not shelf then shelf={} self.areas=shelf end
	local spare=shelf[key]
	if not spare then spare={n=0} shelf[key]=spare end
	spare.n+=1
	local it=spare[spare.n]
	if not it then
		local f=frame(self.sheet)
		f.BackgroundTransparency=1 f.Size=UDim2.fromOffset(1,1)
		it={i=f,parts={}}
		for j,q in r do local p=frame(f) p.Position=UDim2.fromOffset(q[1],q[2]) p.Size=UDim2.fromOffset(q[3],q[4]) it.parts[j]=p end
		spare[spare.n]=it
	end
	it.age=self.turn
	if it.ZIndex~=z then it.ZIndex=z it.i.ZIndex=z end
	if not it.on then it.on=true it.i.Visible=true end
	place(it,round(o.p[1].X*s+o.x*self.scale),round(o.p[1].Y*s+o.y*self.scale),1,1)
	if it.c~=o.c then it.c=o.c for _,p in it.parts do p.BackgroundColor3=rgb(o.c) p.BackgroundTransparency=1-o.c.A end end
end
local MOST=48 -- points of one Path2D
function Layer:line(o,z)
	local s,points=self.scale*o.z,o.p
	local dx,dy=o.x*self.scale,o.y*self.scale
	local n=#points
	local from=1
	while from<n do
		local to=min(n,from+MOST)
		local it=self:take("path",z)
		if it.points~=points or it.from~=from or it.s~=s or it.dx~=dx or it.dy~=dy or it.n~=n then
			local sum=to-from
			for j=from,to do local p=points[j] sum=(sum*31+(p.X*s+dx)*7.3+(p.Y*s+dy)*3.1)%1e9 end
			if it.sum~=sum then
				it.sum=sum
				local all=table.create(to-from+1)
				for j=from,to do all[#all+1]=Path2DControlPoint.new(UDim2.fromOffset(points[j].X*s+dx,points[j].Y*s+dy)) end
				it.i:SetControlPoints(all)
			end
			it.points=points it.from=from it.s=s it.dx=dx it.dy=dy it.n=n
		end
		put(it,"Color3",rgb(o.c)) put(it,"Thickness",max(1,o.t*self.scale))
		from=to
	end
end
-- Whether a point of the screen is on a line to type in.
local lines={}
function Paint.over(x,y)
	for box in lines do
		local a,b=box.AbsolutePosition,box.AbsoluteSize
		if box.Visible and x>=a.X and y>=a.Y and x<a.X+b.X and y<a.Y+b.Y then return true end
	end
	return false
end
function Layer:entry(o,z)
	local s=self.scale
	local it=self.fields[o.name]
	if not it then
		it=make.entry(self)
		self.fields[o.name]=it
		local box=it.i
		lines[box]=true
		box:GetPropertyChangedSignal("Text"):Connect(function()
			if it.quiet or not it.op then return end
			local text=box.Text
			local long=utf8.len(text)
			if long and long>it.op.t then text=string.sub(text,1,utf8.offset(text,it.op.t+1)-1) it.quiet=true box.Text=text it.quiet=false end
			it.op.set(text)
			it.s=text
			Paint.asked()
		end)
		box.Focused:Connect(function()
			if it.op and it.op.r=="fixed" then box.SelectionStart=1 box.CursorPosition=#box.Text+1 end
			Paint.typing(o.name)
		end)
		box.FocusLost:Connect(function(enter) Paint.typed(o.name,enter and it.op and it.op.enter) end)
	end
	it.op=o
	it.turn=self.turn
	if it.ZIndex~=z then it.ZIndex=z it.i.ZIndex=z end
	if not it.on then it.on=true it.i.Visible=true end
	place(it,round(o.x*s),round(o.y*s),round(o.w*s),round(o.h*s))
	put(it,"FontFace",faces[o.f or "sans"]) put(it,"TextSize",max(8,floor(o.z*s*ratio[o.f or "sans"]+.35)))
	put(it,"TextColor3",rgb(o.c)) put(it,"PlaceholderText",o.e) put(it,"PlaceholderColor3",rgb(o.q))
	if it.s~=o.s then it.s=o.s it.quiet=true it.i.Text=o.s it.quiet=false end
	-- A text that is only there to be copied.
	put(it,"TextEditable",o.r~="fixed") put(it,"ClearTextOnFocus",false)
end
function Layer:Focus(name) local it=self.fields[name] if it and it.on then if not it.i:IsFocused() then it.i:CaptureFocus() end return true end return false end
-- Puts the list on the screen.
function Layer:Show()
	local s=self.scale
	table.clear(self.used)
	self.turn=(self.turn or 0)+1
	if self.areas then for _,l in self.areas do l.n=0 end end
	for z=1,self.n do
		local o=self.ops[z]
		local k=o.k
		if k==1 then
			-- Edges stand on whole pixels of the screen.
			local c,e=o.c,o.e
			local x,y=round(o.x*s),round(o.y*s)
			local w,h=max(1,round((o.x+o.w)*s)-x),max(1,round((o.y+o.h)*s)-y)
			local r=o.r
			local it
			if o.s then
				it=self:take("shaded",z)
				put(it,"BackgroundColor3",Color3.new(1,1,1))
				if it.top~=o.s then it.top=o.s it.ramp.Color=ColorSequence.new(rgb(o.s[1]),rgb(o.s[2])) end
			elseif e and e~=c and o.t>0 then
				it=self:take("edged",z)
				local t=max(1,round(o.t*s))
				x+=t y+=t w=max(1,w-2*t) h=max(1,h-2*t)
				if it.t~=t then it.t=t it.stroke.Thickness=t end
				if it.e~=e then it.e=e it.stroke.Color=rgb(e) it.stroke.Transparency=1-e.A end
				if r>0 then r=max(0,r-o.t) end
				put(it,"BackgroundColor3",rgb(c))
			elseif r>0 then it=self:take("round",z) put(it,"BackgroundColor3",rgb(c))
			else it=self:take("plain",z) put(it,"BackgroundColor3",rgb(c)) end
			put(it,"BackgroundTransparency",1-(if o.s then 1 else c.A))
			if it.corner then local q=round(r*s*2)/2 if it.r~=q then it.r=q it.corner.CornerRadius=UDim.new(0,q) end end
			place(it,x,y,w,h)
		elseif k==2 then
			local it=self:take("text",z)
			local f=o.f
			local size=max(6,floor(o.z*s*ratio[f]+.35))
			local long=o.z*s*Paint.width(f,o.s)/1000
			-- The line of the letters lies a little below the middle.
			local h=size+4
			place(it,round(o.x*s),round(o.y*s-(if f=="mono" then .3 else .292)*size-h/2),math.ceil(long)+12,h)
			put(it,"Text",o.s) put(it,"FontFace",faces[f]) put(it,"TextSize",size) put(it,"TextColor3",rgb(o.c)) put(it,"TextTransparency",1-o.c.A)
		elseif k==3 then self:line(o,z)
		elseif k==4 then self:area(o,z)
		else self:entry(o,z) end
	end
	for kind,pool in self.pools do
		for j=(self.used[kind] or 0)+1,#pool do local it=pool[j] if not it.on then break end it.on=false it.i.Visible=false end
	end
	if self.areas then
		for key,l in self.areas do
			for j=l.n+1,#l do local it=l[j] if it.on then it.on=false it.i.Visible=false end end
			-- Outlines of an old size are thrown away.
			if l.n==0 and l[1] and self.turn-(l[1].age or 0)>90 then for _,it in ipairs(l) do it.i:Destroy() end self.areas[key]=nil end
		end
	end
	for _,it in self.fields do if it.on and it.turn~=self.turn then it.on=false it.i.Visible=false if it.i:IsFocused() then it.i:ReleaseFocus() end end end
	self.shown=self.n
end
function Paint.asked() end
function Paint.typing(_name) end
function Paint.typed(_name,_enter) end
return Paint
