--!nocheck
-- Shows screens without a server: luau look.luau -a <width> <height> <mode> <months> <step;step;…> [language]. A step is the name of a button,
-- "=hall/tab", "@x,y" for the pointer, "~" for a touch screen, "!" writes down the picture.
local W,H,mode,months,steps=tonumber((...)),tonumber((select(2,...))),tonumber((select(3,...))),tonumber((select(4,...))),select(5,...) or "!"
local T=require("./Solo")(W,H,mode,months,nil,select(6,...))
local M,main,gui,draw,press=T.M,T.main,T.gui,T.draw,T.press
local Picture=require("./Picture")
for step in string.gmatch(steps,"[^;]+") do
	if step=="!" then
		local parts={}
		local n=Picture.of(gui,function(s) parts[#parts+1]=s end)
		print("<!--"..n.." objects, "..#parts.." parts-->")
		print(table.concat(parts,"\n"))
	elseif string.sub(step,1,1)=="=" then local a,b=string.match(step,"=(%d+)/(%d+)") main:OpenHall(tonumber(a),tonumber(b)) main:Wake() draw()
	elseif string.sub(step,1,1)=="@" then local x,y=string.match(step,"@([%d%.]+),([%d%.]+)") main:Move(tonumber(x),tonumber(y)) draw()
	elseif step=="dark" then main:UseTheme(true) main:Wake() draw()
	else press(step) end
end
if #M.errors>0 then error("There were errors") end
