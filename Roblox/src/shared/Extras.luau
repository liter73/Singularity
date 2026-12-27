--!nocheck
--!optimize 2
-- Two kinds of text that players of both editions send each other: the code of a world and the line about a finished campaign.
-- They have to be the same signs as on a computer (Domain/Codes.cs), so the arithmetic of whole numbers of 64 bits is repeated here.
return function(D,R)
local Codes,Key,Epilogue={},{},D.Epilogue
D.Codes=Codes D.Codes_Key=Key
Key.__index=Key
function Key.new(Mode,Purse,Seed) return setmetatable({Mode=Mode,Purse=Purse,Seed=Seed},Key) end
local Signs="23456789ABCDEFGHJKLMNPQRSTUVWXYZ"
local BODY=2^30
local MIX=0x2545F491%BODY
local EDITION=1
Codes.Seeds=2^20

local function times(a,b) -- the last 30 bits
	local high=a//32768
	return ((high*b%32768)*32768+(a%32768)*b)%BODY
end
local function fold(x) return bit32.bxor(x,x//32768) end
local function stir(x) return fold(times(x,MIX)) end
local back=MIX
for _=1,5 do back=times(back,(2-times(MIX,back))%BODY) end
local function settle(x) return times(fold(x),back) end
local K={0x7C15,0x7F4A,0x79B9,0x9E37}
local function check(x) -- the first 10 bits of a product of 64
	local a,b=x%65536,x//65536
	local carry,part=0,0
	for i=1,4 do
		local sum=carry+a*K[i]+(if i>1 then b*K[i-1] else 0)
		part=sum%65536
		carry=sum//65536
	end
	return part//64
end
function Codes.Write(key)
	if key==nil or key.Seed<0 or key.Seed>=Codes.Seeds or key.Purse<0 or key.Purse>7 then return "" end
	local body=stir(EDITION*2^26+key.Mode*2^23+key.Purse*2^20+key.Seed)
	local all=body*1024+check(body)
	local r={}
	for i=0,7 do local at=all//2^(35-5*i)%32 r[#r+1]=(if i==4 then "-" else "")..string.sub(Signs,at+1,at+1) end
	return table.concat(r)
end
function Codes.Of(w) return if w.Match~=nil then "" else Codes.Write(Key.new(w.Mode,w.Purse,w.Seed)) end
local same={["А"]="A",["В"]="B",["С"]="C",["Е"]="E",["Н"]="H",["К"]="K",["М"]="M",["Р"]="P",["Т"]="T",["Х"]="X",["У"]="Y"}
local function clean(text)
	local r={}
	if utf8.len(text or "")==nil then return r end
	for _,c in utf8.codes(R.upper(text or "")) do
		local s=utf8.char(c)
		if not R.white(c) and s~="-" and s~="–" and s~="—" then r[#r+1]=same[s] or s end
	end
	return r
end
local function parse(text)
	local s=clean(text)
	local all=0
	for _,c in s do
		local at=if #c==1 then string.find(Signs,c,1,true) else nil
		if not at then all=nil break end
		all=(all*32+at-1)%2^40
	end
	if #s~=8 or not all then return nil,"Код мира состоит из 8 букв и цифр, в нём нет нуля, единицы, O и I" end
	local body=all//1024
	if check(body)~=all%1024 then return nil,"В коде опечатка" end
	local x=settle(body)
	local mode,purse,seed=x//2^23%8,x//2^20%8,x%Codes.Seeds
	if x//2^26~=EDITION or mode>=#D.Starts.All or purse>=#D.Starts.Of(mode).Purses then return nil,"Этот код из другой версии игры" end
	return Key.new(mode,purse,seed),""
end
function Codes.Fault(text) local _,fault=parse(text) return fault end
function Codes.Read(text) return (parse(text)) end

-- ---- the line about a finished campaign
local Letters="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_"
local function tell(bytes)
	local r={}
	for i=1,#bytes,3 do
		local a,b,c=string.byte(bytes,i,i+2)
		local n=a*65536+(b or 0)*256+(c or 0)
		for j=0,if c then 3 elseif b then 2 else 1 do local at=n//64^(3-j)%64 r[#r+1]=string.sub(Letters,at+1,at+1) end
	end
	return table.concat(r)
end
local function untell(text)
	local r={}
	text=string.gsub(string.gsub(text,"%+","-"),"/","_")
	if #text%4==1 or #text>2000 then return nil end
	for i=1,#text,4 do
		local n,count=0,0
		for j=0,3 do
			local c=string.sub(text,i+j,i+j)
			local at=if c=="" then nil else string.find(Letters,c,1,true)
			if c~="" and not at then return nil end
			n=n*64+(if at then at-1 else 0)
			if at then count+=1 end
		end
		for j=1,count-1 do r[#r+1]=string.char(n//256^(3-j)%256) end
	end
	return table.concat(r)
end
local function total(bytes)
	local sum=0xFFFF
	for i=1,#bytes do
		sum=bit32.bxor(sum,string.byte(bytes,i)*256)
		for _=1,8 do sum=if sum>=0x8000 then bit32.bxor(sum*2,0x1021)%65536 else sum*2 end
	end
	return sum
end
-- Money from nothing to trillions fits into two bytes when only its order matters.
local function press(v) return R.round(math.min(16,math.log10(1+math.max(0,v)))*4000) end
local function open(v) return 10^(v/4000)-1 end
function Epilogue:Encode()
	local part={string.pack("<I1I1i1i4I1I1I1I1I2I2I2I2I2I1",1,self.Mode,self.Purse,self.Seed,self.Place,self.Among,if self.Closed then 1 else 0,self.Month,press(self.Stake),press(self.Sales),self.Models%65536,self.Best%65536,self.Firsts%65536,#self.Path)}
	for _,v in self.Path do part[#part+1]=string.pack("<I2",press(v)) end
	local n=#self.Name
	part[#part+1]=(if n<128 then string.char(n) else string.char(n%128+128,n//128))..self.Name
	local all=table.concat(part)
	return "["..tell(all..string.pack("<I2",total(all))).."]"
end
local function line(text)
	local all=untell(text)
	if not all or #all<24 or total(string.sub(all,1,-3))~=string.unpack("<I2",all,#all-1) then return nil end
	local good,e=pcall(function()
		local edition,mode,purse,seed,place,among,closed,month,stake,sales,models,best,firsts,count,at=string.unpack("<I1I1i1i4I1I1I1I1I2I2I2I2I2I1",all)
		if edition~=1 or mode>=#D.Starts.All then return nil end
		local path={}
		for i=1,count do path[i],at=string.unpack("<I2",all,at) path[i]=open(path[i]) end
		local n=string.byte(all,at) at+=1
		if n>=128 then n=n-128+string.byte(all,at)*128 at+=1 end
		if at+n-1>#all-2 then return nil end
		local name=string.sub(all,at,at+n-1)
		local long=utf8.len(name)
		if not long or long>D.World.NameLimit then return nil end
		return Epilogue.new(name,mode,purse,seed,place,among,closed~=0,month,open(stake),open(sales),models,best,firsts,path)
	end)
	return if good then e else nil
end
function Epilogue.Read(text)
	for body in string.gmatch(text or "","%[([^%]]*)%]") do
		local e=line((string.gsub(body,"%s","")))
		if e then return e end
	end
	return nil
end
end
