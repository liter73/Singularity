--!nocheck
-- The services of Roblox that the server and the client meet: storage, shop, filter, chat, players and remotes. For tests of the whole game in one process.
local M=require("./Mock")
local W={M=M,store={},boards={},calls=0,passes={},filter={},prices={}}
local signal,new=M.signal,M.new

-- What goes over the wire arrives as a copy. Only what Roblox really carries is let through.
local function copy(v,deep)
	deep=deep or 0
	assert(deep<20,"Too deep for a remote")
	if type(v)=="table" then
		assert(getmetatable(v)==nil,"A class does not survive a remote")
		local r,n,words={},#v,false
		for k,x in v do
			assert(type(k)=="string" or type(k)=="number" and k>=1 and k<=n and k%1==0,"Mixed keys or gaps in a remote: "..tostring(k))
			if type(k)=="string" then words=true end
			r[k]=copy(x,deep+1)
		end
		assert(not (words and n>0),"Mixed keys in a remote")
		return r
	elseif type(v)=="function" or type(v)=="thread" then error("A function in a remote")
	elseif type(v)=="string" then assert(utf8.len(v),"Broken text in a remote") end
	return v
end
W.copy=copy
local function many(...) local a=table.pack(...) for i=1,a.n do a[i]=copy(a[i]) end return a end

-- ---- storage. Values are plain, a request may fail.
local function shelf(kept)
	local x={}
	local function ask() W.calls+=1 if W.broken then error("Storage is down") end M.task.wait(.05) end
	local function key(k) assert(type(k)=="string" and #k<=50,"A key of storage") return k end
	function x:GetAsync(k) ask() return copy(kept[key(k)]) end
	function x:SetAsync(k,v) ask() kept[key(k)]=copy(v) end
	function x:RemoveAsync(k) ask() local v=kept[k] kept[k]=nil return v end
	function x:UpdateAsync(k,f)
		ask()
		local v=f(copy(kept[key(k)]))
		if v==nil then return nil end
		kept[k]=copy(v)
		return copy(v)
	end
	function x:GetSortedAsync(up,count)
		ask()
		local r={}
		for k,v in kept do assert(type(v)=="number" and v%1==0) r[#r+1]={key=k,value=v} end
		table.sort(r,function(a,b) return if up then a.value<b.value else a.value>b.value end)
		while #r>count do table.remove(r) end
		return {GetCurrentPage=function() return r end}
	end
	return x
end
M.service("DataStoreService",{
	GetDataStore=function(_,name) W.store[name]=W.store[name] or {} return shelf(W.store[name]) end,
	GetOrderedDataStore=function(_,name) W.boards[name]=W.boards[name] or {} return shelf(W.boards[name]) end})
-- Compression only leaves a mark, so that a forgotten step is noticed.
local function mark(b,c) local r=buffer.create(buffer.len(b)+1) buffer.writeu8(r,0,c) buffer.copy(r,1,b) return r end
local function clear(b,c) assert(buffer.readu8(b,0)==c,"Not packed this way") local r=buffer.create(buffer.len(b)-1) buffer.copy(r,0,b,1) return r end
local digits="0123456789abcdef"
M.service("EncodingService",{
	CompressBuffer=function(_,b) return mark(b,77) end,DecompressBuffer=function(_,b) return clear(b,77) end,
	Base64Encode=function(_,b) local n=buffer.len(b) local r=buffer.create(n*2) for i=0,n-1 do local v=buffer.readu8(b,i) buffer.writeu8(r,2*i,string.byte(digits,v//16+1)) buffer.writeu8(r,2*i+1,string.byte(digits,v%16+1)) end return r end,
	Base64Decode=function(_,b) local n=buffer.len(b)//2 local r=buffer.create(n) local function d(v) return if v<58 then v-48 else v-87 end for i=0,n-1 do buffer.writeu8(r,i,d(buffer.readu8(b,2*i))*16+d(buffer.readu8(b,2*i+1))) end return r end})
M.service("TextService",{
	GetTextBoundsAsync=function() error("no letters here") end,
	FilterStringAsync=function(_,text) M.task.wait(.05) if W.nofilter then error("Filter is down") end return {GetNonChatStringForBroadcastAsync=function() return if string.find(text,"Плох",1,true) then "#####" else text end} end})
local market=M.service("MarketplaceService",{
	UserOwnsGamePassAsync=function(_,id,pass) return W.passes[id..":"..pass]==true end,
	GetProductInfoAsync=function(_,id) return {PriceInRobux=W.prices[id] or 25} end,
	PromptGamePassPurchase=function(_,p,id) W.asked={p,id} end,PromptProductPurchase=function(_,p,id) W.asked={p,id} end})
W.market=market
M.service("BadgeService",{UserHasBadgeAsync=function() return false end,AwardBadgeAsync=function(_,id,badge) W.badges=W.badges or {} W.badges[#W.badges+1]={id,badge} return true end})
M.service("SocialService",{CanSendGameInviteAsync=function() return true end,PromptGameInvite=function() W.invited=true end})
M.service("StarterGui",{SetCoreGuiEnabled=function() end,SetCore=function() end})
M.service("SoundService",{})
M.service("GuiService",{TopbarInset={Min={X=0,Y=0},Max={X=0,Y=0}},GetInsetArea=function() return {Min={X=0,Y=0},Max={X=0,Y=0}} end,PreferredTextSize=M.Enum.PreferredTextSize.Medium,ReducedMotionEnabled=false,TouchControlsEnabled=true})
M.service("UserInputService",{})

-- ---- players
local players=M.service("Players",{CharacterAutoLoads=true})
W.players={}
players._p.GetPlayers=function() return table.clone(W.players) end
players._p.GetPlayerByUserId=function(_,id) for _,p in W.players do if p.UserId==id then return p end end return nil end
players._p.GetNameFromUserIdAsync=function(_,id) return "user"..id end
function W.player(id,name)
	local p=new("Player")
	p._p.UserId=id p._p.DisplayName=name p._p.Name=name
	p._p.GetNetworkPing=function() return .05 end
	p._p.IsFriendsWithAsync=function(_,other) return W.friends~=nil and W.friends[id..":"..other]==true end
	p._p.Kick=function(_,why) p.kicked=why W.leave(p) end
	local g=new("PlayerGui") g.Name="PlayerGui" g.Parent=p
	return p
end
function W.join(p) W.players[#W.players+1]=p p.Parent=players players.PlayerAdded:Fire(p) end
function W.leave(p) local i=table.find(W.players,p) if i then table.remove(W.players,i) end p.Parent=nil players.PlayerRemoving:Fire(p) end

-- ---- remotes
local make=M.Instance.new
function M.Instance.new(class,parent)
	local x=make(class,parent)
	if class=="RemoteEvent" then
		x._methods={
			FireServer=function(_,...) local a=many(...) x.OnServerEvent:Fire(players.LocalPlayer,table.unpack(a,1,a.n)) end,
			FireClient=function(_,p,...) local a=many(...) if p==players.LocalPlayer then x.OnClientEvent:Fire(table.unpack(a,1,a.n)) elseif p.news then p.news(table.unpack(a,1,a.n)) end end}
	elseif class=="RemoteFunction" then
		x._methods={InvokeServer=function(_,...) return W.invoke(x,players.LocalPlayer,...) end}
	elseif class=="TextChannel" then
		x._methods={
			AddUserAsync=function(_,id) for _,c in x._kids do if c.UserId==id then return c end end local s=new("TextSource") s._p.UserId=id s.Parent=x return s,true end,
			SetDirectChatRequester=function() end,
			SendAsync=function(_,text) return W.say(x,players.LocalPlayer.UserId,text) end}
	end
	return x
end
function W.invoke(x,p,...)
	local a=many(...)
	M.task.wait(.02)
	local got=many(x.OnServerInvoke(p,table.unpack(a,1,a.n)))
	return table.unpack(got,1,got.n)
end
-- A line of a player: everybody in the channel hears it.
local chat=M.service("TextChatService",{ChatWindowConfiguration=new("ChatWindowConfiguration"),ChatInputBarConfiguration=new("ChatInputBarConfiguration")})
function W.say(channel,id,text)
	local source
	for _,c in channel._kids do if c.UserId==id then source=c end end
	assert(source,"Not in this channel")
	local message={Text=text,TextSource=source,TextChannel=channel,Status=M.Enum.TextChatMessageStatus.Success}
	for _,c in channel._kids do
		if players.LocalPlayer and c.UserId==players.LocalPlayer.UserId then chat.MessageReceived:Fire(message) end
		for _,p in W.players do if p.UserId==c.UserId and p.hears then p.hears(message) end end
	end
	return message
end
M.game._p.JobId="job-1"
M.game._p.BindToClose=function(_,f) W.closing=f end
return W
