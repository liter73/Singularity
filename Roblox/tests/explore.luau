--!nocheck
-- Goes through all screens and presses buttons at random, on a computer and on a phone, and complains about every error:
-- luau explore.luau -a <width> <height> <mode> <months> <seed> <presses> <language>
-- In another language it also looks for Russian letters on the screen and for texts that were cut off much more often than in Russian.
local W,H,mode,months,seed,count=tonumber((...)),tonumber((select(2,...))),tonumber((select(3,...))),tonumber((select(4,...))),tonumber((select(5,...))),tonumber((select(6,...)))
local T=require("./Solo")(W,H,mode,months,nil,select(7,...) or "ru")
local M,main,draw=T.M,T.main,T.draw
local phone=W<1000
local locale,dump=select(7,...) or "ru",select(8,...)
local seen,russian,cut={},{},{}
do
	local Layer=getmetatable(main.panes.all).__index
	local text,entry=Layer.Text,Layer.Entry
	function Layer:Text(face,t,...)
		if not seen[t] then
			seen[t]=true
			if string.find(t,"…$") then cut[#cut+1]=t end
			if locale~="ru" and string.find(t,"[\208\209]") and t~="Русский" and t~="Язык / Language" then russian[#russian+1]=t end
		end
		return text(self,face,t,...)
	end
	if dump then
		local shown=T.D.Main.Speak
		local had={}
		function T.D.Main.Speak(t) local r=shown(t) if r~=t and not had[t] then had[t]=true print("=\t"..t.."\t"..r) end return r end
	end
end
math.randomseed(seed)
local last=""
local function fine() if #M.errors>0 then error("After "..last) end end
-- Explanations of everything that can be pressed on the screen.
local function hints()
	if phone then return end
	local all=table.clone(main.named)
	for _=1,math.min(4,#all) do
		local q=all[math.random(#all)]
		local c,pane=q[1]:GetCenter(),q[3] or main.panes.all
		main:Move((c.X-pane.left)*pane.scale+pane.x,(c.Y-pane.top)*pane.scale+pane.y)
		draw() fine()
	end
end
local tabs=0
for _,hall in if main.g then main:Rail() else {} do
	for tab=0,#main.Halls[hall+1][4]-1 do
		last="hall "..hall.."/"..tab
		main:OpenHall(hall,tab) draw() fine() hints() tabs+=1
	end
end
if main.g then main:OpenHall(0) draw() end
local tried,pressed={},0
for i=1,count do
	-- Buttons that were never pressed come first.
	local fresh,all={},{}
	for _,q in main.named do
		local pane=q[3] or main.panes.all
		if pane.off or pane.w<4 or string.find(q[2],"Удалить",1,true) then continue end
		all[#all+1]=q[2]
		if not tried[q[2]] then fresh[#fresh+1]=q[2] end
	end
	if #all==0 then error("Nothing to press after "..last) end
	local from=if #fresh>0 and math.random()<.85 then fresh else all
	local name=from[math.random(#from)]
	last="press "..i.." «"..name.."»"
	if not tried[name] then tried[name]=true pressed+=1 end
	T.press(name) fine()
	if i%9==0 then last="hall" main.telling=nil main.menu=false main.settings=false main.guide=false main.launching=nil main.opening=main.g==nil if not main.opening then local halls=main:Rail() local h=halls[math.random(#halls)] main:OpenHall(h,math.random(0,#main.Halls[h+1][4]-1)) end draw() fine() hints() end
	if i%25==0 and main.g and not main.opening then last="month" main:NextMonth() for _=1,30 do draw() end fine() end
end
if dump then for _,t in russian do print("?\t"..t) end for _,t in cut do print("…\t"..t) end
elseif #russian>0 then error(#russian.." texts are not translated: "..table.concat(russian," | ",1,math.min(20,#russian))) end
print(string.format("%dx%d, start %d: %d tabs, %d presses of %d different buttons, month %d, %s, %d texts, %d cut off, no errors",W,H,mode,tabs,count,pressed,main.g and main.g.Month or -1,locale,(function() local n=0 for _ in seen do n+=1 end return n end)(),#cut))
