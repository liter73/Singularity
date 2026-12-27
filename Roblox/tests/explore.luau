--!nocheck
-- Goes through all screens and presses buttons at random, on a computer and on a phone, and complains about every error:
-- luau explore.luau -a <width> <height> <mode> <months> <seed> <presses>
local W,H,mode,months,seed,count=tonumber((...)),tonumber((select(2,...))),tonumber((select(3,...))),tonumber((select(4,...))),tonumber((select(5,...))),tonumber((select(6,...)))
local T=require("./Solo")(W,H,mode,months)
local M,main,draw=T.M,T.main,T.draw
local phone=W<1000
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
print(string.format("%dx%d, start %d: %d tabs, %d presses of %d different buttons, month %d, no errors",W,H,mode,tabs,count,pressed,main.g and main.g.Month or -1))
