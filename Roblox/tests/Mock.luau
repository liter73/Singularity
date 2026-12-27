--!nocheck
-- A small imitation of Roblox for tests outside of Studio: objects with properties and events, a scheduler with its own clock and the services
-- that the game uses. It knows only what the game needs and complains about everything else.
local M={}
local real=require
M.now=0
M.writes=0
M.errors={}

-- ---- events and time
local Signal={}
Signal.__index=Signal
local function signal() return setmetatable({list={}},Signal) end
M.signal=signal
function Signal:Connect(f) local c={f=f,Connected=true} c.Disconnect=function() c.Connected=false local at=table.find(self.list,c) if at then table.remove(self.list,at) end end self.list[#self.list+1]=c return c end
function Signal:Once(f) local c c=self:Connect(function(...) c.Disconnect() f(...) end) return c end
function Signal:Fire(...) for _,c in table.clone(self.list) do M.spawn(c.f,...) end end
function Signal:Wait() local co=coroutine.running() self:Once(function(...) M.resume(co,...) end) return coroutine.yield() end
local queue={}
function M.resume(co,...)
	local good,why=coroutine.resume(co,...)
	if not good then local text=tostring(why).."\n"..debug.traceback(co) M.errors[#M.errors+1]=text print("ERROR "..text) end
end
function M.spawn(f,...) local co=if type(f)=="thread" then f else coroutine.create(f) M.resume(co,...) return co end
local function delay(s,f,...) queue[#queue+1]={at=M.now+(s or 0),f=f,args=table.pack(...)} return queue[#queue] end
local task_={
	spawn=M.spawn,delay=delay,defer=function(f,...) return delay(0,f,...) end,
	wait=function(s) local co,from=coroutine.running(),M.now delay(math.max(s or 0,1/60),function() M.resume(co,M.now-from) end) return coroutine.yield() end,
	cancel=function(x) for i,q in queue do if q==x then table.remove(queue,i) return end end end,
	synchronize=function() end,desynchronize=function() end,
}
-- The clock of the scripts: the time of the imitation and the real time that this frame has already taken.
local clock=os.clock
local started=clock()
M.time=1766800000
M.os=setmetatable({clock=function() return M.now+(clock()-started) end,time=function() return math.floor(M.time+M.now) end},{__index=os})
-- Runs everything that is due. Every step is one frame.
function M.run(seconds,frame)
	local till=M.now+seconds
	while M.now<till-1e-9 do
		M.now+=math.max(1/60,clock()-started)
		started=clock()
		local due={}
		for i=#queue,1,-1 do if queue[i].at<=M.now+1e-9 then table.insert(due,1,table.remove(queue,i)) end end
		table.sort(due,function(a,b) return a.at<b.at end)
		for _,q in due do M.spawn(q.f,table.unpack(q.args,1,q.args.n)) end
		if frame then frame(1/60) end
		if M.heart then M.heart:Fire(1/60) M.render:Fire(1/60) end
	end
end

-- ---- values
local function kind(name,make) return make end
local V2={} V2.__index=V2 V2.__eq=function(a,b) return a.X==b.X and a.Y==b.Y end
V2.__sub=function(a,b) return setmetatable({X=a.X-b.X,Y=a.Y-b.Y},V2) end V2.__add=function(a,b) return setmetatable({X=a.X+b.X,Y=a.Y+b.Y},V2) end
local Vector2={new=function(x,y) return setmetatable({X=x or 0,Y=y or 0},V2) end}
Vector2.zero=Vector2.new(0,0)
local UDim={new=function(s,o) return {Scale=s,Offset=o} end}
local UDim2={new=function(a,b,c,d) return {X={Scale=a,Offset=b},Y={Scale=c,Offset=d}} end,fromOffset=function(x,y) return {X={Scale=0,Offset=x},Y={Scale=0,Offset=y}} end,fromScale=function(x,y) return {X={Scale=x,Offset=0},Y={Scale=y,Offset=0}} end}
local Color3={new=function(r,g,b) return {R=r or 0,G=g or 0,B=b or 0} end,fromRGB=function(r,g,b) return {R=r/255,G=g/255,B=b/255} end}
local ColorSequence={new=function(a,b) return {a=a,b=b or a} end}
local Font={new=function(family,weight) return {Family=family,Weight=weight} end}
local Path2DControlPoint={new=function(at,l,r) return {Position=at,LeftTangent=l,RightTangent=r} end}
local enums={}
local Enum=setmetatable({},{__index=function(_,group)
	local g=setmetatable({},{__index=function(t,name) local v={Name=name,EnumType=group} rawset(t,name,v) return v end})
	enums[group]=g
	return g
end})
Enum=setmetatable({},{__index=function(t,group) local g=setmetatable({},{__index=function(q,name) local v={Name=name,Type=group} rawset(q,name,v) return v end}) rawset(t,group,g) return g end})

-- ---- objects
local known={}
for class,list in real("./Properties") do known[class]={} for name in string.gmatch(list,"%w+") do known[class][name]=true end end
local Object={}
local methods={}
local function new(class)
	return setmetatable({_methods=false,news=false,hears=false,kicked=false,_class=class,_p={Name=class,Visible=true},_kids={},_events={},_attributes={}},Object)
end
M.new=new
local signals={TextBoxFocused=1,TextBoxFocusReleased=1,InputBegan=1,InputChanged=1,InputEnded=1,Focused=1,FocusLost=1,ChildAdded=1,PlayerAdded=1,PlayerRemoving=1,OnServerEvent=1,OnClientEvent=1,Heartbeat=1,RenderStepped=1,Changed=1,
	PromptGamePassPurchaseFinished=1,PromptProductPurchaseFinished=1,MessageReceived=1,Ended=1,TouchPinch=1,LastInputTypeChanged=1,WindowFocusReleased=1,WindowFocused=1,TeleportInitFailed=1,CharacterAdded=1}
function Object.__index(t,k)
	local v=rawget(t,"_p")[k]
	if v~=nil then return v end
	local own=rawget(t,"_methods")
	if own and own[k] then return own[k] end
	if methods[k] then return methods[k] end
	if signals[k] then local e=t._events[k] if not e then e=signal() t._events[k]=e end return e end
	if rawget(t,"_class")=="TextBox" and (k=="AbsoluteSize" or k=="AbsolutePosition") then
		local d=t._p[if k=="AbsoluteSize" then "Size" else "Position"]
		return if d then M.Vector2.new(d.X.Offset,d.Y.Offset) else M.Vector2.new(0,0)
	end
	if k=="AbsoluteSize" then return M.screen elseif k=="AbsolutePosition" then return M.corner end
	for _,c in t._kids do if c._p.Name==k then return c end end
	return nil
end
function Object.__newindex(t,k,v)
	M.writes+=1
	if k=="Parent" then
		local old=t._p.Parent
		if old then local at=table.find(old._kids,t) if at then table.remove(old._kids,at) end end
		t._p.Parent=v
		if v then v._kids[#v._kids+1]=t if v._events.ChildAdded then v._events.ChildAdded:Fire(t) end end
		return
	end
	local list=known[rawget(t,"_class")]
	if list and not list[k] then error("There is no "..tostring(k).." in "..t._class,2) end
	t._p[k]=v
	local e=t._events["=" ..k]
	if e then e:Fire() end
end
function methods:GetPropertyChangedSignal(k) local e=self._events["="..k] if not e then e=signal() self._events["="..k]=e end return e end
function methods:Destroy() self.Parent=nil end
function methods:FindFirstChild(name) for _,c in self._kids do if c._p.Name==name then return c end end return nil end
function methods:WaitForChild(name) local c=self:FindFirstChild(name) while not c do task_.wait(.05) c=self:FindFirstChild(name) end return c end
function methods:GetChildren() return table.clone(self._kids) end
function methods:IsA(c) return self._class==c end
function methods:SetAttribute(k,v) self._attributes[k]=v end
function methods:GetAttribute(k) return self._attributes[k] end
function methods:SetControlPoints(p) M.writes+=1 self._p.Points=p end
function methods:CaptureFocus() if M.focused and M.focused~=self then M.focused:ReleaseFocus() end M.focused=self self.Focused:Fire() end
function methods:ReleaseFocus(enter) if M.focused==self then M.focused=nil self.FocusLost:Fire(enter==true) end end
function methods:GetFocusedTextBox() return M.focused end
function methods:IsFocused() return M.focused==self end
function methods:Play() M.played=M.played or {} M.played[#M.played+1]=self._p.Name end
function methods:Stop() end
local Instance={new=function(class,parent) local x=new(class) if parent then x.Parent=parent end return x end}

-- ---- services
local game=new("DataModel")
local services={}
M.services=services
function methods:GetService(name) local s=services[name] if not s then s=new(name) s._p.Name=name services[name]=s end return s end
M.game=game
function M.service(name,with) local s=game:GetService(name) for k,v in with or {} do s._p[k]=v end return s end
M.service("TextService",{GetTextBoundsAsync=function() error("no letters here") end})
local run=M.service("RunService",{IsStudio=function() return false end,IsServer=function() return true end,IsClient=function() return true end})
M.heart=run.Heartbeat M.render=run.RenderStepped

-- ---- modules: every one is loaded once by the path that its object remembers
local loaded={}
function M.module(parent,name,path) local x=new("ModuleScript") x._p.Name=name x._path=path x.Parent=parent return x end
function M.require(x)
	if type(x)=="string" then return real(x) end
	assert(x and x._path,"Not a module")
	if not loaded[x] then loaded[x]=real(x._path) end
	return loaded[x]
end
-- Another module in the place of the real one.
function M.replace(x,v) loaded[x]=v end
M.scripts={}
M.screen=Vector2.new(1600,900) M.corner=Vector2.new(0,0)
function M.all(path)
	return game,M.scripts[path],Instance,Enum,Vector2,UDim,UDim2,Color3,ColorSequence,Font,Path2DControlPoint,task_,M.require,M.warn,M.workspace,M.os
end
function M.warn(...) print("WARN",...) M.errors[#M.errors+1]=tostring((...)) end
M.workspace=new("Workspace") M.workspace._p.CurrentCamera=new("Camera")
M.task=task_ M.Enum=Enum M.Instance=Instance M.Vector2=Vector2
return M
