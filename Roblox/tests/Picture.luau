--!nocheck
-- Writes down what stands on the screen as a page for a browser, so that a test can show a picture without Roblox.
local Picture={}
local function css(c,t) return string.format("rgba(%d,%d,%d,%.3f)",math.round(c.R*255),math.round(c.G*255),math.round(c.B*255),1-(t or 0)) end
local function escape(s) return (string.gsub(string.gsub(string.gsub(s,"&","&amp;"),"<","&lt;"),">","&gt;")) end
local face={["rbxasset://fonts/families/Roboto.json"]="Roboto",["rbxasset://fonts/families/RobotoMono.json"]="Roboto Mono"}
local weight={Regular=400,Medium=500,Bold=700}
function Picture.of(root,out)
	local count=0
	local function walk(x)
		local p=x._p
		if p.Visible==false then return end
		local class=x._class
		if class=="UICorner" or class=="UIStroke" or class=="UIGradient" then return end
		count+=1
		if class=="Path2D" then
			if not p.Points then return end
			local d={}
			for i,q in p.Points do d[i]=(if i==1 then "M" else "L")..string.format("%.2f %.2f",q.Position.X.Offset,q.Position.Y.Offset) end
			out(string.format('<svg style="position:absolute;left:0;top:0;width:1px;height:1px;overflow:visible;z-index:%d"><path d="%s" fill="none" stroke="%s" stroke-width="%.2f"/></svg>',p.ZIndex or 0,table.concat(d),css(p.Color3,p.Transparency),p.Thickness))
			return
		end
		local at,size=p.Position,p.Size
		local style={string.format("position:absolute;z-index:%d;left:%.1fpx;top:%.1fpx;",p.ZIndex or 0,at and at.X.Offset or 0,at and at.Y.Offset or 0)}
		if size then style[#style+1]=if size.X.Scale>0 then "width:100%;height:100%;" else string.format("width:%.1fpx;height:%.1fpx;",size.X.Offset,size.Y.Offset) end
		if p.BackgroundColor3 and (p.BackgroundTransparency or 0)<1 then style[#style+1]="background:"..css(p.BackgroundColor3,p.BackgroundTransparency)..";" end
		if p.ClipsDescendants then style[#style+1]="overflow:hidden;" end
		for _,k in x._kids do
			local q=k._p
			if k._class=="UICorner" then style[#style+1]=string.format("border-radius:%.1fpx;",q.CornerRadius.Offset)
			elseif k._class=="UIStroke" then style[#style+1]=string.format("box-shadow:0 0 0 %.1fpx %s;",q.Thickness,css(q.Color,q.Transparency))
			elseif k._class=="UIGradient" then style[#style+1]=string.format("background:linear-gradient(%s,%s);",css(q.Color.a,0),css(q.Color.b,0)) end
		end
		local text=""
		if class=="TextLabel" or class=="TextBox" then
			local f=p.FontFace
			local empty=class=="TextBox" and p.Text==""
			text=escape(if empty then p.PlaceholderText or "" else p.Text or "")
			style[#style+1]=string.format("font:%d %.2fpx '%s';line-height:%.1fpx;white-space:pre;color:%s;",weight[f.Weight.Name],p.TextSize/(if face[f.Family]=="Roboto" then 1.172 else 1.319),face[f.Family],size.Y.Offset,css(if empty then p.PlaceholderColor3 else p.TextColor3,p.TextTransparency))
			if class=="TextBox" then style[#style+1]="overflow:hidden;" end
		end
		out('<div style="'..table.concat(style)..'">'..text)
		for _,k in x._kids do walk(k) end
		out("</div>")
	end
	walk(root)
	return count
end
return Picture
