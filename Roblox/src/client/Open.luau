--!nocheck
-- Puts the program together: the rules and the screens that the translator has made, and the parts written for Roblox around them.
local Shared=game:GetService("ReplicatedStorage"):WaitForChild("Singularity")
local Own=script.Parent
return function(link)
	local R=require(Shared.Kernel)
	-- Lists that are sorted twice remember their order while they are in use.
	R.recall=setmetatable({},{__mode="k"})
	local Rules,Screens=Shared:WaitForChild("Rules"),Own:WaitForChild("Screens")
	local D=R.build(require(Rules.Index),function(name) return require(Rules:WaitForChild(name)) end)
	require(Shared.Extras)(D,R)
	D.Said={new=function(From,To,Nick,Text) return {From=From,To=To,Nick=Nick,Text=Text} end}
	local Paint=require(Own.Paint)
	R.build(require(Screens.Index),function(name)
		if name=="Values" then require(Own.Hand)(D,R,Paint) end
		return require(Screens:WaitForChild(name))
	end,D)
	require(Own.Deck)(D,R,Paint)
	require(Own.Menus)(D,R,Paint)
	local S=require(Rules.Shape)
	local Names=require(Shared.Names)
	require(Own.Life)(D,R,Paint,{Tongue=require(Own.Tongue),Table=function()
		local all,words={},Own:WaitForChild("Words")
		for i=1,require(words:WaitForChild("Count")) do all[i]=require(words:WaitForChild("Words"..i)) end
		return all
	end,Codec=require(Shared.Codec),S=S,Orders=require(Shared.Orders)(D,S,R),Names=Names,link=link,Party=require(Own.Table)(D,R,link)})
	D.Main.Texts()
	return D,R,Paint,Names
end
