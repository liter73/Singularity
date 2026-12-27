--!nocheck
--!optimize 2
-- The language of the letters on the screen, the same rules as in Game/Talk.cs: a text is translated at the moment it is drawn.
-- The table comes from Languages/words.tsv, Roblox/build.py cuts it into modules that Studio can open.
local Tongue={}
Tongue.__index=Tongue
Tongue.Mark="\u{2060}"
local MARK,NB="\u{2060}","\u{A0}"
local find,sub,gsub,byte,rep=string.find,string.sub,string.gsub,string.byte,string.rep
local MONEY={NB.."$"," $"}
local CUTS={"\n",". ","; "," · ",": ",", ","  "," и "," → "," — ","/",NB}
local LETTER="[\208\209]"
local function count(s) local _,n=gsub(s,LETTER,"") return n end
-- The first letter in the other size.
local small,large={},{}
for c=0x410,0x42F do small[utf8.char(c)]=utf8.char(c+32) large[utf8.char(c+32)]=utf8.char(c) end
small["Ё"]="ё" large["ё"]="Ё"
local function first(s,up)
	local c=utf8.codepoint(s,1)
	if c>=0xC0 and c<0x100 then
		local l=if up and c>=0xE0 and c~=0xF7 then c-32 elseif not up and c<0xE0 and c~=0xD7 then c+32 else c
		return utf8.char(l)..sub(s,3)
	end
	return (if up then string.upper(sub(s,1,1)) else string.lower(sub(s,1,1)))..sub(s,2)
end
local function split(s,at)
	local all,from={},1
	while true do
		local a,b=find(s,at,from,true)
		if not a then all[#all+1]=sub(s,from) return all end
		all[#all+1]=sub(s,from,a-1) from=b+1
	end
end
local function holes(s)
	local parts,numbers,from={},{},1
	while true do
		local a,b,n=find(s,"{(%d+)}",from)
		if not a then parts[#parts+1]=sub(s,from) return parts,numbers end
		parts[#parts+1]=sub(s,from,a-1) numbers[#numbers+1]=n from=b+1
	end
end
function Tongue.new(code,pieces)
	local self=setmetatable({english=code=="en",exact={},forms={},known={},size=0,said={},count=0},Tongue)
	local row=0
	for _,piece in pieces do
		for line in string.gmatch(piece,"[^\n]+") do
			local c=string.split(line,"\t")
			local key,told=c[1],if code=="en" then c[2] else c[3]
			if not told then continue end
			row+=1
			-- Spaces at the ends are put back when the text is made, so a key knows itself without them too.
			local bare=string.match(key,"^ *(.-) *$")
			if not find(key,"{",1,true) then
				self.exact[key]=told
				if not self.exact[bare] then self.exact[bare]=string.match(told,"^ *(.-) *$") end
				continue
			end
			key,told=bare,string.match(told,"^ *(.-) *$")
			self:Add(key,told,row)
			-- The news of a studio are also shown without its name in front.
			for _,gap in {"{0} ","{0}: "} do
				if sub(key,1,#gap)==gap and sub(told,1,#gap)==gap and #key>#gap then
					local less,said=sub(key,#gap+1),sub(told,#gap+1)
					if find(less,"{",1,true) then self:Add(less,said,row) elseif not self.exact[less] then self.exact[less]=said end
					break
				end
			end
		end
	end
	table.sort(self.forms,function(a,b) if a.weight~=b.weight then return a.weight>b.weight end if a.row~=b.row then return a.row<b.row end return #a.parts>#b.parts end)
	return self
end
function Tongue:Add(key,told,row)
	local parts,order=holes(key)
	local words,numbers=holes(told)
	local at,weight={},0
	for i,n in numbers do at[i]=table.find(order,n) end
	for _,p in parts do weight+=#p end
	self.forms[#self.forms+1]={parts=parts,told=words,holes=at,weight=weight,row=row}
end
function Tongue.Bare(text) return if sub(text,1,3)==MARK then sub(text,4) else text end
function Tongue:Say(text)
	local had=self.said[text]
	if had then return had end
	if text=="" then return text end
	if sub(text,1,3)==MARK then return sub(text,4) end
	local neat=self:Neat((self:Turn(text,0)))
	if self.count>8000 then table.clear(self.said) self.count=0 end
	self.said[text]=neat self.count+=1
	return neat
end
-- What only the whole text shows: quotes in pairs, 1 with the singular, one dot at the end.
function Tongue:Neat(s)
	if self.english then
		s=self:Quoted(s)
		if not find(s,"ntil ",1,true) then return s end
		return (gsub(s,"%f[%a]([Uu])ntil ()",function(u,at)
			local i=at
			if sub(s,i,i)=="+" then i+=1 elseif sub(s,i,i+1)=="×" then i+=2 end
			if sub(s,i,i)=="$" or find(s,"^%d[%d.,]*[%%KMBT]",i) or find(s,"^%d[%d.,]* %a",i) or find(s,"^%d[%d.,]*\194\160%a",i) or find(s,"^%d%d?%d?$",at) then return if u=="U" then "Up to " else "up to " end
			return nil
		end))
	end
	s=gsub(s,"()1([ \194\160]+)meses",function(at,gap)
		if at>1 and find(sub(s,at-1,at-1),"[%d.,\160]") then return nil end
		return "1"..gap.."mes"
	end)
	s=gsub(s,"([Qq]ueda)n([ \194\160]+1[ \194\160]+mes)%f[^%a]","%1%2")
	return (gsub(gsub(gsub(s,"bill%.%.","bill."),"ud%.%.","ud."),"uds%.%.","uds."))
end
function Tongue:Turn(s,deep)
	local had=self.known[s]
	if had then return had[1],had[2] end
	local text,left
	if not find(s,LETTER) then text,left=self:Tidy(s),0 else text,left=self:Find(s,deep) end
	if self.size>8000 then table.clear(self.known) self.size=0 end
	self.known[s]={text,left} self.size+=1
	return text,left
end
function Tongue:Look(s)
	local r=self.exact[s]
	if r then return r end
	local c=sub(s,1,2)
	local other=small[c] or large[c]
	if not other then return nil end
	r=self.exact[other..sub(s,3)]
	if not r or r=="" then return nil end
	return first(r,small[c]~=nil)
end
-- Digits at the beginning with their groups and the comma.
local function number(s)
	local i=1
	if find(s,"^[+%-]") then i=2 elseif sub(s,1,3)=="−" then i=4 elseif sub(s,1,2)=="×" then i=3 end
	local from=i
	while true do
		if find(s,"^%d",i) then i+=1
		elseif i>from and find(s,"^[,.]%d",i) then i+=1
		elseif i>from and sub(s,i,i+1)==NB and find(s,"^%d",i+2) then i+=2
		else break end
	end
	if i==from then return 0 end
	return if find(s,"^ %%",i) then i+1 elseif sub(s,i,i+2)==NB.."%" then i+2 else i-1
end
local function match(parts,s)
	local n=#parts
	local a,z=parts[1],parts[n]
	if #s<#a+#z or sub(s,1,#a)~=a or z~="" and sub(s,-#z)~=z then return nil end
	local got={}
	local at,stop=#a+1,#s-#z
	for i=2,n-1 do
		local p=parts[i]
		if p=="" then got[i-1]="" continue end
		local x,y=find(s,p,at,true)
		if not x or y>stop then return nil end
		got[i-1]=sub(s,at,x-1) at=y+1
	end
	got[n-1]=sub(s,at,stop)
	return got
end
local function plain(s,i) return byte(s,i)<128 and find(sub(s,i,i),"%w")~=nil or byte(s,i)==208 or byte(s,i)==209 end
function Tongue:Quoted(s) return if self.english then (gsub(gsub(s,"«","“"),"»","”")) else s end
function Tongue:Find(s,deep)
	local whole=self:Look(s)
	if whole then return self:Tidy(whole),0 end
	local core=string.match(s,"^ *(.-) *$")
	if core~=s then
		local t,l=self:Turn(core,deep)
		return string.match(s,"^ *")..t..string.match(s," *$"),l
	end
	local own=count(s)
	if deep>7 then return s,own end
	local best,least=s,own+1
	local function better(t,l) if l<least then best,least=t,l end return least==0 end
	for _,sign in MONEY do
		if #s>#sign and sub(s,-#sign)==sign then
			local t,l=self:Turn(sub(s,1,-#sign-1),deep)
			return self:Tidy(t..sign),l
		end
	end
	local digits=number(s)
	if digits>0 and digits<#s then
		local n,rest=sub(s,1,digits),sub(s,digits+1)
		local word=rest
		while true do if sub(word,1,1)==" " then word=sub(word,2) elseif sub(word,1,2)==NB then word=sub(word,3) else break end end
		local unit=self:Look(rest)
		if unit then return self:Tidy(n..unit),0 end
		local many=n~="1" and self.exact["# "..word]
		if many then return self:Tidy(n).." "..many,0 end
		local one=self:Look(word)
		if one then return self:Tidy(n)..sub(rest,1,#rest-#word)..one,0 end
	end
	for _,f in self.forms do
		local got=match(f.parts,s)
		if not got then continue end
		local told,left=f.told[1],0
		for i,h in f.holes do
			local t,l=self:Turn(got[h],deep+1)
			left+=l told..=t..f.told[i+1]
		end
		if better(self:Tidy(told),left) then return best,0 end
	end
	if find(s,"[.,:;!?]$") then
		local t,l=self:Turn(sub(s,1,-2),deep+1)
		if better(t..sub(s,-1),l) then return best,0 end
	end
	local a,b=1,#s
	while a<=b and not plain(s,a) do a+=utf8.offset(s,2,a)-a end
	while b>=a do
		local from=utf8.offset(s,0,b)
		if plain(s,from) then break end
		b=from-1
	end
	if a>1 or b<#s then
		local t,l=self:Turn(sub(s,a,b),deep+1)
		if better(self:Tidy(self:Quoted(sub(s,1,a-1))..t..self:Quoted(sub(s,b+1))),l) then return best,0 end
	end
	for _,cut in CUTS do
		if not find(s,cut,1,true) then continue end
		local parts,left=split(s,cut),0
		for i,p in parts do
			if p~="" then
				local t,l=self:Turn(if cut==". " and i<#parts then p.."." else p,deep+1)
				parts[i]=t left+=l
			end
		end
		if better(table.concat(parts,if cut==" и " then (if self.english then " and " else " y ") elseif cut==". " then " " else cut),left) then return best,0 end
	end
	local words=string.split(s," ")
	if #words>1 then
		local left=0
		for i,w in words do if w~="" then local t,l=self:Turn(w,deep+1) words[i]=t left+=l end end
		local all=table.concat(words," ")
		if left==0 then return self:Tidy(all),0 end
		if #words<4 then better(all,left) end
	end
	if least>own then return s,own end
	return best,least
end
-- Numbers in the English way: 1,234.5 and $5.
function Tongue:Tidy(s)
	if not self.english or not find(s,"%d") then return s end
	s=gsub(s,"(%d),(%d%d?)%f[%D]","%1.%2")
	s=gsub(s,"(%d)\194\160(%d%d%d)%f[%D]","%1,%2")
	s=gsub(gsub(s,"(%d) %%","%1%%"),"(%d)\194\160%%","%1%%")
	s=gsub(s,"(%d[%d.,]*[KMBT]?)([ \194\160]+)%$()",function(sum,_,at)
		return if find(sum,"[.,]$") or find(s,"^%d",at) then nil else "$"..sum
	end)
	s=gsub(s,"%$([+-])","%1$")
	return (gsub(s,"%$−","−$"))
end
return Tongue
