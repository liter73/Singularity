--!nocheck
-- The talk of a match goes through the chat of Roblox: it filters every line for every reader and knows who may write to whom. A room has a channel for
-- everybody, one for each team and one for every pair of players.
local TextChatService=game:GetService("TextChatService")
local Talk={}
local open={}
local function channel(room,name)
	local x=room.channels[name]
	if not x then
		x=Instance.new("TextChannel")
		x.Name="Match_"..room.id.."_"..name
		x.Parent=TextChatService
		room.channels[name]=x
	end
	return x
end
-- Who belongs into which channel now. Names of channels: all, team0, team1, pair_<chair>_<chair>.
local function wanted(room)
	local r={all={}}
	for i,c in room.chairs do
		if not c.s then continue end
		r.all[c.user]=true
		local team=if room.rules.Goal==1 then c.team else 0
		if room.rules.Goal~=0 then local name="team"..team r[name]=r[name] or {} r[name][c.user]=true end
		for j=i+1,#room.chairs do
			local d=room.chairs[j]
			if d.s then r["pair_"..math.min(c.id,d.id).."_"..math.max(c.id,d.id)]={[c.user]=true,[d.user]=true,first=c.s.player} end
		end
	end
	return r
end
-- One room is put in order by one thread. A change that comes meanwhile starts it once more.
function Talk.Seat(room)
	room.channels=room.channels or {}
	room.within=room.within or {}
	if room.seating then room.reseat=true return end
	room.seating=true
	task.spawn(function()
		repeat
			room.reseat=false
			local want=if room.closedTalk then {} else wanted(room)
			for name,who in want do
				local had=room.within[name]
				if not had then had={} room.within[name]=had end
				local x=channel(room,name)
				if who.first and not next(had) then pcall(function() x:SetDirectChatRequester(who.first) end) end
				for user in who do
					if user~="first" and not had[user] then
						local good,source=pcall(function() return x:AddUserAsync(user) end)
						if good then had[user]=source or true end
					end
				end
			end
			for name,had in room.within do
				for user,source in had do
					if not want[name] or not want[name][user] then had[user]=nil if type(source)~="boolean" then pcall(function() source:Destroy() end) end end
				end
				if not want[name] and room.channels[name] then room.channels[name]:Destroy() room.channels[name]=nil room.within[name]=nil end
			end
		until not room.reseat
		room.seating=false
	end)
end
function Talk.Close(room) room.closedTalk=true Talk.Seat(room) end
return Talk
