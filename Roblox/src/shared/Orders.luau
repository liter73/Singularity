--!nocheck
-- A command of a player as data. The client packs it, the server unpacks it and believes nothing: every value has to be of the kind that the rule expects,
-- and everything that already exists in the world is found there by its name or its place.
return function(D,S,R)
local Orders={}
local LONG,TEXT=128,400

local function whole(v) return type(v)=="number" and v%1==0 and math.abs(v)<9e15 end
-- Plain values: numbers, texts, lists of them and small classes such as a design or the terms of a deal.
local function plain(v,t,deep)
	if type(t)=="string" then
		if t=="b" then return type(v)=="boolean"
		elseif t=="i" then return whole(v)
		elseif t=="d" then return type(v)=="number" and v==v and math.abs(v)<1e300
		elseif t=="s" then return v==nil or type(v)=="string" and #v<=TEXT and utf8.len(v)~=nil end
		if type(v)~="table" or S[t]==nil or deep>4 then return false end
		for _,f in S[t] do
			local x=v[f[1]]
			if x==nil and type(f[2])~="string" and f[2][1]=="[" then continue end
			if not plain(x,f[2],deep+1) then return false end
		end
		return true
	end
	if t[1]=="?" then return v==nil or plain(v,t[2],deep) end
	if t[1]~="[" or type(v)~="table" or #v>LONG then return false end
	local n=0
	for _ in v do n+=1 end
	if n~=#v then return false end
	for _,x in v do if x==nil or not plain(x,t[2],deep+1) then return false end end
	return true
end
-- The same value made anew: only known fields, with the class it belongs to.
local function build(v,t)
	if type(t)=="string" then
		if S[t]==nil or v==nil then return v end
		local r={}
		for _,f in S[t] do r[f[1]]=build(v[f[1]],f[2]) end
		return setmetatable(r,D[t])
	end
	if v==nil then return nil end
	if t[1]=="?" then return build(v,t[2]) end
	local r=table.create(#v)
	for i,x in v do r[i]=build(x,t[2]) end
	return r
end
local function find(w,e)
	if type(e)~="table" or type(e[1])~="string" or type(e[2])~="string" then return nil end
	for _,x in w:Library() do if x.Author==e[1] and x.Model.Name==e[2] then return x end end
	return nil
end
local function named(list,name) for _,m in list do if m.Name==name then return m end end return nil end

local special={
	Studio={pack=function(w,s,near,y) return table.find(w.Studios,y)-1 end,open=function(w,s,near,v) return if whole(v) then w.Studios[v+1] else nil end},
	State={pack=function(_,_,_,y) return y.Code end,open=function(_,_,_,v) for _,x in D.States.All do if x.Code==v then return x end end return nil end},
	Site={pack=function(w,s,near,y) return (table.find(s.Sites,y) or 0)-1 end,open=function(w,s,near,v) return if whole(v) then s.Sites[v+1] else nil end},
	Project={pack=function(w,s,near,y) return if rawequal(y,s.Side) then 1 else 0 end,open=function(w,s,near,v) if v==1 then return s.Side elseif v==0 then return s.Project end return nil end},
	World_Shared={pack=function(_,_,_,y) return {y.Author,y.Model.Name} end,open=function(w,_,_,v) return find(w,v) end},
	Model={
		pack=function(w,s,near,y)
			if table.find(near.Models,y) or near==s and s.Project and s.Project.Name==y.Name then return y.Name end
			for _,l in w:Library() do if rawequal(l.Model,y) then return {l.Author,y.Name} end end
			return y.Name
		end,
		open=function(w,s,near,v)
			if type(v)=="table" then local x=find(w,v) return x and x.Model end
			if type(v)~="string" then return nil end
			return named(near.Models,v) or (if near==s and s.Project and s.Project.Name==v then w:Draft(s,s.Project) else nil)
		end},
}
-- A value of a class that came over the wire, or nothing if something in it is wrong.
function Orders.Read(v,class) return if v~=nil and plain(v,class,0) then build(v,class) else nil end
function Orders.Known(name) return type(name)=="string" and S.Orders[name]~=nil end
-- What goes over the wire: every value in a box, so that a missing one stays in its place.
function Orders.Pack(w,name,...)
	local how=S.Orders[name]
	if not how then error("Not a command: "..tostring(name)) end
	local args={...}
	local s=args[1]
	local near,with=s,{}
	for i=2,#how do
		local v,t=args[i],how[i][1]
		if t=="Studio" and v then near=v end
		local k=if type(t)=="string" then special[t] else nil
		with[i-1]=if v==nil then {} elseif k then {v=k.pack(w,s,near,v)} else {v=R.bare(v)}
	end
	return with
end
-- Carries out the command of a studio. Gives nothing back but whether something has changed.
function Orders.Run(w,seat,name,with)
	if not Orders.Known(name) or type(with)~="table" or not whole(seat) then return false end
	local s,how=w.Studios[seat+1],S.Orders[name]
	if not s or #with~=#how-1 then return false end
	local args={s}
	local near=s
	for i=2,#how do
		local box,t,free=with[i-1],how[i][1],how[i][2]
		if type(box)~="table" then return false end
		local v=box.v
		if v==nil then if not free then return false end args[i]=nil continue end
		local k=if type(t)=="string" then special[t] else nil
		if k then
			local good,x=pcall(k.open,w,s,near,v)
			if not good or x==nil then return false end
			if t=="Studio" then near=x end
			args[i]=x
		else
			if not plain(v,t,0) then return false end
			if t=="Design" then
				if #v.Set~=#D.Knobs.All then return false end
				for j,x in v.Set do if x<0 or x>=#D.Knobs.All[j].Levels then return false end end
			end
			args[i]=build(v,t)
		end
	end
	return w[how[1][1]](w,table.unpack(args,1,#how))==true
end
return Orders
end
