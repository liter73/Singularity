--!nocheck
-- Small parts by themselves: luau units.luau -a codec <mode> <months> | orders | names | runner.
local M=require("./Mock")
local Shared,Server=M.game:GetService("ReplicatedStorage").Singularity,M.game:GetService("ServerScriptService").Singularity
local R=M.require(Shared.Kernel)
local S=M.require(Shared.Rules.Shape)
local D=R.build(M.require(Shared.Rules.Index),function(n) return M.require(Shared.Rules[n]) end)
M.require(Shared.Extras)(D,R)
local Codec,Orders=M.require(Shared.Codec),M.require(Shared.Orders)(D,S,R)
local part,a,b=...
local function campaign(mode) local w=D.World.Create5(73,"Ваша студия",D.Starts.Of(mode).Purses[2],"CA",mode) w.Studios[1].Away=true return w end
-- Everything that is saved is the same on both sides.
local function alike(a,b,t,path)
	if type(t)=="string" and S[t]==nil then if a~=b and not (a~=a and b~=b) then error(path..": "..tostring(a).." / "..tostring(b)) end return end
	if a==nil or b==nil then if a~=b then error(path.." is missing") end return end
	if type(t)=="string" then for _,f in S[t] do alike(a[f[1]],b[f[1]],f[2],path.."."..f[1]) end return end
	if t[1]=="[" then if #a~=#b then error(path.." has another length") end for i,x in a do alike(x,b[i],t[2],path..i) end
	elseif t[1]=="{" or t[1]=="<" then if #a.o~=#b.o then error(path.." has other keys") end for i,k in a.o do if b.o[i]~=k then error(path.." has another order") end alike(a.m[k],b.m[k],t[3],path.."/"..tostring(k)) end
	elseif t[1]=="(" then for i=2,#t do alike(a[i-1],b[i-1],t[i],path.."("..i) end end
end
if part=="codec" then
	-- Changes month by month, a save, and the same future after it.
	local w,months=campaign(tonumber(a)),tonumber(b)
	local mirror,reader=Codec.mirror(w,S,R),Codec.reader(D,S)
	local v=reader:Apply(mirror:Begin())
	alike(w,v,"World","")
	local me,sum=v.Studios[1],0
	for i=1,months do
		if w:Over() then break end
		w:Step()
		local p=mirror:Changes()
		sum+=buffer.len(p)
		reader:Apply(p)
		if i%12==0 then alike(w,v,"World","") end
	end
	alike(w,v,"World","") assert(v.Studios[1]==me,"the same objects stay")
	local save=Codec.pack(mirror,true)
	local back=Codec.unpack(save,D,S,S.Edition)
	assert(back,"a save opens") alike(w,back,"World","")
	assert(Codec.unpack(save,D,S,S.Edition+1)==nil,"a save of other rules does not")
	assert(Codec.unpack(buffer.fromstring("nonsense"),D,S,S.Edition)==nil,"nonsense does not")
	w:Step() back:Step() alike(w,back,"World","")
	print(string.format("codec, start %s: month %d, %d bytes a month, a save of %d KB",a,w.Month,sum/months,buffer.len(save)/1000))
elseif part=="orders" then
	local w=D.World.Create5(73,"Ваша студия",D.Starts.Of(0).Purses[2],"CA",0)
	local me=w.Studios[1]
	local function go(name,...) return Orders.Run(w,0,name,Orders.Pack(w,name,...)) end
	local base=D.Design.new() base.Set={} for i,k in D.Knobs.All do base.Set[i]=k.Start end
	assert(go("Rename",me,"Орбита") and me.Name=="Орбита","a name")
	assert(go("Hire",me,3,3,false),"people")
	assert(go("Start",me,D.Engineer.ForNiche(w,me,base,0,6),"Тест",nil,{}) and me.Project,"a model")
	assert(go("Direct",me,D.Policy.new()),"rules for the automatic")
	for _,bad in {{"Hire",{}},{"Hire",{{v=0/0},{v=1},{v=true}}},{"Start",{{v={Set={1,2}}},{v="x"},{},{}}},{"Site",{}},{"Rename",{{v=string.rep("a",900)}}},{"Raise",{{v="1"}}},{"Charge",{{v="Тест"},{v={1,2,3,4,x=1}},{v=true}}},{"Step",{}},{"__index",{}}} do
		assert(Orders.Run(w,0,bad[1],bad[2])==false,"refused: "..bad[1])
	end
	assert(Orders.Run(w,99,"Raise",{{v=1}})==false,"no such studio")
	assert(Orders.Read({Seats="x"},"Charter")==nil and Orders.Read(R.bare(D.Charter.new()),"Charter"):Block()=="","rules of a match")
	print("orders passed")
elseif part=="names" then
	local Names=M.require(Shared.Names)
	Names.On=true
	-- No real name reaches the screen: every name in the rules goes through the list.
	local real={"OpenAI","Google","DeepMind","Anthropic","Claude","Gemini","ChatGPT","GPT","LLaMA","Llama","Mistral","Mixtral","DeepSeek","Grok","Cohere","AI21","Jurassic","Alibaba","Qwen","Microsoft","NVIDIA","Hugging Face","EleutherAI","Stability","Stable Diffusion","Runway","BigScience","Facebook","xAI","Phi-","Sora","Whisper"}
	local function look(text) local shown=Names.Show(text) for _,n in real do if string.find(shown,n,1,true) then error("«"..n.."» is still in «"..shown.."»") end end end
	local seen,count={},0
	local function walk(v,deep)
		if type(v)=="string" then count+=1 look(v) elseif type(v)=="table" and not seen[v] and deep<9 then seen[v]=true for _,x in v do walk(x,deep+1) end end
	end
	for _,class in D do walk(class,0) end
	local w=campaign(0) for _=1,70 do w:Step() end
	for _,n in w.Notes do look(n.Text) look(n.Studio) end
	for _,s in w.Studios do for _,m in s.Models do look(m.Name) end end
	for _,x in w:Library0() do look(x.Model.Name) look(x.Author) end
	print("names passed, "..count.." texts")
elseif part=="runner" then
	local Runner=M.require(Server.Runner)(R)
	Runner.Share=.002
	-- A month that pauses all the time ends like one that does not.
	local w,v=campaign(0),campaign(0)
	local tick=R.tick R.tick=nil for _=1,40 do v:Step() end R.tick=tick
	local order,frames={},0
	for i=1,3 do M.spawn(function() local good,x=Runner.Do(function() if i==1 then for _=1,40 do w:Step() end end return i end) order[#order+1]=x assert(good) end) end
	M.spawn(function() assert(Runner.Do(function() error("on purpose") end)==false) order[#order+1]="failed" end)
	while #order<4 do M.run(1/60) frames+=1 assert(frames<100000,"stuck") end
	assert(order[1]==1 and order[2]==2 and order[3]==3 and order[4]=="failed","one after another") assert(frames>20,"the work was spread over frames")
	alike(v,w,"World","")
	assert(#M.errors==1 and string.find(M.errors[1],"on purpose",1,true),"only the failure on purpose")
	print("runner passed, "..frames.." frames")
end
