--!nocheck
-- Plays what Tools/Parity plays, with the translated rules: luau parity.luau -a <name> [mode seed months]. Names: solo_<mode>, match, texts, one.
local M=require("./Mock")
local Shared=M.game:GetService("ReplicatedStorage").Singularity
local R=M.require(Shared.Kernel)
local D=R.build(M.require(Shared.Rules.Index),function(n) return M.require(Shared.Rules[n]) end)
M.require(Shared.Extras)(D,R)
local World=D.World
local name,one,seed,count=...
local function play(w,months,before)
	local said=0
	local function dump()
		local p=w:Pulse()
		for i,v in p do p[i]=tostring(v) end
		print("M "..table.concat(p," "))
		while said<#w.Notes do said+=1 local n=w.Notes[said] print("N "..n.Month.."|"..n.Studio.."|"..n.Text.."|"..n.About) end
	end
	dump()
	for i=0,months-1 do if w:Over() then break end if before then before(i) end w:Step() dump() end
end
local function solo(mode,number,months)
	local w=World.Create5(number,"Ваша студия",D.Starts.Of(mode).Purses[2],"CA",mode)
	w.Studios[1].Away=true
	play(w,months)
end
if name=="one" then solo(tonumber(one),tonumber(seed),tonumber(count))
elseif name=="texts" then
	for _,q in {{0,1,73},{3,2,1048575},{4,0,1},{2,1,524287},{1,2,999}} do
		local code=D.Codes.Write(D.Codes_Key.new(q[1],q[2],q[3]))
		local k=D.Codes.Read(string.lower(code))
		assert(k and k.Mode==q[1] and k.Purse==q[2] and k.Seed==q[3],"a code comes back")
		print(q[1].." "..q[2].." "..q[3].." "..code)
	end
	print(D.Epilogue.new("Орбита",4,2,12345,3,10,false,144,1.234e12,5.5e10,17,812,4,{0,1e3,2.5e6,7e9,1.2e12}):Encode())
	local p={} for i=0,47 do p[i+1]=i*1e8 end
	local x=D.Epilogue.new("Моя студия",0,1,73,1,10,true,99,0,5,1,2,0,p):Encode()
	print(x)
	local e=D.Epilogue.Read("привет "..string.sub(x,1,40).."\n"..string.sub(x,41).." вот")
	assert(e and e.Name=="Моя студия" and #e.Path==48 and e.Closed,"a line comes back out of a letter")
	assert(D.Codes.Fault("ААА")~="" and D.Codes.Fault("22222222")~="" and D.Epilogue.Read("[abc]")==nil,"nonsense is refused")
elseif name=="match" then
	local charter=D.Charter.new() charter.Peace=6 charter.Rivals={"OpenAI","Google","Anthropic"}
	local w=World.Gather(4242,charter,{D.Entry.new("Север","CA"),D.Entry.new("Юг","TX",0,1.5),D.Entry.new("Запад","NV")})
	local a,b,c=w.Studios[1],w.Studios[2],w.Studios[3]
	local leave=World.Leave2_StudioBoolean
	play(w,60,function(i)
		if i==0 then
			for _,s in {a,b,c} do
				w:Hire(s,3,3,false) w:Rent(s,4)
				local d=D.Design.new() d.Set={} for k,x in D.Knobs.All do d.Set[k]=x.Start end
				w:Start5(s,D.Engineer.ForNiche(w,s,d,0,6),"Модель "..s.Name)
			end
		elseif i==2 then w:Offer(a,b,D.Terms.new(100000),D.Terms.new(50000,1000),6,true)
		elseif i==3 and #w.Match.Pacts>0 then w:Agree(b,w.Match.Numbers)
		elseif i==5 then leave(w,c,true)
		elseif i==9 then w:Shield(b,true,true) w:Poach(b,a,false) w:Push(a,0)
		elseif i==14 then leave(w,a,true) leave(w,b,true)
		elseif i==30 then leave(w,c,false) w:Rent(c,20) w:Rename2(c,"Дальний запад")
		elseif i==36 then leave(w,c,true) end
	end)
else solo(tonumber(string.sub(name,6)),73+tonumber(string.sub(name,6))*11,60) end
