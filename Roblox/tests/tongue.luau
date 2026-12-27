--!nocheck
-- Every text of the table with something in its holes: Roblox has to say the same as the PC game. Told.luau is written by Tools/Words.
local Tongue=require("./client/Tongue")
local pieces={}
for i=1,require("./Words/Count") do pieces[i]=require("./Words/Words"..i) end
local english,spanish=Tongue.new("en",pieces),Tongue.new("es",pieces)
local told,bad=require("./Told"),0
for _,row in told do
	for i,tongue in {english,spanish} do
		local said=tongue:Say(row[1])
		if said~=row[i+1] then
			bad+=1
			if bad<=30 then print(row[1].."\n  PC      "..row[i+1].."\n  Roblox  "..said) end
		end
	end
end
-- The texts that only Roblox has. Single letters are parts of tables of letters.
for _,text in require("./Own") do
	for _,tongue in {english,spanish} do
		local said=tongue:Say(text)
		if string.find(said,"[\208\209]") and utf8.len(text)>1 and text~="Русский" and text~=" и " then bad+=1 print("No translation: "..text) end
	end
end
if bad>0 then error(bad.." texts are wrong") end
print(#told.." texts are translated like on the PC")
