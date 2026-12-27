--!nocheck
-- Passes, thanks and the lists of all players. Nothing here reaches the rules of the game: a purchase changes the look and the number of saves.
return function(Settings,Store,hooks)
local Market=game:GetService("MarketplaceService")
local Players=game:GetService("Players")
local Data=game:GetService("DataStoreService")
local Badges=game:GetService("BadgeService")
local Shop={}
local PASSES={patron=Settings.Patron,archive=Settings.Archive}

function Shop.Card()
	local tips={}
	for _,t in Settings.Tips do if t.id>0 then tips[#tips+1]={id=t.id,name=t.name} end end
	return {patron=Settings.Patron,archive=Settings.Archive,tips=tips}
end
-- ---- passes. The server asks Roblox itself, what a client says does not count.
local owned={}
function Shop.Owns(id,pass)
	if pass<=0 then return false end
	local key=id..":"..pass
	if owned[key]~=nil then return owned[key] end
	local good,has=pcall(function() return Market:UserOwnsGamePassAsync(id,pass) end)
	if not good then return false end
	owned[key]=has
	return has
end
function Shop.Greet(s) for name,pass in PASSES do s[name]=Shop.Owns(s.player.UserId,pass) end end
Market.PromptGamePassPurchaseFinished:Connect(function(player,pass,bought)
	if not bought or pass~=PASSES.patron and pass~=PASSES.archive then return end
	owned[player.UserId..":"..pass]=true
	local s=hooks.session(player)
	if s then for name,p in PASSES do if p==pass then s[name]=true end end hooks.changed(s) end
end)

-- ---- lists that are sorted by a number
local boards={}
local function board(name)
	if boards[name]==nil then
		local good,b=pcall(function() return Data:GetOrderedDataStore(Store.Prefix..name) end)
		boards[name]=if good and Store.Online then b else false
	end
	return boards[name]
end
local callings={}
local function calling(id)
	if callings[id] then return callings[id] end
	local p=Players:GetPlayerByUserId(id)
	local name=if p then p.DisplayName else nil
	if not name then local good,n=pcall(function() return Players:GetNameFromUserIdAsync(id) end) if not good then return "Игрок" end name=n end
	callings[id]=name
	return name
end
local pages={}
-- The first places, read again at most every two minutes.
local function top(name,count)
	local had=pages[name]
	if had and os.clock()-had.at<120 then while had.busy do task.wait(.1) end return had.list end
	local page={at=os.clock(),busy=true,list=had and had.list or {}}
	pages[name]=page
	local b=board(name)
	if b then
		local good,items=Store.Try(function() return b:GetSortedAsync(false,count):GetCurrentPage() end)
		if good then
			local list={}
			for _,x in items do local id=tonumber(x.key) if id then list[#list+1]={id=id,name=calling(id),value=x.value} end end
			page.list=list
		end
	end
	page.busy=false
	return page.list
end
function Shop.Best(s,mode)
	local r={}
	for i,x in top("Best_"..mode,10) do r[i]={Name=x.name,Stake=x.value,Own=x.id==s.player.UserId,Star=Shop.Owns(x.id,Settings.Patron)} end
	return r
end
function Shop.Finished(id,mode,stake)
	local b=board("Best_"..mode)
	stake=math.floor(stake)
	if not b or stake<=0 or stake>2^53 then return end
	if Store.Try(function() b:UpdateAsync(tostring(id),function(old) return if old and old>=stake then nil else stake end) end) and pages["Best_"..mode] then pages["Best_"..mode].at=-1e9 end
end
function Shop.Thanks()
	local r={}
	for i,x in top("Thanks",7) do r[i]={Name=x.name,Sum=x.value} end
	return r
end

-- ---- thanks. A receipt is granted once: its number is kept in the profile, and Roblox hears "granted" only when the profile is in the storage.
local tips={}
for _,t in Settings.Tips do if t.id>0 then tips[t.id]=t end end
function Shop.Receipt(info)
	local later=Enum.ProductPurchaseDecision.NotProcessedYet
	local player=Players:GetPlayerByUserId(info.PlayerId)
	if not player or not tips[info.ProductId] then return later end
	local s=hooks.session(player)
	local from=os.clock()
	while player.Parent and (not s or not s.profile) and os.clock()-from<30 do task.wait(.5) s=hooks.session(player) end
	if not s or not s.profile or not s.profile.online then return later end
	local d=s.profile.data
	if not table.find(d.receipts,info.PurchaseId) then
		d.receipts[#d.receipts+1]=info.PurchaseId
		while #d.receipts>60 do table.remove(d.receipts,1) end
		d.sum+=info.CurrencySpent or 0
		s.unpaid=(s.unpaid or 0)+1
	end
	if not Store.Keep(s.profile) then return later end
	if s.unpaid and s.unpaid>0 then
		s.unpaid=0
		task.spawn(function()
			local b=board("Thanks")
			if b then Store.Try(function() b:UpdateAsync(tostring(player.UserId),function(old) return math.max(old or 0,d.sum) end) end) end
			if pages.Thanks then pages.Thanks.at=-1e9 end
			hooks.thanked(s)
		end)
	end
	return Enum.ProductPurchaseDecision.PurchaseGranted
end
Market.ProcessReceipt=Shop.Receipt

function Shop.Award(id,badge)
	badge=Settings.Badges[badge] or 0
	if badge<=0 then return end
	task.spawn(function() pcall(function() if not Badges:UserHasBadgeAsync(id,badge) then Badges:AwardBadgeAsync(id,badge) end end) end)
end
return Shop
end
