--!nocheck
-- How long a picture takes and how many properties it writes, screen by screen: luau -O2 --codegen speed.luau -a <width> <height> <months>.
local W,H,months=tonumber((...)),tonumber((select(2,...))),tonumber((select(3,...)))
local T=require("./Solo")(W,H,0,months)
local M,main=T.M,T.main
local worst=0
for _,hall in main:Rail() do
	for tab=0,#main.Halls[hall+1][4]-1 do
		main:OpenHall(hall,tab)
		local a=os.clock() main:Draw() local first=os.clock()-a
		local writes=M.writes
		a=os.clock() for _=1,3 do main:Draw() end local again=(os.clock()-a)/3
		local n=0 for _,p in main.panes do if not p.off then n+=p.n end end
		worst=math.max(worst,again)
		print(string.format("%-14s %d  first %4.1f ms, again %4.1f ms, %4d shapes, %d writes",main.Halls[hall+1][1],tab,first*1000,again*1000,n,(M.writes-writes)//3))
	end
end
print(string.format("slowest %.1f ms",worst*1000))
