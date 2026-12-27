-- Roblox-specific policy. Never feed an entitlement into the simulation.
return {
    SupporterPassId = 0, -- set to a pass owned by this experience after publishing
    SaveInStudio = false, -- isolated test namespace if explicitly enabled
    MatchSeconds = 40,
    SoloSeconds = 40,
}
