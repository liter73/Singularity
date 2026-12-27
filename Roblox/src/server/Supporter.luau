-- A permanent cosmetic palette. No automatic prompts and no client-supplied receipt.
local Market=game:GetService("MarketplaceService")
local Players=game:GetService("Players")
return function(pass)
    if pass<=0 then return end
    local function verify(player)
        local ok,owns=pcall(function() return Market:UserOwnsGamePassAsync(player.UserId,pass) end)
        if ok and owns and player.Parent==Players then player:SetAttribute("SingularityGold",true) end
    end
    local function join(player)
        player:SetAttribute("SingularityPass",pass)
        task.spawn(verify,player)
    end
    Market.PromptGamePassPurchaseFinished:Connect(function(player,id,bought)
        if id==pass and bought then task.spawn(verify,player) end
    end)
    Players.PlayerAdded:Connect(join)
    for _,p in ipairs(Players:GetPlayers()) do join(p) end
end
