--!nocheck
-- The real server and the real client together, one player with a screen and others who only answer: luau game.luau -a <part>.
-- Parts: solo, finish, match, table, shop, storage. A screen of another size: -a <part> <place> <width> <height>.
local W=require("./World")
local M=W.M
local part=(...)
local Shared,Client=M.game:GetService("ReplicatedStorage").Singularity,M.game:GetService("StarterPlayer").Singularity
local Players=M.game:GetService("Players")
local Settings=M.require(Shared.Settings)
if part=="shop" then
	Settings.Patron=11 Settings.Archive=12 Settings.Badges={Finish=21,First=22,Match=23}
	for i,t in Settings.Tips do t.id=30+i end
end
local wide,tall=tonumber((select(3,...))),tonumber((select(4,...)))
if wide then M.screen=M.Vector2.new(wide,tall) end
local checks=0
local function check(good,what) checks+=1 if not good then error("FAILED: "..what,2) end end
local function same(a,b,what) check(a==b,what..": "..tostring(a).." instead of "..tostring(b)) end
local function fine() for i=#M.errors,1,-1 do if string.find(M.errors[i],"Storage is down",1,true) then table.remove(M.errors,i) end end end -- told on purpose
local function run(s) M.run(s) fine() if #M.errors>0 then error("Errors: "..M.errors[1]) end end
local function till(f,most,what) local left=most or 20 while not f() do if left<=0 then error("Too long: "..what,2) end run(.1) left-=.1 end end

local me=W.player(101,"Мария")
Players._p.LocalPlayer=me
M.require(M.scripts["server/Main.server"])
local News,Ask,Wish=Shared.News,Shared.Ask,Shared.Wish
local main,D
local function client(waits)
	local open=M.require(Client.Open)
	M.replace(Client.Open,function(link)
		local d,r,p,n=open(link)
		D=d
		local make=d.Main.new
		d.Main.new=function(...) main=make(...) return main end
		return d,r,p,n
	end)
	W.join(me)
	M.require(M.scripts["client/Main.client"])
	if not waits then till(function() return main and main.ready end,20,"the client begins") end
end
local function press(name)
	run(.1)
	for at=#main.named,1,-1 do
		local q=main.named[at]
		local pane=q[3] or main.panes.all
		if q[2]==name and not pane.off then
			local c=q[1]:GetCenter()
			if main.phone then main:Keep(pane.name,c.X-pane.w/pane.scale/2,c.Y-pane.h/pane.scale/2) end
			local x,y=(c.X-pane.left)*pane.scale+pane.x,(c.Y-pane.top)*pane.scale+pane.y
			x,y=math.clamp(x,pane.x+1,pane.x+pane.w-1),math.clamp(y,pane.y+1,pane.y+pane.h-1)
			local input={UserInputType=M.Enum.UserInputType.MouseButton1,Position=M.Vector2.new(x,y)}
			local service=M.game:GetService("UserInputService")
			-- Roblox calls a press its own while a line is being typed in, and ends the typing with it.
			local box=M.focused
			service.InputBegan:Fire(input,box~=nil) if box then box:ReleaseFocus() end service.InputEnded:Fire(input,false)
			run(.1)
			till(function() return not main.working end,30,"work after «"..name.."»")
			run(.1)
			return
		end
	end
	local all={} for i,q in main.named do all[i]=q[2] end
	error("No button «"..name.."»: "..table.concat(all," | "),2)
end
-- Both sides have the same world.
local function agree(world,what)
	local S,Codec,R=M.require(Shared.Rules.Shape),M.require(Shared.Codec),M.require(Shared.Kernel)
	local a,b=Codec.mirror(world,S,R):Begin(),Codec.mirror(main.world,S,R)
	local seat=main.world.Seat main.world.Seat=0
	local c=b:Begin()
	main.world.Seat=seat
	check(buffer.tostring(a)==buffer.tostring(c),what..": the worlds differ")
end
-- A player without a screen: keeps the last message of every kind and a copy of the world.
local function guest(id,name)
	local p=W.player(id,name)
	local g={player=p,last={},signs={},talk={}}
	local S,Codec=M.require(Shared.Rules.Shape),M.require(Shared.Codec)
	p.news=function(kind,...)
		g.last[kind]={...}
		if kind=="sign" then g.signs[#g.signs+1]=(...) end
		if kind=="world" then local seq,seat,b=... g.reader=Codec.reader(D,S) g.world=g.reader:Apply(M.game:GetService("EncodingService"):DecompressBuffer(b)) g.seat=seat g.seq=seq
		elseif kind=="patch" then local seq,b=... if g.reader then g.reader:Apply(b) end g.seq=seq end
	end
	p.hears=function(m) g.talk[#g.talk+1]=m.Text end
	function g.wish(...) Wish.OnServerEvent:Fire(p,table.unpack(W.copy({...}))) end
	function g.ask(...) local a,got={...},nil M.spawn(function() got=table.pack(W.invoke(Ask,p,table.unpack(a))) end) till(function() return got~=nil end,40,"an answer to "..tostring(a[1])) return table.unpack(got,1,got.n) end
	W.join(p)
	g.wish("hello")
	till(function() return g.last.begin~=nil end,20,"a guest begins")
	return g
end
local function stored(name) for k,v in W.store["Worlds_1"] or {} do if k==name then return v end end return nil end
local profile=function(id) return W.store["Profiles_1"]["u"..id] end

-- luau game.luau -a <part> <place> writes the picture of that place instead of going on.
local place=select(2,...)
local function picture(name)
	if place~=name then return end
	main.nextDraw=0 main:Wake() run(.1)
	local lines={} require("./Picture").of(M.game:GetService("Players").LocalPlayer.PlayerGui.Singularity,function(l) lines[#lines+1]=l end)
	print(table.concat(lines,"\n"))
	error("-- the picture is ready")
end
local parts={}
function parts.solo()
	client()
	check(main.opening and main.page==0,"the menu is open")
	press("Одиночная игра")
	main.nameDraft="Плохое слово"
	main.codeDraft="" main:TellCode()
	press("Начать")
	check(main.opening and D.Main.trouble~=nil,"a bad name is refused")
	main.nameDraft="Северный ветер"
	local field
	local function look(o) for _,c in o._kids do if c._class=="TextBox" and c.Visible then field=field or c end look(c) end end
	run(.1) look(M.game:GetService("Players").LocalPlayer.PlayerGui)
	check(field,"a line for the name") field:CaptureFocus()
	press("Начать")
	check(not main.opening and main.g~=nil,"the campaign has begun")
	same(main.g:Me().Name,"Северный ветер","the name")
	till(function() return stored("u101/0")~=nil end,20,"the first record")
	-- An order through the real screen code, a month, an order with a filtered name.
	local us=main.g:Me()
	main:Work("act",function() main.answer=main:Go(function() return "Rent",us,5 end) end)
	run(1)
	check(main.answer~=nil,"an answer to an order")
	for _=1,3 do local month=main.g.Month main:NextMonth() till(function() return main.g.Month>month and not main.stepping end,30,"a month") end
	same(main.g.Month,3,"three months")
	main:Work("act",function() main.answer=main:Go(function() return "Rename",us,"Плохое" end) end)
	run(1)
	same(main.answer,false,"a bad studio name") check(main.refused~=nil,"the reason is told")
	main:Work("act",function() main.answer=main:Go(function() return "Rename",us,"Южный ветер" end) end)
	run(1)
	same(main.g:Me().Name,"Южный ветер","the new name")
	local cash,month=main.g:Me().Cash,main.g.Month
	-- The player leaves, the record is read by the next visit.
	W.leave(me)
	till(function() return profile(101).lock==nil end,30,"the profile is free")
	same(profile(101).cards["0"].Name,"Южный ветер","the card") same(profile(101).cards["0"].Month,month,"the month on the card")
	check(type(profile(101).settings)=="table","settings are kept")
	local back=guest(101,"Мария")
	local good,seq=back.ask("load",0)
	check(good and seq==back.seq,"the campaign opens again")
	same(back.world:Me().Cash,cash,"the money") same(back.world.Month,month,"the month")
	-- To the last month: the list of campaigns, the board.
	local a=os.clock()
	while not back.world:Over() do if os.clock()-a>45 then break end check(back.ask("step"),"a step at month "..back.world.Month) end
	print("month "..back.world.Month..", steps took "..math.floor((os.clock()-a)*1000/(back.world.Month-month)).." ms each")
	same(back.ask("erase",0),true,"erased") run(2)
	check(stored("u101/0")==nil and profile(101).cards["0"]==nil,"nothing is left")
end
function parts.finish()
	client()
	-- A campaign that has nearly ended: only its last months are played.
	local b=guest(5,"Борис")
	local w=D.World.Create5(73,"Долгая",D.Starts.Of(4).Purses[1],"CA",4)
	w.Studios[1].Away=true
	local a=os.clock()
	for _=1,30 do w:Step() end
	w.Month=D.Dates.Last-1
	local S,Codec,R=M.require(Shared.Rules.Shape),M.require(Shared.Codec),M.require(Shared.Kernel)
	local E=M.game:GetService("EncodingService")
	w.Studios[1].Away=false
	W.store["Worlds_1"]["u5/2"]={v=1,d=buffer.tostring(E:Base64Encode(E:CompressBuffer(Codec.pack(Codec.mirror(w,S,R),false))))}
	check(b.ask("load",2),"an old record opens")
	check(b.ask("step"),"the last month") check(b.world:Over(),"it is over")
	run(3)
	local p=b.last.profile[1]
	same(#p.pasts,1,"one finished campaign") check(D.Epilogue.Read(p.pasts[1].Line)~=nil,"its line can be read")
	same(b.ask("step"),false,"no month after the end")
	if not p.pasts[1].Closed and p.pasts[1].Stake>0 then
		check(W.boards["Best_4"]["5"]~=nil,"the board has it")
		b.wish("best",4) run(1)
		same(b.last.best[2][1].Name,"Борис","the first on the board") same(b.last.best[2][1].Own,true,"own line")
	end
	same(b.ask("load",3),false,"no such place") same(b.ask("load","x"),false,"nonsense") same(b.ask("nonsense"),nil,"an unknown question")
end
function parts.table()
	client()
	local a,b=guest(1,"Анна"),guest(2,"Борис")
	press("Сетевая игра") press("Открыть комнату")
	check(main.party and main.party.Room and main.party.Stand==2,"at the table") check(main.party.Leads,"the host")
	run(1)
	same(#a.last.rooms[1],1,"the room is in the list")
	local id=a.last.rooms[1][1].Id
	check(a.ask("join",id,"Студия Анны","TX"),"Anna sits down")
	check(b.ask("join",id,"Студия Анны","XX"),"Boris sits down")
	local chairs=main.party.Room.Chairs
	same(#chairs,3,"three chairs") check(chairs[3].Studio~="Студия Анны","two studios have two names") same(chairs[3].Home,"CA","an unknown state")
	same(main.party:BeginBlock(),"Ждём, пока все нажмут «Готов»","not ready")
	a.wish("wish","Плохая студия","NY",1,true) run(1)
	same(main.party.Room.Chairs[2].Studio~="Плохая студия",true,"a bad name is not shown") check(a.last.say~=nil,"and she is told why") same(main.party.Room.Chairs[2].Home,"NY","the state")
	a.wish("rules",M.require(Shared.Kernel).bare(D.Charter.new())) a.wish("kick",0) a.wish("begin") a.wish("team",0,1) run(.5)
	same(main.party.Room.Playing,false,"only the host decides") same(main.party.Room.Chairs[1].Team,0,"her wishes change nothing")
	-- The talk goes through channels.
	run(1)
	main.link.Say("Привет",-1) run(.5)
	same(a.talk[1],"Привет","Anna hears") local function lines() local r={} for _,q in main.party.Talk do if q.From>=0 then r[#r+1]=q end end return r end same(#lines(),1,"the own line is seen")
	main.link.Say("Только Анне",main.party.Room.Chairs[2].Id) run(.5)
	same(a.talk[2],"Только Анне","a private line") same(#b.talk,1,"Boris does not hear it") same(lines()[2].To,main.party.Room.Chairs[2].Id,"to whom")
	picture("room")
	-- The host closes the door and leaves: the next one leads.
	main.party:SetClosed(true) run(1)
	local c=guest(3,"Вера")
	local good,why=c.ask("join",id,"","CA")
	same(good,false,"only for friends") W.friends={["3:101"]=true}
	check(c.ask("join",id,"","CA"),"a friend may")
	main.party:Kick(3) run(.5)
	same(#main.party.Room.Chairs,3,"Vera is gone") same(select(1,c.ask("join",id,"","CA")),false,"and may not come back")
	press("Выйти") press("Точно выйти?") run(1)
	check(main.party==nil and main.opening,"back in the menu")
	same(a.last.room[1].Host,0,"Anna leads now") same(#a.last.room[1].Chairs,2,"two are left")
	W.leave(a.player) run(1) W.leave(b.player) run(2)
	same(#main.rooms,0,"an empty room disappears")
end
function parts.match()
	client()
	local a,b=guest(1,"Анна"),guest(2,"Борис")
	local rules=D.Charter.new() rules.Seconds=20 rules.Prepare=20 rules.Absent=1
	check(a.ask("open","Первая","CA",M.require(Shared.Kernel).bare(rules),false),"a room") run(1)
	press("Сетевая игра") press("Комната: "..main.rooms[1].Title)
	check(b.ask("join",1,"Третья","NV"),"Boris")
	press("Готов") b.wish("wish","Третья","NV",0,true) run(1)
	a.wish("begin")
	till(function() return main:Online() end,20,"the match begins")
	same(main.world.Seat,1,"my seat") same(#main.world.Match.Nicks,3,"three players") check(main.world.Studios[1].Human,"people")
	till(function() return main.world.Month==1 end,30,"the first month by the clock")
	run(.3) agree(a.world,"after a month")
	a.wish("ready",true,1) b.wish("ready",true,1) main.party:SetReady(true)
	local from=M.now
	till(function() return main.world.Month==2 end,15,"a month when all are ready") check(M.now-from<12,"it came early")
	-- Orders of two players at the same time.
	local us=main:Us()
	main:Work("act",function() main.answer=main:Go(function() return "Rent",us,3 end) end)
	b.wish("nonsense") b.ask("do","Rent",{{v=2}})
	till(function() return main.answer~=nil end,10,"the order")
	run(.5) agree(a.world,"after orders") agree(b.world,"after orders")
	same(select(1,b.ask("do","Rent",{{v="x"}})),false,"nonsense in an order") same(select(1,b.ask("do","Step",{})),false,"not an order")
	-- A pause belongs to who asked for it.
	b.wish("halt",true) run(1) same(main.party.Halted,2,"Boris has stopped the clock")
	local left=main.party.Left run(2) same(main.party.Left,left,"the clock stands")
	main:OpenHall(8,0) picture("players") main:OpenHall(8,3) picture("talk") main:OpenHall(0) picture("match")
	b.wish("halt",false) run(.5) same(main.party.Halted,-1,"it goes on")
	-- Boris loses the connection: all wait for him, then he comes back to the same studio.
	W.leave(b.player) run(1)
	check(main.party.Waiting,"everybody waits")
	till(function() return profile(2).lock==nil end,20,"his profile is free")
	local b2=guest(2,"Борис")
	same(b2.last.rooms[1][1].Mine,true,"his place is kept") check(b2.ask("join",1,"","CA"),"he is back")
	run(1) same(b2.seat,2,"the same seat") same(main.party.Halted,-1,"nobody waits any more") agree(b2.world,"after coming back") check(table.find(b2.signs,4)~=nil,"the match begins for him")
	-- The host goes for good: autopilot, another host, a free place for a stranger.
	a.wish("quit") run(1)
	same(main.party.Room.Host,1,"I lead now") same(main.world.Studios[1].Away,true,"autopilot")
	main.party:Free(0) run(1)
	local c=guest(4,"Глеб")
	check(c.ask("join",1,"","CA"),"a stranger takes the place") run(.5) same(c.seat,0,"the first seat") same(main.world.Studios[1].Away,false,"a player again") agree(c.world,"the newcomer")
	-- The end and a new table.
	local month=main.world.Month
	main.party:SetReady(true) b2.wish("ready",true,month) c.wish("ready",true,month)
	till(function() return main.world.Month==month+1 end,20,"one more month")
	main.party:Again() till(function() return main.party.Stand==2 and main.opening end,10,"at the table again")
	same(#main.party.Room.Chairs,3,"the same people")
	main:QuitParty() run(1) W.leave(b2.player) W.leave(c.player) run(2) same(#main.rooms,0,"the room is gone")
end
function parts.shop()
	W.boards["Thanks"]={["55"]=900}
	client() run(2)
	same(#main.thanks,1,"the board") same(main.thanks[1].Name,"user55","names of players who are away")
	press("Магазин")
	check(main.prices and main.prices[11]==25,"prices are known")
	picture("shop")
	press("Купить за 25 R$") check(W.asked and W.asked[2]==12 or W.asked[2]==11,"the window of Roblox")
	same(main.patron,false,"nothing is given before it is paid")
	W.market.PromptGamePassPurchaseFinished:Fire(me,12,false) run(.5) same(main.slots,3,"a refused purchase")
	W.market.PromptGamePassPurchaseFinished:Fire(me,12,true) run(.5) same(main.slots,8,"the archive")
	W.market.PromptGamePassPurchaseFinished:Fire(me,11,true) run(.5) same(main.patron,true,"the patron")
	local give=W.market._p.ProcessReceipt
	local grant,later=M.Enum.ProductPurchaseDecision.PurchaseGranted,M.Enum.ProductPurchaseDecision.NotProcessedYet
	local answer
	local function pay(id,product,who,sum) answer=nil M.spawn(function() answer=give({PlayerId=who or 101,ProductId=product,PurchaseId=id,CurrencySpent=sum or 50}) end) till(function() return answer~=nil end,60,"a receipt") return answer end
	same(pay("a",31),grant,"thanks") same(pay("a",31),grant,"the same receipt again") run(1)
	same(profile(101).sum,50,"counted once") same(W.boards.Thanks["101"],50,"on the board")
	same(pay("b",99),later,"an unknown product") same(pay("c",31,777),later,"a player who is not here")
	W.broken=true same(pay("d",32),later,"no storage, no receipt") W.broken=false
	same(pay("d",32),grant,"later it works") run(1) same(profile(101).sum,100,"and is counted once")
	press("Настройки") check(#main.named>0,"settings")
end
function parts.storage()
	-- Another server still holds the profile.
	W.store["Profiles_1"].u101={v=1,cards={},pasts={},sum=0,receipts={},lock={job="other",at=M.os.time()}}
	client(true)
	run(12) check(not main.ready,"it waits for the other server")
	W.store["Profiles_1"].u101.lock=nil
	till(function() return main.ready end,20,"then it opens") same(profile(101).lock.job,"job-1","the mark")
	press("Одиночная игра") press("Начать")
	till(function() return stored("u101/0")~=nil end,20,"a record")
	-- Records by the clock, and a failure that is told.
	main:NextMonth() till(function() return main.g.Month==1 and not main.stepping end,30,"a month")
	local calls=W.calls run(170) check(W.calls>calls,"a record by the clock") check(profile(101).cards["0"].Month==1,"with the month")
	-- Somebody else has taken the profile: this server writes nothing more.
	W.store["Profiles_1"].u101.lock={job="other",at=M.os.time()}
	local before=stored("u101/0").d
	main:NextMonth() till(function() return main.g.Month==2 and not main.stepping end,30,"a month")
	till(function() return me.kicked~=false end,200,"the player is sent to the right server") run(5)
	same(stored("u101/0").d,before,"the record of the other server stands") same(profile(101).lock.job,"other","its mark too")
	-- No storage at all: the game still works.
	W.broken=true
	local g=guest(9,"Дина")
	same(g.last.saved[2],true,"the trouble is told")
	W.broken=false
	local code=D.Codes.Write(D.Codes_Key.new(0,1,77))
	check(g.ask("new",0,code,""),"a campaign without storage") check(g.ask("step"),"a month")
	-- The server stops: everything is written down.
	local h=guest(10,"Егор")
	check(h.ask("new",1,code,"Егорушка"),"a campaign") check(h.ask("step"),"a month")
	local done=false M.spawn(function() W.closing() done=true end)
	till(function() return done end,30,"the server stops")
	same(profile(10).cards["1"].Month,1,"the last month is there") same(profile(10).lock,nil,"the profile is free") check(stored("u10/1")~=nil,"the world too")
end
if not parts[part] then error("No part "..tostring(part)) end
parts[part]()
if #M.errors>0 then error("Errors: "..M.errors[1]) end
print(part..": "..checks.." checks passed")
