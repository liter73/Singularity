--!nocheck
--!optimize 2
-- Work with worlds. A month of a late campaign takes up to a second, so the rules pause whenever their share of a frame is over (R.tick) and go on
-- in the next one. Jobs go one after another: the rules keep notes that belong to the world they are working on.
return function(R)
local Runner={Share=.03,Long=0}
local queue,first,last={},1,0
local now,till,inside=nil,0,false
local clock=os.clock
R.tick=function() if now and clock()>till then coroutine.yield() end end

local function pump()
	if inside then return end
	inside=true
	till=clock()+Runner.Share
	while first<=last do
		local job=queue[first]
		now=job
		local got=table.pack(coroutine.resume(job.co,table.unpack(job.args,1,job.args.n)))
		now=nil
		job.args={n=0}
		if coroutine.status(job.co)~="dead" then break end
		queue[first]=nil first+=1
		job.done=true
		if not got[1] then warn("Singularity: "..tostring(got[2]).."\n"..debug.traceback(job.co)) got={false,n=1} end
		job.got=got
		if job.waits then task.spawn(job.waits) end
		if clock()>till then break end
	end
	if first>last then first,last=1,0 end
	inside=false
end
-- Carries out f and gives back true and its results, or false if it has failed. Waits without blocking anybody.
function Runner.Do(f,...)
	local job={co=coroutine.create(f),args=table.pack(...)}
	last+=1
	queue[last]=job
	if first==last and clock()>till then pump() end
	if not job.done then job.waits=coroutine.running() coroutine.yield() end
	return table.unpack(job.got,1,job.got.n)
end
function Runner.Pending() return last-first+1 end
game:GetService("RunService").Heartbeat:Connect(pump)
return Runner
end
