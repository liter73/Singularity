--!nocheck
-- The client begins here: the screen, the pointer and the keys, sounds, the server, purchases and the talk. Everything that is drawn is in Main (Open.luau).
local Players=game:GetService("Players")
local Shared=game:GetService("ReplicatedStorage"):WaitForChild("Singularity")
local Input=game:GetService("UserInputService")
local GuiService=game:GetService("GuiService")
local StarterGui=game:GetService("StarterGui")
local Market=game:GetService("MarketplaceService")
local Social=game:GetService("SocialService")
local SoundService=game:GetService("SoundService")
local TextChat=game:GetService("TextChatService")
local Encoding=game:GetService("EncodingService")
local player=Players.LocalPlayer
local playerGui=player:WaitForChild("PlayerGui")
local Settings=require(Shared:WaitForChild("Settings"))

-- The table of languages is read later, so the very first words are here.
local locale=player.LocaleId
pcall(function() locale=game:GetService("LocalizationService").RobloxLocaleId end)
local opening=({
	ru={"Открываем студию…","Прежний сервер ещё записывает ваши партии. Обычно это занимает меньше минуты…"},
	es={"Abriendo el estudio…","El servidor anterior aún guarda tus partidas. Suele tardar menos de un minuto…"},
})[string.sub(string.lower(locale or "en"),1,2)] or {"Opening the studio…","The previous server is still writing your games. This usually takes less than a minute…"}

-- ---- the screen. The first words stand there before the game itself has been read.
local gui=Instance.new("ScreenGui")
gui.Name="Singularity" gui.ResetOnSpawn=false gui.AutoLocalize=false gui.ScreenInsets=Enum.ScreenInsets.None gui.ZIndexBehavior=Enum.ZIndexBehavior.Sibling
-- Everything stands on one sheet, which moves up when the keyboard of a phone would cover the line that is being typed.
local sheet=Instance.new("Frame")
sheet.Name="Sheet" sheet.Size=UDim2.fromScale(1,1) sheet.BackgroundTransparency=1 sheet.BorderSizePixel=0 sheet.Parent=gui
local back=Instance.new("Frame")
back.Name="Backing" back.Size=UDim2.fromScale(1,1) back.BackgroundColor3=Color3.fromRGB(28,33,39) back.BorderSizePixel=0 back.ZIndex=0 back.Parent=sheet
local function label(size,y,color,face,text)
	local t=Instance.new("TextLabel")
	t.BackgroundTransparency=1 t.Size=UDim2.new(1,-40,0,size*2) t.Position=UDim2.new(0,20,.5,y) t.TextSize=size t.TextColor3=color t.FontFace=face t.Text=text t.TextWrapped=true t.Parent=back
	return t
end
local roboto="rbxasset://fonts/families/Roboto.json"
local title=label(44,-70,Color3.fromRGB(208,138,92),Font.new(roboto,Enum.FontWeight.Bold),"Singularity")
local wait_=label(18,10,Color3.fromRGB(170,184,196),Font.new(roboto,Enum.FontWeight.Regular),opening[1])
gui.Parent=playerGui
pcall(function() playerGui.ScreenOrientation=Enum.ScreenOrientation.LandscapeSensor end)
pcall(function() GuiService.TouchControlsEnabled=false end)
task.spawn(function()
	for _=1,20 do if pcall(function() StarterGui:SetCoreGuiEnabled(Enum.CoreGuiType.All,false) StarterGui:SetCore("ResetButtonCallback",false) end) then break end task.wait(.5) end
end)
pcall(function() TextChat.ChatWindowConfiguration.Enabled=false TextChat.ChatInputBarConfiguration.Enabled=false end)
local camera=workspace.CurrentCamera
if camera then camera.CameraType=Enum.CameraType.Scriptable end

-- ---- sounds. Without files of the owner short sounds of Roblox stand in.
local spare={click={"clickfast.wav",.25},month={"electronicpingshort.wav",.12},ready={"electronicpingshort.wav",.5},record={"electronicpingshort.wav",.6},money={"electronicpingshort.wav",.4},bad={"bass.wav",.5},era={"electronicpingshort.wav",.6},win={"victory.wav",.6}}
local signals,music=Instance.new("SoundGroup"),Instance.new("SoundGroup")
signals.Name="Signals" music.Name="Music" signals.Parent=SoundService music.Parent=SoundService
local sounds,tunes={},{}
for name,own in spare do
	local x=Instance.new("Sound")
	local id=Settings.Sounds[name] or 0
	x.Name=name x.SoundGroup=signals
	x.SoundId=if id>0 then "rbxassetid://"..string.format("%.0f",id) else "rbxasset://sounds/"..own[1]
	x.Volume=if id>0 then .8 else own[2]
	x.Parent=signals
	sounds[name]=x
end
for i,id in Settings.Music do
	if id>0 then
		local x=Instance.new("Sound")
		x.Name="Tune"..i x.SoundGroup=music x.SoundId="rbxassetid://"..string.format("%.0f",id) x.Volume=.6 x.Parent=music
		tunes[#tunes+1]=x
	end
end
for i,x in tunes do x.Ended:Connect(function() task.wait(6) tunes[i%#tunes+1]:Play() end) end

-- ---- the server
local Ask,Wish,News=Shared:WaitForChild("Ask"),Shared:WaitForChild("Wish"),Shared:WaitForChild("News")
local listeners={}
local link={Music=#tunes>0,Locale=locale}
function link.Ask(kind,...)
	local got=table.pack(pcall(Ask.InvokeServer,Ask,kind,...))
	if not got[1] then return nil end
	return table.unpack(got,2,got.n)
end
function link.Fire(kind,...) Wish:FireServer(kind,...) end
function link.Heard(f) listeners[#listeners+1]=f end
function link.Levels(m,s) music.Volume=m signals.Volume=s end
function link.Sound(name) local x=sounds[name] if x then x:Play() end end
function link.Invite()
	task.spawn(function()
		local good,may=pcall(function() return Social:CanSendGameInviteAsync(player) end)
		if good and may then pcall(function() Social:PromptGameInvite(player) end) end
	end)
end
function link.Buy(kind,id)
	if id<=0 then return end
	pcall(function() if kind=="pass" then Market:PromptGamePassPurchase(player,id) else Market:PromptProductPurchase(player,id) end end)
end
function link.Prices(shop,done)
	task.spawn(function()
		local prices={}
		local function ask(id,kind) local good,info=pcall(function() return Market:GetProductInfoAsync(id,kind) end) if good and info.PriceInRobux then prices[id]=info.PriceInRobux end end
		for _,id in {shop.patron,shop.archive} do if id>0 then ask(id,Enum.InfoType.GamePass) end end
		for _,t in shop.tips do ask(t.id,Enum.InfoType.Product) end
		done(prices)
	end)
end

local Names=require(Shared:WaitForChild("Names"))
Names.On=not Settings.RealNames
local D,_,Paint=require(script.Parent:WaitForChild("Open"))(link)
local Main=D.Main
local main=Main.new()
main:Start(Settings.Version)
main:Deck(sheet)

-- ---- the talk. The channels of a room are made by the server, their names say who is in them.
local function mine() local p=main.party return if p and p.Room then p.Room.Chairs[p.Mine+1] else nil end
function link.Say(text,to)
	local p,me=main.party,mine()
	if not me then return end
	local name="Match_"..p.Room.Id.."_"..(if to==-1 then "all" elseif to==-2 then "team"..(if p.Room.Rules.Goal==1 then me.Team else 0) else "pair_"..math.min(me.Id,to).."_"..math.max(me.Id,to))
	task.spawn(function()
		local trouble="Сообщение не отправлено. Возможно, разговор ограничен настройками вашего аккаунта Roblox."
		local channel=TextChat:FindFirstChild(name)
		local good,sent=pcall(function() return channel:SendAsync(text) end)
		if not good or not sent or sent.Status~=Enum.TextChatMessageStatus.Success and sent.Status~=Enum.TextChatMessageStatus.Sending then main.note=trouble main:Wake() end
	end)
end
local signs={["&lt;"]="<",["&gt;"]=">",["&quot;"]='"',["&apos;"]="'",["&amp;"]="&"}
TextChat.MessageReceived:Connect(function(message)
	local p=main.party
	local source,channel=message.TextSource,message.TextChannel
	if not p or not p.Room or not source or not channel then return end
	local room,where=string.match(channel.Name,"^Match_(%d+)_(.+)$")
	if tonumber(room)~=p.Room.Id then return end
	for _,c in p.Room.Chairs do
		if c.User==source.UserId then
			local to=-1
			if string.sub(where,1,4)=="team" then to=-2
			elseif string.sub(where,1,4)=="pair" then local a,b=string.match(where,"pair_(%d+)_(%d+)") to=if tonumber(a)==c.Id then tonumber(b) else tonumber(a) end
			for _,f in listeners do f("talk",c.Id,to,c.Nick,(string.gsub(message.Text,"&%a+;",signs))) end
			return
		end
	end
end)

-- ---- the size of the screen and the places that Roblox takes for itself
local function measure()
	local size=back.AbsoluteSize
	if size.X<1 or size.Y<1 then return end
	main.W=size.X main.H=size.Y
	local left,right,wide,tall=0,0,0,0
	pcall(function()
		local all,safe=GuiService:GetInsetArea(Enum.ScreenInsets.None),GuiService:GetInsetArea(Enum.ScreenInsets.DeviceSafeInsets)
		left=math.max(0,safe.Min.X-all.Min.X) right=math.max(0,all.Max.X-safe.Max.X)
	end)
	pcall(function() local bar=GuiService.TopbarInset wide=bar.Min.X tall=bar.Max.Y end)
	main.inset={left=math.max(left,wide),right=right,top=0,height=tall,low=tall,safe=left}
	main:Wake()
end
back:GetPropertyChangedSignal("AbsoluteSize"):Connect(measure)
pcall(function() GuiService:GetPropertyChangedSignal("TopbarInset"):Connect(measure) end)
measure()
pcall(function() main.phoneLarge=GuiService.PreferredTextSize~=Enum.PreferredTextSize.Medium main.calm=GuiService.ReducedMotionEnabled end)

-- ---- the pointer, fingers and keys
local function at(input) local from=back.AbsolutePosition return input.Position.X-from.X,input.Position.Y-from.Y end
local finger,held
-- While a line is being typed in, Roblox calls every press its own: the one that ends the typing too. Such a press still belongs to the game,
-- unless it falls on a line to type in or on the buttons of Roblox at the top.
local released=-1
Input.TextBoxFocusReleased:Connect(function() released=os.clock() end)
local function ours(input)
	if not (Input:GetFocusedTextBox() or os.clock()-released<.1) or GuiService.MenuIsOpen then return false end
	local x,y=at(input)
	return not (x<main.inset.left and y<main.inset.height) and not Paint.over(input.Position.X,input.Position.Y)
end
Input.InputBegan:Connect(function(input,taken)
	if not main.ready then return end
	if taken and (input.UserInputType==Enum.UserInputType.Keyboard or not ours(input)) then return end
	local kind=input.UserInputType
	if kind==Enum.UserInputType.MouseButton1 then
		local x,y=at(input)
		held=true main:Down(x,y,false)
	elseif kind==Enum.UserInputType.Touch then
		if finger then return end
		finger=input
		local x,y=at(input)
		main:Down(x,y,true)
	elseif kind==Enum.UserInputType.Keyboard then main:Key(input.KeyCode.Name) end
end)
Input.InputChanged:Connect(function(input,taken)
	if not main.ready then return end
	local kind=input.UserInputType
	if kind==Enum.UserInputType.MouseMovement then local x,y=at(input) main:Move(x,y)
	elseif kind==Enum.UserInputType.Touch then if input==finger then local x,y=at(input) main:Move(x,y) end
	elseif kind==Enum.UserInputType.MouseWheel and not taken then main:Wheel(input.Position.Z) end
end)
local function up(input) local x,y=at(input) main:Up(x,y) end
Input.InputEnded:Connect(function(input)
	local kind=input.UserInputType
	if kind==Enum.UserInputType.MouseButton1 and held then held=false up(input)
	elseif input==finger then finger=nil up(input) end
end)
Input.TouchPinch:Connect(function(_,scale,_,state) if main.ready and main.phone then main:Pinch(scale,state==Enum.UserInputState.Begin) end end)
Input.WindowFocusReleased:Connect(function() if held then held=false main.slide=nil main.haul=nil main.hold=nil main:Wake() end end)

-- ---- lines to type in
Paint.changed=function() main:Wake() end
Paint.asked=function() main:Wake() end
Paint.typing=function(name) main.typing=name main:Wake() end
Paint.typed=function(name,enter)
	if main.typing==name then main.typing="" end
	if enter then main:Work("act",enter) end
	main:Wake()
end
Paint.measure()

local function lift()
	local up=0
	pcall(function()
		local box=Input:GetFocusedTextBox()
		if box and Input.OnScreenKeyboardVisible then
			local low=box.AbsolutePosition.Y+box.AbsoluteSize.Y-sheet.AbsolutePosition.Y
			up=math.max(0,low+14-(Input.OnScreenKeyboardPosition.Y-gui.AbsolutePosition.Y))
		end
	end)
	sheet.Position=UDim2.fromOffset(0,-up)
end
for _,name in {"OnScreenKeyboardVisible","OnScreenKeyboardPosition"} do pcall(function() Input:GetPropertyChangedSignal(name):Connect(function() task.defer(lift) end) end) end
Input.TextBoxFocused:Connect(function() task.delay(.25,lift) end)
Input.TextBoxFocusReleased:Connect(function() task.defer(lift) end)

-- ---- begin
local begun=false
News.OnClientEvent:Connect(function(kind,...)
	if kind=="world" then
		local seq,seat,b=...
		for _,f in listeners do f("world",seq,seat,Encoding:DecompressBuffer(b,Enum.CompressionAlgorithm.Zstd)) end
		return
	elseif kind=="begin" then
		if begun then return end
		begun=true
		main:OpenSettings((...))
		main.ready=true
		main:Welcome()
		title:Destroy() wait_:Destroy()
		if tunes[1] then tunes[1]:Play() end
		main:Work("act",function() main:Recall() end)
		main:Wake()
		return
	end
	for _,f in listeners do f(kind,...) end
end)
link.Fire("hello")
task.delay(8,function() if not begun then wait_.Text=opening[2] end end)
game:GetService("RunService").RenderStepped:Connect(function(dt) main:Tick(math.min(dt,.25)) end)
