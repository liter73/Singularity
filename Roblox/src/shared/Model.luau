-- Domain/Rules.cs. Keep the 31 *levels* zero-based. Only table indices shift by one.
-- Returns raw traits, visible tests and resource requirements. No Roblox dependencies.
local min, max, exp = math.min, math.max, math.exp
local function log2(x) return math.log(x) / math.log(2) end
local function hill(x,peak,width,height)
    return height * max(-1.6, 1-((x-peak)/width)^2)
end
local function round(x)
    local f = math.floor(x)
    if x-f==.5 then return f+f%2 end
    return math.floor(x+.5)
end

return function(c, a, bend, done, gift)
    local function b(k) return bend and bend[k] or 0 end
    local size = c.Sizes[a[1]+1]
    local n,r = size.Size,size.Rank
    local look,crowd,talk,words = a[3],a[4],a[5],a[6]
    local see,hear,film,act,fusion = a[7],a[8],a[9],a[10],a[11]
    local volume = c.Fed[a[12]+1]
    local pace,opt,digits,backup = a[20]+1,a[21],a[22],a[23]
    local raters,method,tasks,muse,care = a[24],a[25],a[26],a[27],a[28]
    local squeeze,draft,home = a[29],a[30],a[31]
    local total = a[13]+a[14]+a[15]+a[16]+a[17]
    local function share(k) return total>0 and a[k]/total or 0 end
    local depth=log2(c.Layers[a[2]+1]/size.Depth)
    local deep=depth-.8*b(2)
    local t={}
    local function add(v,...)
        for _,k in ipairs({...}) do t[k]=t[k]+v end
    end
    local function all(v) for i=1,11 do t[i]=t[i]+v end end
    local function rest(v) add(v,1,2,3,4,5,11) end
    for i,curve in ipairs(c.Curves) do
        t[i]=size.Strength+hill(deep,curve.Depth.Item1,1.15,curve.Depth.Item2)
    end
    if look==1 then add(-34,6) add(-8,5,10)
    elseif look==2 then add(18,6) add(-26,5) add(-14,4) add(-8,11)
    elseif look==3 then all(-5) end
    if crowd>0 then
        local best=max(0,(r-2.9)*3.2+1.5*b(4))
        all(3*min(crowd,best)-6*max(0,crowd-best)^1.25)
        if volume<1+.05*crowd then add(-3*crowd,1,2,3,4,5) end
    end
    local held=talk>5 and share(14)<.12+.012*talk and .35 or 1
    add(held*15*talk-20,6) add(held*5*min(talk,10),10)
    add(held*3*min(talk,8),4) add(held*2*min(talk,8),5) add(held*3*min(talk,6),3)
    local tongue=1+.75*r+1.5*b(6)
    add(hill(words,tongue+.4,2.2,24),2) add(hill(words,tongue+.6,2.2,12),3)
    add(hill(words,tongue,2.4,10),1) add(hill(words,tongue-1,2.4,12),4)
    add(hill(words,tongue+1,2.2,14),8)
    rest(-(({0,9,13,20})[see+1]+8*hear+13*film+5*act)*math.clamp(1.75-.27*r,.25,1.6))
    if see>0 then add(see==1 and 20 or 28,7) end
    if see==3 then add(15,9) end
    if hear>0 then add(hear==2 and 32 or 8,8) end
    if film>0 then add(10,7) add(film==2 and 20 or 0,9) end
    if act>0 then add(act==2 and 30 or -6,10) end
    if fusion==1 then add(36,7,8,9) rest(see+hear+film>0 and (r<3.4 and -16 or 5) or -12) end

    local fake=a[19]>0 and c.Made[a[19]+1]-.14*b(19) or 0
    local checks=tasks>=3
    for i,curve in ipairs(c.Curves) do
        local have,even=0,0
        for k,w in ipairs(curve.Diet) do
            have=have+w*.2*(share(k+12)/.2)^.65
            even=even+w/5
        end
        local x=log2(volume)-.4*b(12)+log2(max(.03,have/even))
            +hill(a[18]-3*b(18),curve.Clean.Item1,4.5,curve.Clean.Item2)
        if fake>0 then
            local peak,gain=.12,.2
            if i==4 or i==5 then peak=checks and .4 or .2 gain=checks and (i==4 and .8 or .9) or .45
            elseif i==11 then peak,gain=.25,.3
            elseif i==10 then peak,gain=checks and .35 or .2,.4
            elseif i==3 then peak,gain=.15,.25
            elseif i==6 or i==7 or i==8 then peak,gain=.15,.15 end
            x=x+max(-2.5,1-((fake-peak)/peak)^2)*gain
        end
        if done and done<1 then x=x+curve.Ripe*log2(max(.05,done)) end
        add(x<0 and -38*(-x)^1.12 or 44*(1-exp(-.7*x)),i)
    end
    add(-120*max(0,share(15)-.4),1,11)
    all(hill(pace-2.2*b(20),5-1.5*max(0,deep)+(opt==2 and 1.5 or 0),4,16))
    if opt==1 then all(9) end
    if digits==3 then all(-6) add(-6,11) end
    if raters>0 then
        local kind,force=raters-2.8*b(24),({1,.85,.92})[method+1]
        add(hill(kind,6.5,6,62*force),3) add(hill(kind,6,6,30*force),8,9)
        add(hill(kind,5,6,24*force),2) add(-9*max(0,kind-7),1,11)
        if method==1 then add(10,11) else add(-9*max(0,raters+care-13),3) end
    end
    if tasks>0 then
        local drill,use=tasks-2.8*b(26),.45+.55*min(1,muse/5)
        add(hill(drill,7,7,98*use),5) add(hill(drill,6.5,7,72*use),4)
        add(hill(drill,6,7,62*use),10) add(hill(drill,5.5,6,40*use),11)
        add(-4.5*tasks,3) add(-2.5*tasks,2)
    end
    add(-7*max(0,raters+tasks-11-1.2*r),1,2,9)
    if muse>0 then
        add(9*min(muse,8),5) add(6*min(muse,7),4,10) add(6*min(muse,6),11)
        add(4*min(muse,6),6) add(hill(muse,2.5,3,8),3)
    end
    local strict=care-2.4*b(28)
    add(hill(strict,3.5,4.5,14),3) add(hill(strict,5.5,5,22),11)
    add(hill(strict,6,5,34),10) add(hill(strict,3,5,14),9)
    local shrink=({0,4,14,44})[squeeze+1]*math.clamp(1.5-.25*r,.4,1.5)
    all(-shrink) add(-.5*shrink,11,5)
    if gift then for i,v in ipairs(gift) do add(v,i) end end
    local able={true,true,true,true,true,see>0,see>=2,see==3,hear>0,film>0,act>0}
    local tests={}
    for i,parts in ipairs(c.Asks) do
        local sum=0
        for _,p in ipairs(parts) do sum=sum+p.Item2*exp(-t[p.Item1+1]/c.Chain) end
        tests[i]=able[i] and max(1,round(-c.Chain*math.log(sum))) or 0
    end

    local memory=n*.015*(digits==0 and 1.7 or digits==3 and .65 or 1)*(1+.09*crowd)*(1+.02*talk)
        *(1+.01*words)*(opt==1 and 1.1 or 1)*(1+.05*see+.04*hear+.15*film)*(1+.05*draft)
    local work=.8*n^1.25*(1+(n/200)^.6)*max(1,n/3)^.55*(.15+.85*volume)*(1.35-.07*pace)
        *({1,1.05,.8})[opt+1]*(digits==0 and 1.6 or digits==3 and .72 or 1)
        *({1,1.02,1.05,1.12})[backup+1]*(1+({0,.08,.15,.4})[see+1]+.08*hear+.35*film+.06*act)
        *(1+.12*fusion)*(1+.04*draft)*.93^crowd
    local drill=work*(.03*raters*(method==2 and .4 or 1)+.06*tasks)
    local watch=({1,.45,.18,.6,.48})[look+1]
    local slow=.022*n^.62*({1,.95,.8,.86,.86})[look+1]*(1+.075*talk*watch)*(1-.105*crowd)
        *2^(.18*max(-1.5,depth))*(1+.2*muse)*({1,.64,.45,.36})[squeeze+1]*(1+.05*draft)
        *(1+.06*see+.06*hear+.25*film)
    local steep=max(0,pace-(opt==2 and 5.5 or 4.5)-2*b(20))
    local risk=.4+.35*r+.8*steep^1.5+5*max(0,depth-.2)+(digits==1 and 2 or digits==3 and 2.5 or 0)
        +(opt==2 and 2 or 0)+.4*crowd+(look==4 and 1 or 0)+1.5*fusion
    local money=(9000*raters^1.4*({1,.35,.7})[method+1]+(see==3 and 60000 or 0)+(film==2 and 150000 or 0))*(1+r*r)
    return t,tests,{Memory=memory,Work=work,Drill=drill,Load=home>0 and 0 or slow*1.2*n^.12,
        Speed=60/(.35+math.sqrt(slow))*(1+.6*draft),Risk=min(45,risk),Money=money,
        Device=n*2*({1,.5,.25,.125})[squeeze+1],Texts=n*volume/(1.35-.07*a[18])/(1+1.2*c.Made[a[19]+1])}
end
