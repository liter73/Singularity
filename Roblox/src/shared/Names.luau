--!nocheck
-- What players read instead of the names of real companies and their products. The rules keep the names of the first edition, because they are
-- also keys; only the letters on the screen change. Set RealNames in Settings to show them as they are: then the owner of the game
-- answers for the use of these trade marks.
local Names={}
local list={
	{"Google DeepMind","Polaris Mind"},{"DeepMind","Polaris Mind"},{"Google Meet","Polaris Talk"},{"Google","Polaris"},{"Gemini Nano","Lyra Nano"},{"Gemini","Lyra"},
	{"OpenAI","Orbita AI"},{"InstructGPT","InstructOrb"},{"DistilBERT","DistilBERT"},{"ChatGPT","OrbChat"},{"GPT","Orb"},{"Sora","Kadr"},{"Whisper","Sluh"},
	{"Anthropic","Humanika"},{"Claude","Cicero"},{"Mistral AI","Sirocco AI"},{"Mistral","Sirocco"},{"Mixtral","Mixocco"},{"DeepSeek","DeepAbyss"},
	{"Meta","Mosaic"},{"Facebook","Mosaic"},{"LLaMA","Okapi"},{"Llama","Okapi"},{"llama.cpp","okapi.cpp"},{"xAI","Xenon AI"},{"Grok","Krik"},
	{"Cohere","Concord"},{"Command","Decree"},{"AI21","Vector 21"},{"Jurassic","Saurus"},{"Alibaba","Samarkand"},{"Qwen","Zhen"},{"Microsoft","Microlit"},{"Bing Chat","Finder Chat"},{"Phi","Psi"},
	{"NVIDIA","Vidia Nova"},{"Vera Rubin NVL72","Rubin 72"},{"Hugging Face","Open Shelf"},{"EleutherAI","Free Minds"},{"Stability AI","Steady AI"},{"Stable Diffusion","Steady Picture"},{"Runway","Catwalk"},{"BigScience","Big Circle"},
}
local cache,count={},0
Names.On=true
function Names.Show(text)
	if not Names.On then return text end
	local had=cache[text]
	if had then return had end
	local r=text
	if string.find(text,"[A-Za-z]") then
		for _,p in list do
			if string.find(r,p[1],1,true) then r=string.gsub(r,"%f[%w]"..string.gsub(p[1],"%.","%%.")..(if string.find(p[1],"%d$") then "%f[%D]" else "%f[%A]"),p[2]) end
		end
	end
	count+=1
	if count>6000 then table.clear(cache) count=0 end
	cache[text]=r
	return r
end
return Names
