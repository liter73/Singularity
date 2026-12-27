--!nocheck
-- A joint release used to throw on every redraw, trapping the player under the veil.
local T=require("./Solo")(1600,900,0,40,nil,"ru")
local main=T.main
main.guide=false main.menu=false main.settings=false
local us=main:Us()
local m=assert(us.Models[1],"expected a model after 40 months")
m.Kind=0 m.Out=-1 m.Off=false m.Name="Alpha"
local second=table.clone(m)
second.Kind=1 second.Name="Beta"
us.Models={m,second}
us.Ship=true
assert(main.g:Crew(us,m)[1]==second)
function main:Premiere()
	return {Third=3000,Profit=1000,Power=0,Parts={1000,2000}}
end
local expected="Из них «Alpha» "..T.D.Main.Usd(1000)..", «Beta» "..T.D.Main.Usd(2000)
-- Exercise the modal directly, independently of other popups in the simulated game.
local forecast,close
local cut=T.D.Main.Cut
function T.D.Main.Cut(face,text,...)
	if string.find(text,"Из них ",1,true)==1 then forecast=text end
	return cut(face,text,...)
end
function main:Button(label,x,y,w,h,act)
	if label=="Позже" then close=act end
end
for i=1,2 do
	main:Present(m)
	assert(main.launching==m,"model not ready")
	for _=1,2 do
		forecast,close=nil,nil
		main:LaunchBox()
		assert(forecast==expected,"forecast: "..tostring(forecast).." expected: "..expected)
		assert(close,"missing close button")
	end
	close()
	assert(main.launching==nil and #T.M.errors==0,"release overlay did not close")
end
print("joint release: forecast amounts, redraw, close and reopen")
