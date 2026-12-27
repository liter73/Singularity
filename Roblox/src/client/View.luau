-- Small single-column layout below 720px. Wide screens use a fixed sidebar.
-- All glyph colours originate here. The selected fill has its own foreground.
local View={}
local function object(class,parent,props)
    local x=Instance.new(class)
    for k,v in pairs(props) do x[k]=v end
    x.Parent=parent
    return x
end
local function round(x,r)
    object("UICorner",x,{CornerRadius=UDim.new(0,r or 9)})
end
local function theme(dark,gold)
    local color=Color3.fromHex
    return {
        paper=color(dark and "10161C" or "EDF1F4"),panel=color(dark and "1B242D" or "FFFFFF"),
        ink=color(dark and "F0F5F8" or "16232C"),dim=color(dark and "B4C4D1" or "465766"),
        raised=color(dark and "2A3744" or "DFE7ED"),accent=color(gold and (dark and "FFDC8C" or "805307")
            or (dark and "83E3CE" or "006652")),onAccent=color(dark and "102126" or "FFFFFF"),
        warn=color(dark and "FFB398" or "992F15"),
    }
end

function View.open(player)
    local gui=object("ScreenGui",player:WaitForChild("PlayerGui"),{
        Name="Singularity",ResetOnSpawn=false,ScreenInsets=Enum.ScreenInsets.CoreUISafeInsets,
        ZIndexBehavior=Enum.ZIndexBehavior.Sibling,DisplayOrder=5})
    local root=object("Frame",gui,{Size=UDim2.fromScale(1,1),BorderSizePixel=0})
    local function list(horizontal)
        local f=object("ScrollingFrame",root,{BackgroundTransparency=1,BorderSizePixel=0,
            CanvasSize=UDim2.new(),AutomaticCanvasSize=horizontal and Enum.AutomaticSize.X or Enum.AutomaticSize.Y,
            ScrollingDirection=horizontal and Enum.ScrollingDirection.X or Enum.ScrollingDirection.Y,ScrollBarThickness=4})
        object("UIListLayout",f,{FillDirection=horizontal and Enum.FillDirection.Horizontal or Enum.FillDirection.Vertical,
            SortOrder=Enum.SortOrder.LayoutOrder,Padding=UDim.new(0,7)})
        return f
    end
    local body,rail,top,controls=list(false),list(false),list(true),list(true)
    local ui={root=root,body=body}
    local palette,order,small
    local function clear(f)
        for _,x in ipairs(f:GetChildren()) do if x:IsA("GuiObject") then x:Destroy() end end
    end
    function ui.begin(dark,gold,reset)
        palette=theme(dark,gold)
        ui.colors=palette
        root.BackgroundColor3=palette.paper
        order=0
        local width=root.AbsoluteSize.X
        small=width<720 or root.AbsoluteSize.Y<470
        local side=small and 0 or 174
        local left=math.max(10,math.floor((width-1190)/2))
        local pad=2*left
        clear(body) clear(rail) clear(controls) clear(top)
        controls.Position=UDim2.fromOffset(left,9)
        controls.Size=UDim2.new(1,-pad,0,45)
        rail.Visible=not small
        rail.Position=UDim2.fromOffset(left,66)
        rail.Size=UDim2.new(0,math.max(0,side-10),1,-80)
        top.Visible=small
        top.Position=UDim2.fromOffset(left,58)
        top.Size=UDim2.new(1,-pad,0,46)
        local offset=small and 112 or 66
        body.Position=UDim2.fromOffset(left+side,offset)
        body.Size=UDim2.new(1,-pad-side,1,-offset-10)
        if reset then body.CanvasPosition=Vector2.zero end
    end
    local function item(parent,text,action,style,width,height)
        order=order+1
        local fg=style=="chosen" and palette.onAccent or style=="muted" and palette.dim
            or style=="title" and palette.accent or style=="warn" and palette.warn or palette.ink
        local bg=style=="chosen" and palette.accent or action and palette.raised or palette.panel
        local obj=object(action and "TextButton" or "TextLabel",parent,{
            Size=width and UDim2.fromOffset(width,height or 39) or UDim2.new(1,-7,0,height or 44),
            AutomaticSize=width and Enum.AutomaticSize.None or Enum.AutomaticSize.Y,
            Font=style=="title" and Enum.Font.GothamBold or action and Enum.Font.GothamMedium or Enum.Font.Gotham,
            TextSize=style=="title" and (small and 19 or 22) or 15,TextColor3=fg,
            TextXAlignment=width and Enum.TextXAlignment.Center or Enum.TextXAlignment.Left,
            TextWrapped=true,Text=text,BackgroundColor3=bg,BorderSizePixel=0,LayoutOrder=order})
        if not width then
            object("UIPadding",obj,{PaddingLeft=UDim.new(0,13),PaddingRight=UDim.new(0,13),
                PaddingTop=UDim.new(0,9),PaddingBottom=UDim.new(0,9)})
        end
        round(obj)
        if action then obj.Activated:Connect(action) end
        return obj
    end
    function ui.tab(text,on,action)
        item(small and top or rail,text,action,on and "chosen",small and 125 or nil,40)
    end
    function ui.control(text,width,fn,on) item(controls,text,fn,on and "chosen",width,40) end
    function ui.line(text,style) return item(body,text,nil,style) end
    function ui.button(text,fn,on) return item(body,text,fn,on and "chosen") end
    function ui.meter(text,value)
        local label=ui.line(text)
        local bar=object("Frame",label,{Position=UDim2.new(0,0,1,4),Size=UDim2.new(math.clamp(value,0,1),0,0,3),
            BorderSizePixel=0,BackgroundColor3=palette.accent})
        round(bar,2)
    end
    function ui.adjust(title,value,change)
        order=order+1
        local row=object("Frame",body,{Size=UDim2.new(1,-7,0,64),BackgroundColor3=palette.panel,BorderSizePixel=0,LayoutOrder=order})
        round(row)
        local label=item(row,title.."\n"..value,nil,nil,100,60)
        label.Position=UDim2.fromOffset(48,2)
        label.Size=UDim2.new(1,-96,0,60)
        label.TextSize=14
        local prev=item(row,"−",function() change(-1) end,nil,40,44)
        local nextButton=item(row,"+",function() change(1) end,nil,40,44)
        prev.Position=UDim2.fromOffset(5,10)
        nextButton.Position=UDim2.new(1,-45,0,10)
    end
    return ui
end
return View
