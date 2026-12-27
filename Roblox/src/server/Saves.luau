-- One profile, three solo slots. Optimistic revision prevents a late server overwriting newer saves.
local Run=game:GetService("RunService")
local Data=game:GetService("DataStoreService")
local Http=game:GetService("HttpService")
return function(config,schema)
    local studio=Run:IsStudio()
    local store
    if not studio or config.SaveInStudio then
        local ok,result=pcall(function()
            return Data:GetDataStore(studio and "SingularityStudio_1" or "Singularity_1")
        end)
        if ok then store=result end
    end
    local saves={}
    function saves.load(id)
        local p={key="u"..id,slots={},rev=0,dirty=0,status="Только эта сессия"}
        if not store then return p end
        local ok,v=pcall(function() return store:GetAsync(p.key) end)
        if not ok or (v~=nil and (type(v)~="table" or v.schema~=schema or type(v.slots)~="table")) then
            p.status="Хранилище недоступно. Запись отключена"
            return p
        end
        p.online=true
        p.status="Облачное сохранение"
        if v then p.slots,p.rev=v.slots,v.rev end
        return p
    end
    function saves.flush(p)
        if not p.online or p.dirty==0 or p.writing then return end
        p.writing=true
        local rev,changes=p.rev,p.dirty
        local ok,result=pcall(function()
            local json=Http:JSONEncode({schema=schema,rev=rev+1,slots=p.slots})
            assert(#json<3900000,"profile too large")
            local copy=Http:JSONDecode(json)
            return store:UpdateAsync(p.key,function(old)
                if old and (old.schema~=schema or old.rev~=rev) or not old and rev~=0 then return nil end
                return copy
            end)
        end)
        p.writing=false
        if ok and result then
            p.rev,p.dirty,p.status=rev+1,p.dirty-changes,"Сохранено в облаке"
        elseif ok then
            p.online=false p.status="Более новое сохранение уже существует. Запись отключена"
        else p.status="Не удалось сохранить. Повтор через минуту" end
    end
    return saves
end
