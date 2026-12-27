--!native
--!optimize 2
-- What the rules expect from .NET: lists, dictionaries, the order of sorting, the same random numbers, texts and rounding.
local R={}
local floor,ceil,abs=math.floor,math.ceil,math.abs

-- Long work may pause. The scheduler sets R.tick before it runs a month and takes it away afterwards.
R.tick=nil

-- ---- numbers
function R.trunc(x) return if x>=0 then floor(x) else ceil(x) end
function R.div(a,b) local x=a/b return if x>=0 then floor(x) else ceil(x) end
-- Halves go to the even neighbour, as Math.Round does.
function R.round(x,digits)
	if digits and digits>0 then local p=10^digits return R.round(x*p)/p end
	local f=floor(x)
	local d=x-f
	if d<.5 then return f elseif d>.5 then return f+1 end
	return if f%2==0 then f else f+1
end
function R.wrap(x) x=x%4294967296 return if x>=2147483648 then x-4294967296 else x end
function R.mul(a,b)
	a=a%4294967296 b=b%4294967296
	local high=floor(a/65536)
	return R.wrap(((high*b)%65536)*65536+(a%65536)*b)
end

-- System.Random with a seed: a subtractive generator that .NET keeps for compatibility.
local Random={}
Random.__index=Random
local BIG=2147483647
function R.random(seed)
	local a=table.create(56,0)
	local j=161803398-(if seed==-2147483648 then BIG else abs(seed))
	a[56]=j
	local k,at=1,0
	for _=1,54 do
		at+=21 if at>=55 then at-=55 end
		a[at+1]=k k=j-k if k<0 then k+=BIG end
		j=a[at+1]
	end
	for _=1,4 do
		for i=1,55 do
			local n=i+30 if n>=55 then n-=55 end
			local v=a[i+1]-a[n+2]
			if v<-2147483648 then v+=4294967296 end
			if v<0 then v+=BIG end
			a[i+1]=v
		end
	end
	return setmetatable({a=a,i=0,j=21},Random)
end
function Random:NextDouble()
	local a,i,j=self.a,self.i+1,self.j+1
	if i>=56 then i=1 end if j>=56 then j=1 end
	local v=a[i+1]-a[j+1]
	if v==BIG then v-=1 end if v<0 then v+=BIG end
	a[i+1]=v self.i=i self.j=j
	return v*(1/BIG)
end

-- ---- equality of records and tuples
local function same(a,b)
	if a==b then return true end
	if type(a)~="table" or type(b)~="table" then return false end
	local kind=getmetatable(a)
	if kind~=getmetatable(b) then return false end
	-- A list inside of a record is equal only to itself, and so is an object that can change.
	if kind and not kind.__order then return false end
	if kind then for _,k in kind.__order do local x,y=a[k],b[k] if x~=y and not (type(x)=="table" and getmetatable(x) and same(x,y)) then return false end end return true end
	for i=1,math.max(#a,#b) do if not same(a[i],b[i]) then return false end end
	return true
end
R.same=same
function R.same_(x) return x end
function R.sameList(a,b) if #a~=#b then return false end for i,v in a do if v~=b[i] then return false end end return true end
function R.find(list,x) for i,v in list do if same(v,x) then return i end end return 0 end

-- The smallest tuple: the first part decides, then the next one.
function R.least(list)
	local best
	for _,x in list do
		if best==nil then best=x continue end
		for i,v in x do if v~=best[i] then if v<best[i] then best=x end break end end
	end
	return best
end

-- ---- lists
function R.tuples(n,make) local t=table.create(n) for i=1,n do t[i]=make() end return t end
function R.take(t,n) return if n<=0 then {} else table.move(t,1,math.min(n,#t),1,{}) end
function R.skip(t,n) return table.move(t,math.max(0,n)+1,#t,1,{}) end
function R.takeLast(t,n) return table.move(t,math.max(1,#t-n+1),#t,1,{}) end
function R.takeWhile(t,f) local r={} for _,x in t do if not f(x) then break end r[#r+1]=x end return r end
function R.concat(a,b) local r=table.move(a,1,#a,1,{}) return table.move(b,1,#b,#r+1,r) end
function R.except(a,b)
	local no,r={},{}
	for _,x in b do no[x]=true end
	for _,x in a do if not no[x] then no[x]=true r[#r+1]=x end end
	return r
end
function R.zip(a,b) local r={} for i=1,math.min(#a,#b) do r[i]={a[i],b[i]} end return r end
function R.slice(t,from,to) return table.move(t,from+1,to or #t,1,{}) end
function R.distinct(t,deep)
	local r={}
	if deep then for _,x in t do if R.find(r,x)==0 then r[#r+1]=x end end return r end
	local had={}
	for _,x in t do if not had[x] then had[x]=true r[#r+1]=x end end
	return r
end
function R.remove(t,x) local i=table.find(t,x) if i then table.remove(t,i) end return i~=nil end
function R.removeAll(t,f)
	local n,all=0,#t
	for i=1,all do local x=t[i] if not f(x) then n+=1 t[n]=x end end
	for i=all,n+1,-1 do t[i]=nil end
	return all-n
end
function R.cut(t,at,count) for _=1,count do table.remove(t,at+1) end end
function R.findIndex(t,from,f) for i=from+1,#t do if f(t[i]) then return i-1 end end return -1 end
-- The key of a group sits in its metatable, so that a walk over the group meets only its items.
local function word(k) if type(k)~="table" or getmetatable(k) then return k end local r={} for i,v in k do r[i]=tostring(v) end return table.concat(r,"\0") end
function R.group(t,f)
	local by,r={},{}
	for _,x in t do
		local k=f(x)
		local w=word(k)
		local g=by[w]
		if not g then g=setmetatable({},{__index={Key=k}}) by[w]=g r[#r+1]=g end
		g[#g+1]=x
	end
	return setmetatable(r,{__index={by=by}})
end
function R.look(groups,k) return groups.by[word(k)] or {} end
-- A stable sort by several keys. Unlike table.sort it may pause between comparisons.
local function key(v) if v==true then return 1 elseif v==false then return 0 end return v end
function R.orderBy(list,...)
	local n=#list
	local how={...}
	local parts=#how/2
	local keys=table.create(parts)
	for p=1,parts do local f=how[2*p-1] local k=table.create(n) for i,x in list do k[i]=key(f(x)) end keys[p]=k end
	local a,b=table.create(n),table.create(n)
	for i=1,n do a[i]=i end
	local function after(x,y) -- does x stand after y
		for p=1,parts do
			local u,v=keys[p][x],keys[p][y]
			if u~=v then
				if u~=u then u=-math.huge end if v~=v then v=-math.huge end
				if u==nil or v==nil then local first=u==nil if how[2*p] then first=not first end return not first end
				if u~=v then if how[2*p] then return u<v else return u>v end end
			end
		end
		return false
	end
	local width=1
	while width<n do
		for lo=1,n,2*width do
			local mid,hi=math.min(lo+width,n+1),math.min(lo+2*width,n+1)
			local i,j=lo,mid
			for at=lo,hi-1 do
				if i<mid and (j>=hi or not after(a[i],a[j])) then b[at]=a[i] i+=1 else b[at]=a[j] j+=1 end
			end
		end
		a,b=b,a width*=2
	end
	local r=table.create(n)
	for i=1,n do r[i]=list[a[i]] end
	return r
end

-- ---- dictionaries keep the order in which their keys came
function R.dict() return {m={},o={}} end
function R.put(d,k,v) if d.m[k]==nil then d.o[#d.o+1]=k end d.m[k]=v end
function R.drop(d,k) if d.m[k]==nil then return false end d.m[k]=nil table.remove(d.o,table.find(d.o,k)) return true end
function R.wipe(d) table.clear(d.m) table.clear(d.o) end
function R.values(d) local r=table.create(#d.o) for i,k in d.o do r[i]=d.m[k] end return r end
function R.sorted(d) local r=table.clone(d.o) table.sort(r) return r end
function R.pairs(d,sort) local r=table.create(#d.o) for i,k in (if sort then R.sorted(d) else d.o) do r[i]={k,d.m[k],Key=k,Value=d.m[k]} end return r end
function R.deep(x)
	if type(x)~="table" then return x end
	local r=table.clone(x)
	for k,v in r do if type(v)=="table" then r[k]=R.deep(v) end end
	return r
end

-- ---- texts
R.len=function(s) return utf8.len(s) or #s end
function R.char(s,i) return utf8.codepoint(s,utf8.offset(s,i+1)) end
function R.chars(s) local r={} for _,c in utf8.codes(s) do r[#r+1]=c end return r end
function R.sub(s,from,to) local a=utf8.offset(s,from+1) or #s+1 return string.sub(s,a,if to then (utf8.offset(s,to+1) or #s+1)-1 else -1) end
function R.lowerChar(c)
	if c>=65 and c<=90 or c>=0x410 and c<=0x42F then return c+32 end
	return if c==0x401 then 0x451 else c
end
function R.isLower(c) return c>=97 and c<=122 or c>=0x430 and c<=0x45F end
function R.lower(s) return (string.gsub(string.lower(s),"\208[\129\144-\175]",function(x) return utf8.char(R.lowerChar(utf8.codepoint(x))) end)) end
function R.trim(s) return string.match(s,"^%s*(.-)%s*$") end
function R.blank(s) return s==nil or string.match(s,"%S")==nil end
function R.white(c) return c==32 or c>=9 and c<=13 or c==160 end
function R.starts(s,x) return string.sub(s,1,#x)==x end
function R.holds(s,x) return string.find(s,x,1,true)~=nil end
function R.split(s,sep) local r={} for _,x in string.split(s,sep) do if x~="" then r[#r+1]=x end end return r end
function R.whole(n) return string.format("%d",n) end
function R.text(v)
	if v==nil then return "" elseif v==true then return "True" elseif v==false then return "False" elseif type(v)~="number" then return v end
	return if v%1==0 and abs(v)<1e15 then string.format("%d",v) else tostring(v)
end
local function fixed(v,digits)
	local p=10^digits
	local n=floor(abs(v)*p*(1+1e-15)+.5)
	local s=string.format("%."..digits.."f",n/p)
	return if v<0 and n>0 then "-"..s else s
end
function R.format(v,f)
	if f=="0" or f=="F0" then return fixed(v,0)
	elseif f=="00" then return string.format("%02d",v)
	elseif f=="P0" then return fixed(v*100,0).." %"
	elseif f=="0.#" or f=="0.##" then
		-- Only prices and sizes are written with decimals, always the Russian way.
		local s=fixed(v,#f-2)
		return (string.gsub(string.gsub(string.gsub(s,"0+$",""),"%.$",""),"%.",","))
	end
	error("Unknown format "..f)
end

-- Builds the rules: every class gets its table, then the files fill them, then the values are computed.
function R.build(index,load)
	local D={}
	for _,name in index.Classes do D[name]={} end
	for _,file in index.Files do load(file)(D,R) end
	load("Values")(D,R)
	return D
end
return R
