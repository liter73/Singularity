--!nocheck
-- What stays after the game is closed: a profile for every player and a world for every place of the archive.
-- A profile belongs to one server at a time. The server that has it writes its mark there and renews it with every save, so two servers never write
-- over each other when a player moves quickly from one to the other.
return function(Settings)
local Run=game:GetService("RunService")
local Data=game:GetService("DataStoreService")
local Encoding=game:GetService("EncodingService")
local Zstd=Enum.CompressionAlgorithm.Zstd
local Store={Every=150,Stale=420,Patience=60}
local studio=Run:IsStudio()
local JOB=if game.JobId~="" then game.JobId else "studio"

local names={profiles="Profiles_1",worlds="Worlds_1"}
local shelves={}
if not studio or Settings.SaveInStudio then
	for k,name in names do
		local good,shelf=pcall(function() return Data:GetDataStore((if studio then "Studio_" else "")..name) end)
		if good then shelves[k]=shelf end
	end
end
Store.Online=shelves.profiles~=nil and shelves.worlds~=nil
Store.Prefix=if studio then "Studio_" else ""

-- A request that has failed is tried a few times more, always later.
local function try(f)
	local why
	for i=1,4 do
		local got=table.pack(pcall(f))
		if got[1] then return table.unpack(got,1,got.n) end
		why=got[2]
		if i<4 then task.wait(i*i*.7) end
	end
	warn("Singularity, storage: "..tostring(why))
	return false,why
end
Store.Try=try

local function squeeze(b) return buffer.tostring(Encoding:Base64Encode(Encoding:CompressBuffer(b,Zstd,6))) end
local function unsqueeze(s) return Encoding:DecompressBuffer(Encoding:Base64Decode(buffer.fromstring(s)),Zstd) end
Store.Squeeze=squeeze
Store.Unsqueeze=unsqueeze

local function fresh() return {v=1,cards={},pasts={},sum=0,receipts={}} end
local function key(id,slot) return "u"..string.format("%.0f",id)..(if slot then "/"..slot else "") end
Store.Key=key

-- Opens the profile. gone() tells that the player has already left. Trouble is the text for the player, then nothing is written at all.
function Store.Open(id,gone)
	local p={id=id,data=fresh(),online=false,memory={},say="Партии живут, пока открыт этот сервер."}
	if not Store.Online then return p end
	local from=os.clock()
	while true do
		local busy=false
		local now=os.time()
		local good,data=try(function()
			busy=false
			return shelves.profiles:UpdateAsync(key(id),function(old)
				old=if type(old)=="table" then old else fresh()
				local lock=old.lock
				if lock and lock.job~=JOB and now-(lock.at or 0)<Store.Stale and os.clock()-from<Store.Patience then busy=true return nil end
				old.lock={job=JOB,at=now}
				return old
			end)
		end)
		if gone() then if good and not busy then p.online=true p.data=data Store.Close(p) end return nil end
		if not good then
			p.trouble="Хранилище Roblox не отвечает. Партии этого захода не сохранятся."
			p.say=p.trouble
			return p
		end
		if not busy and type(data)=="table" then
			-- A profile of a later version of the game is not touched.
			if (data.v or 1)>1 then p.trouble="Сохранения сделаны в более новой версии игры." p.say=p.trouble return p end
			for k,v in fresh() do if data[k]==nil then data[k]=v end end
			p.data=data p.online=true p.say="Партии хранятся в облаке Roblox."
			return p
		end
		task.wait(5)
	end
end
-- Writes the profile and says whether it still belongs to this server.
function Store.Keep(p,leave)
	if not p.online or p.lost then return false end
	local lost=false
	local good=try(function()
		lost=false
		shelves.profiles:UpdateAsync(key(p.id),function(old)
			local lock=type(old)=="table" and old.lock
			if lock and lock.job~=JOB then lost=true return nil end
			local d=table.clone(p.data)
			d.lock=if leave then nil else {job=JOB,at=os.time()}
			return d,{p.id}
		end)
	end)
	if lost then p.lost=true p.online=false end
	return good and not lost
end
function Store.Close(p) return Store.Keep(p,true) end

function Store.Load(p,slot)
	if p.memory[slot] then return p.memory[slot] end
	if not p.online then return nil end
	local good,v=try(function() return shelves.worlds:GetAsync(key(p.id,slot)) end)
	if not good then return nil,"Хранилище Roblox не отвечает. Попробуйте ещё раз." end
	if type(v)~="table" or type(v.d)~="string" then return nil end
	local fine,b=pcall(unsqueeze,v.d)
	return if fine then b else nil
end
function Store.Put(p,slot,b)
	if not p.online then p.memory[slot]=b return true end
	local text=squeeze(b)
	return (try(function() shelves.worlds:SetAsync(key(p.id,slot),{v=1,d=text},{p.id}) end))
end
function Store.Drop(p,slot)
	p.memory[slot]=nil
	if p.online then return (try(function() shelves.worlds:RemoveAsync(key(p.id,slot)) end)) end
	return true
end
return Store
end
