--!nocheck
-- Texts that players type. Names of studios, models and rooms may be seen by others, so they go through the filter of Roblox first. A name that the filter
-- would change is refused: half of a name covered with signs helps nobody.
local TextService=game:GetService("TextService")
local Words={Bad="Roblox не пропускает это название. Попробуйте другое.",Down="Roblox сейчас не может проверить название. Попробуйте ещё раз."}
local known,count={},0
function Words.Clean(s,most)
	if type(s)~="string" or #s>most*8 or not utf8.len(s) then return "" end
	local r={}
	for _,c in utf8.codes(s) do if c>=32 and c~=127 and not (c>=0x80 and c<0xA0) and c~=0xFEFF and not (c>=0x200B and c<=0x200F) and not (c>=0x202A and c<=0x202E) then r[#r+1]=utf8.char(c) if #r>=most then break end end end
	return (string.gsub(string.gsub(table.concat(r),"^%s+",""),"%s+$",""))
end
-- "" if the text may be shown, otherwise the reason. Yields.
function Words.Fault(player,text)
	if text==nil or text=="" or not string.find(text,"[^%d%s%p]") and #text<4 then return "" end
	if known[text]~=nil then return known[text] end
	local good,shown=pcall(function() return TextService:FilterStringAsync(text,player.UserId,Enum.TextFilterContext.PublicChat):GetNonChatStringForBroadcastAsync() end)
	if not good then return Words.Down end
	count+=1
	if count>4000 then table.clear(known) count=0 end
	known[text]=if shown==text then "" else Words.Bad
	return known[text]
end
return Words
