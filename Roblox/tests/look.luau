--!nocheck
-- Shows screens without a server: luau look.luau -a <width> <height> <mode> <months> <step;step;…>. A step is the name of a button,
-- "=hall/tab", "@x,y" for the pointer, "~" for a touch screen, "!" writes down the picture.
local M=require("./Mock")
local Picture=require("./Picture")
local W,H,mode,months,steps=tonumber((...)),tonumber((select(2,...))),tonumber((select(3,...))),tonumber((select(4,...))),select(5,...) or "!"
local Shared,Client=M.game:GetService("ReplicatedStorage").Singularity,M.game:GetService("StarterPlayer").Singularity
local Kernel,Codec=M.require(Shared.Kernel),M.require(Shared.Codec)
local game_,mirror,seq,orders
local hear
local link={Levels=function() end,Sound=function() end,Prices=function() end,Buy=function() end,Invite=function() end,Say=function() end,Heard=function(f) hear=f end,Fire=function() end}
local D,R,Paint,Names=M.require(Client.Open)(link)
local S=M.require(Shared.Rules.Shape)
orders=M.require(Shared.Orders)(D,S,R)
local function begin(w) game_=w w.Studios[1].Away=false mirror=Codec.mirror(w,S,R) seq=(seq or 0)+1 hear("world",seq,0,mirror:Begin()) end
function link.Ask(kind,a,b,c)
	if kind=="do" then local good=orders.Run(game_,0,a,b) seq+=1 hear("patch",seq,mirror:Changes()) return good,seq
	elseif kind=="step" then game_:Step() seq+=1 hear("patch",seq,mirror:Changes()) return true,seq
	elseif kind=="new" then local k=D.Codes.Read(b) begin(D.World.Create2(k,if c=="" then "Ваша студия" else c)) return true,seq end
	return false
end
local gui=M.Instance.new("ScreenGui")
local back=M.Instance.new("Frame",gui) back.Name="Backing" back.Size={X={Scale=1,Offset=0},Y={Scale=1,Offset=0}}
local main=D.Main.new()
main:Start("5.2")
main:Deck(gui)
main.W=W main.H=H main.ready=true
if W<1000 then main.inset={left=60,right=20,top=0,height=48,low=48,safe=20} end
hear("profile",{slots=3,cards={},pasts={},patron=false,archive=false})
main:OpenSettings(nil)
main:Welcome()
if months>=0 then
	local w=D.World.Create5(73,"Ваша студия",D.Starts.Of(mode).Purses[2],"CA",mode)
	w.Studios[1].Away=true
	for _=1,months do w:Step() end
	begin(w)
	main:BeginStudio(main.world)
	main:ReadCards()
end
local function draw() M.run(.05) main.nextDraw=0 main.dirty=true main:Tick(1/60) end
main.calm=true
draw()
local function press(name)
	for at=#main.named,1,-1 do
		local q=main.named[at]
		if q[2]==name then
			local c=q[1]:GetCenter()
			local pane=q[3] or main.panes.all
			local x,y=(c.X-pane.left)*pane.scale+pane.x,(c.Y-pane.top)*pane.scale+pane.y
			if W<1000 and not pane:Holds(x,y) then main:Keep(pane.name,c.X-pane.w/pane.scale/2,c.Y-pane.h/pane.scale/2) x,y=(c.X-pane.left)*pane.scale+pane.x,(c.Y-pane.top)*pane.scale+pane.y end
			main:Down(x,y,W<1000) main:Up(x,y)
			draw()
			return
		end
	end
	local all={} for i,q in main.named do all[i]=q[2] end
	error("No button «"..name.."»: "..table.concat(all," | "))
end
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
