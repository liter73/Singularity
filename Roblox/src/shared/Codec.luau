--!native
--!optimize 2
-- The world as bytes. The server keeps one mirror of every world: from it come saves, the whole state for somebody who enters
-- and small changes after every month and every command. The client puts them into objects that stay the same, so the screens may point at them.
-- The kinds of all fields come from Rules/Shape, which the translator writes from the C# classes.
local Codec={}
local VERSION=1

-- ---- bytes
local Out={}
Out.__index=Out
local function out() return setmetatable({b=buffer.create(4096),n=0,size=4096,words={},count=0},Out) end
function Out:room(n)
	if self.n+n<=self.size then return end
	local size=self.size
	while self.n+n>size do size*=2 end
	local b=buffer.create(size)
	buffer.copy(b,0,self.b,0,self.n)
	self.b=b self.size=size
end
function Out:byte(v) self:room(1) buffer.writeu8(self.b,self.n,v) self.n+=1 end
function Out:count_(v)
	self:room(9)
	local b,n=self.b,self.n
	while v>=128 do buffer.writeu8(b,n,v%128+128) v=v//128 n+=1 end
	buffer.writeu8(b,n,v)
	self.n=n+1
end
-- Whole numbers are short, all the others take eight bytes.
function Out:number(v)
	if v%1==0 and v>-9e15 and v<9e15 and (v~=0 or 1/v>0) then
		if v>=0 and v<120 then self:byte(v) elseif v>=0 then self:byte(253) self:count_(v) else self:byte(254) self:count_(-v) end
	else
		self:room(9)
		buffer.writeu8(self.b,self.n,255)
		buffer.writef64(self.b,self.n+1,v)
		self.n+=9
	end
end
function Out:word(s)
	local at=self.words[s]
	if at then self:count_(at) return end
	self.count+=1
	self.words[s]=self.count
	self:count_(0) self:count_(#s)
	self:room(#s)
	buffer.writestring(self.b,self.n,s)
	self.n+=#s
end
function Out:done() local b=buffer.create(self.n) buffer.copy(b,0,self.b,0,self.n) return b end

local In={}
In.__index=In
local function into(b) return setmetatable({b=b,n=0,words={}},In) end
function In:byte() local v=buffer.readu8(self.b,self.n) self.n+=1 return v end
function In:count_()
	local b,n=self.b,self.n
	local v,k=0,1
	while true do
		local x=buffer.readu8(b,n)
		n+=1
		if x<128 then v+=x*k break end
		v+=(x-128)*k k*=128
	end
	self.n=n
	return v
end
function In:number()
	local t=self:byte()
	if t<120 then return t elseif t==253 then return self:count_() elseif t==254 then return -self:count_() end
	local v=buffer.readf64(self.b,self.n)
	self.n+=8
	return v
end
function In:word()
	local at=self:count_()
	if at>0 then return self.words[at] end
	local n=self:count_()
	local s=buffer.readstring(self.b,self.n,n)
	self.n+=n
	self.words[#self.words+1]=s
	return s
end

-- ---- kinds: how a value is written, read, compared and remembered. An object is remembered by itself and written by its number.
-- write(o,v,m), read(i,m), same(v,old), copy(v), kids(v,visit)
local function same(a,b) return a==b or a~=a and b~=b end
local function keep(v) return v end
local function kinds()
	local made={}
	local kind
	local plain={
		b={write=function(o,v) o:byte(if v then 1 else 0) end,read=function(i) return i:byte()==1 end},
		i={write=function(o,v) o:number(v) end,read=function(i) return i:number() end},
		d={write=function(o,v) o:number(v) end,read=function(i) return i:number() end},
		s={write=function(o,v) if v==nil then o:byte(0) else o:byte(1) o:word(v) end end,read=function(i) if i:byte()==0 then return nil end return i:word() end},
	}
	for _,k in plain do k.same=same k.copy=keep end
	local function list(t)
		local e=kind(t)
		local flat=e.same==same
		local k={list=true,item=e}
		function k.write(o,v,m) if v==nil then o:count_(0) return end o:count_(#v+1) for _,x in v do e.write(o,x,m) end end
		function k.read(i,m) local n=i:count_() if n==0 then return nil end local r=table.create(n-1) for j=1,n-1 do r[j]=e.read(i,m) end return r end
		function k.same(v,old)
			if v==nil or old==nil then return v==old end
			if #v~=#old then return false end
			if flat then for j,x in v do if x~=old[j] and x==x then return false end end else for j,x in v do if not e.same(x,old[j]) then return false end end end
			return true
		end
		function k.copy(v) if v==nil then return nil end if flat then return table.clone(v) end local r=table.create(#v) for j,x in v do r[j]=e.copy(x) end return r end
		-- How many items of the old list still stand at the beginning of the new one.
		function k.grown(v,old)
			if v==nil or old==nil or #v<=#old or #old==0 then return false end
			for j,x in old do if not e.same(v[j],x) then return false end end
			return true
		end
		if e.kids then function k.kids(v,visit) if v then for _,x in v do e.kids(x,visit) end end end end
		return k
	end
	local function dictionary(tk,tv)
		local key,e=kind(tk),kind(tv)
		local k={dict=true,key=key,item=e}
		function k.write(o,v,m) if v==nil then o:count_(0) return end o:count_(#v.o+1) for _,x in v.o do key.write(o,x) e.write(o,v.m[x],m) end end
		function k.read(i,m)
			local n=i:count_()
			if n==0 then return nil end
			local r={m={},o=table.create(n-1)}
			for j=1,n-1 do local x=key.read(i) r.o[j]=x r.m[x]=e.read(i,m) end
			return r
		end
		function k.same(v,old)
			if v==nil or old==nil then return v==old end
			if #v.o~=#old.o then return false end
			for j,x in v.o do if old.o[j]~=x or not e.same(v.m[x],old.m[x]) then return false end end
			return true
		end
		function k.copy(v) if v==nil then return nil end local r={m={},o=table.clone(v.o)} for _,x in v.o do r.m[x]=e.copy(v.m[x]) end return r end
		-- The old keys stand first and in the same order.
		function k.grown(v,old)
			if v==nil or old==nil or #v.o<#old.o or #old.o==0 then return false end
			for j,x in old.o do if v.o[j]~=x then return false end end
			return true
		end
		if e.kids then function k.kids(v,visit) if v then for _,x in v.o do e.kids(v.m[x],visit) end end end end
		return k
	end
	local function tuple(types)
		local all={}
		for j,t in types do all[j]=kind(t) end
		local k={}
		function k.write(o,v,m) for j,e in all do e.write(o,v[j],m) end end
		function k.read(i,m) local r=table.create(#all) for j,e in all do r[j]=e.read(i,m) end return r end
		function k.same(v,old) for j,e in all do if not e.same(v[j],old[j]) then return false end end return true end
		function k.copy(v) return table.clone(v) end
		return k
	end
	local function maybe(t)
		local e=kind(t)
		return {write=function(o,v,m) if v==nil then o:byte(0) else o:byte(1) e.write(o,v,m) end end,read=function(i,m) if i:byte()==0 then return nil end return e.read(i,m) end,same=same,copy=keep}
	end
	function kind(t)
		if type(t)=="string" then
			if plain[t] then return plain[t] end
			if not made[t] then
				made[t]={class=t,same=rawequal,copy=keep,
					write=function(o,v,m) o:count_(if v==nil then 0 else m.id(v,t)) end,
					read=function(i,m) local id=i:count_() if id==0 then return nil end return m.object(id,t) end,
					kids=function(v,visit) if v~=nil then visit(v,t) end end}
			end
			return made[t]
		end
		local head=t[1]
		if head=="[" then return list(t[2]) elseif head=="{" or head=="<" then return dictionary(t[2],t[3]) elseif head=="?" then return maybe(t[2]) end
		return tuple({table.unpack(t,2)})
	end
	return kind
end
-- All classes that the world is made of, in one order for both sides.
local function classes(shape)
	local kind,all,order=kinds(),{},{}
	local function add(name)
		if all[name] then return end
		local fields={}
		all[name]=fields
		order[#order+1]=name
		fields.index=#order fields.name=name
		local function look(t) if type(t)=="string" then if shape[t] then add(t) end else for j=2,#t do look(t[j]) end end end
		for j,f in shape[name] do fields[j]={name=f[1],kind=kind(f[2]),type=f[2]} look(f[2]) end
	end
	add("World")
	return all,order
end

-- ---- the mirror of a world on the server
local Mirror={}
Mirror.__index=Mirror
function Codec.mirror(world,shape,R)
	local all,order=classes(shape)
	local self=setmetatable({world=world,all=all,order=order,shape=shape,R=R,ids={},last=0,old={},seen={},turn=0},Mirror)
	return self
end
function Mirror:number(x) local id=self.ids[x] if not id then self.last+=1 id=self.last self.ids[x]=id end return id end
-- Goes through the world. Whole: writes everything. Otherwise only what differs from the last time.
function Mirror:run(whole,remember)
	local o,R=out(),self.R
	local all,old,seen=self.all,self.old,self.seen
	self.turn+=1
	local turn=self.turn
	local m={id=function(x) return self:number(x) end}
	local queue,names={self.world},{"World"}
	seen[self.world]=turn
	local function visit(x,class) if seen[x]~=turn then seen[x]=turn queue[#queue+1]=x names[#names+1]=class end end
	o:byte(VERSION) o:byte(if whole then 1 else 0)
	local at=1
	while queue[at] do
		local x,fields=queue[at],all[names[at]]
		at+=1
		if at%64==0 and R.tick then R.tick() end
		local had=old[x]
		if whole or not had then
			-- New here: its number, its class and all fields.
			o:count_(self:number(x)*2) o:byte(fields.index)
			local copy=if remember and not had then {} else had
			for j,f in fields do
				if type(j)~="number" then continue end
				local v=x[f.name]
				f.kind.write(o,v,m)
				if remember then copy[j]=f.kind.copy(v) end
			end
			if remember then old[x]=copy end
		else
			local begun=false
			for j,f in ipairs(fields) do
				local v,k=x[f.name],f.kind
				if k.same(v,had[j]) then continue end
				if not begun then begun=true o:count_(self:number(x)*2+1) o:byte(fields.index) end
				o:byte(j)
				if k.grown and k.grown(v,had[j]) then
					if k.list then
						o:byte(1) o:count_(#v-#had[j])
						for i=#had[j]+1,#v do k.item.write(o,v[i],m) end
					else
						-- Only the keys whose values have changed, and only the tail of a list that has grown.
						o:byte(2)
						local e,was=k.item,had[j]
						for i,key in v.o do
							local now,before=v.m[key],was.m[key]
							if i<=#was.o and e.same(now,before) then continue end
							o:count_(i)
							if i>#was.o then k.key.write(o,key) end
							if i<=#was.o and e.grown and e.grown(now,before) then o:byte(1) o:count_(#now-#before) for q=#before+1,#now do e.item.write(o,now[q],m) end
							else o:byte(0) e.write(o,now,m) end
						end
						o:count_(0)
					end
				else o:byte(0) k.write(o,v,m) end
				had[j]=k.copy(v)
			end
			if begun then o:byte(0) end
		end
		for _,f in ipairs(fields) do if f.kind.kids then f.kind.kids(x[f.name],visit) end end
	end
	o:count_(0)
	if remember then
		-- What nobody points at any more.
		local gone={}
		for x in old do if seen[x]~=turn then gone[#gone+1]=x end end
		o:count_(#gone)
		for _,x in gone do o:count_(self.ids[x]) old[x]=nil seen[x]=nil self.ids[x]=nil end
	else o:count_(0) end
	return o:done()
end
-- The first whole state and everything that has changed since the last call.
function Mirror:Begin() return self:run(true,true) end
function Mirror:Changes() return self:run(false,true) end
-- The whole state as the others already have it.
function Mirror:Whole() return self:run(true,false) end

-- ---- the other side
local Reader={}
Reader.__index=Reader
function Codec.reader(D,shape)
	local all,order=classes(shape)
	return setmetatable({D=D,all=all,order=order,objects={},world=nil},Reader)
end
local function fresh(D,w) local n=D.World.new() w.kitted=n.kitted w.kits=n.kits w.freed=n.freed w.frees=nil end
function Reader:Apply(b)
	local i=into(b)
	if i:byte()~=VERSION then error("Another version of the world") end
	local D,all,order,objects=self.D,self.all,self.order,self.objects
	if i:byte()==1 then objects={} self.objects=objects end
	local m={}
	function m.object(id,class)
		local x=objects[id]
		if not x then x=setmetatable({},D[class]) objects[id]=x end
		return x
	end
	while true do
		local head=i:count_()
		if head==0 then break end
		local fields=all[order[i:byte()]]
		local x=m.object(head//2,fields.name)
		if head%2==0 then
			for _,f in ipairs(fields) do local v=f.kind.read(i,m) if f.name then x[f.name]=v end end
		else
			while true do
				local j=i:byte()
				if j==0 then break end
				local f=fields[j]
				local k,how=f.kind,i:byte()
				if how==0 then x[f.name]=k.read(i,m)
				elseif how==1 then local list=x[f.name] for _=1,i:count_() do list[#list+1]=k.item.read(i,m) end
				else
					local d=x[f.name]
					while true do
						local at=i:count_()
						if at==0 then break end
						local key=d.o[at]
						if key==nil then key=k.key.read(i) d.o[at]=key end
						if i:byte()==1 then local list=d.m[key] for _=1,i:count_() do list[#list+1]=k.item.item.read(i,m) end
						else d.m[key]=k.item.read(i,m) end
					end
				end
			end
			if x.craft then x.craft=nil end
		end
	end
	for _=1,i:count_() do objects[i:count_()]=nil end
	local w=m.object(1,"World")
	fresh(D,w)
	w.Seat=w.Seat or 0
	w:Watch()
	self.world=w
	return w
end

-- ---- saves: the state together with the kinds of its fields, so that a later version of the game still finds its way
local function tell(o,t) if type(t)=="string" then o:byte(1) o:word(t) else o:byte(2) o:count_(#t) for _,x in t do tell(o,x) end end end
local function hear(i) if i:byte()==1 then return i:word() end local r={} for j=1,i:count_() do r[j]=hear(i) end return r end
function Codec.pack(mirror,known)
	local o=out()
	o:byte(VERSION) o:number(mirror.world.Edition) o:count_(#mirror.order)
	for _,name in mirror.order do o:word(name) tell(o,mirror.shape[name]) end
	local body=if known then mirror:Whole() else mirror:Begin()
	o:count_(buffer.len(body)) o:room(buffer.len(body))
	buffer.copy(o.b,o.n,body)
	o.n+=buffer.len(body)
	return o:done()
end
-- The world of a save, or nothing if the rules have changed too much.
function Codec.unpack(b,D,shape,edition)
	local good,w=pcall(function()
		local i=into(b)
		if i:byte()~=VERSION or i:number()~=edition then return nil end
		local old={}
		for _=1,i:count_() do local name=i:word() old[name]=hear(i) end
		local size=i:count_()
		local body=buffer.create(size)
		buffer.copy(body,0,i.b,i.n,size)
		-- Fields that no longer exist are read and forgotten.
		local r=Codec.reader(D,old)
		for name,fields in r.all do
			local now={}
			for _,f in shape[name] or {} do now[f[1]]=true end
			for _,f in ipairs(fields) do if not now[f.name] then f.name=nil end end
		end
		local w=r:Apply(body)
		-- Fields that did not exist then begin as in a new object.
		for _,x in r.objects do
			local class=getmetatable(x)
			for name,fields in r.all do
				if D[name]~=class then continue end
				local had={}
				for _,f in old[name] do had[f[1]]=true end
				for _,f in shape[name] or {} do if not had[f[1]] and x[f[1]]==nil and pcall(class.new) then x[f[1]]=class.new()[f[1]] end end
			end
		end
		return w
	end)
	return if good then w else nil
end
Codec.out=out
Codec.into=into
return Codec
