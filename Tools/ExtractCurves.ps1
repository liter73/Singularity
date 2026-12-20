param([string]$Cache, [string]$Output)
$ErrorActionPreference="Stop"
$revision='a19eecb807ec2c79a39ebf18108816e6ffffc1d5'
$inv=[Globalization.CultureInfo]::InvariantCulture
$lines=@("series,millions,step,logPpl,lambada,piqa")
foreach($path in (Get-Content "$PSScriptRoot/pythia-paths.txt")){
    $file=Join-Path $Cache ($path -replace '/','_')
    if(!(Test-Path $file)){Invoke-WebRequest "https://raw.githubusercontent.com/EleutherAI/pythia/$revision/$path" -OutFile $file}
    $r=Get-Content $file -Raw|ConvertFrom-Json
    if($r.config.num_fewshot -ne 0 -or !$r.results.lambada_openai.ppl -or !$r.results.piqa.acc){throw $path}
    $kind=$path.Split('/')[1]
    if($kind -eq "pythia-v1"){
        $kind=if($path -match 'deduped'){'dedup'}else{'base'}
        $step=[int]($path -replace '.*step|\.json','')
    }else{$step=-1}
    $name=$path.Split('/')[2].Split('-')[1] -replace '\.json',''
    $size=@{'70m'=70;'160m'=160;'410m'=410;'1.4b'=1400;'125m'=125;'350m'=350;'1.3b'=1300;'560m'=560;'1b1'=1100;'1b7'=1700}[$name]
    if(!$size){throw $name}
    $lines+=[string]::Format($inv,'{0},{1},{2},{3:F6},{4:F6},{5:F6}',$kind,$size,$step,[Math]::Log($r.results.lambada_openai.ppl),100*$r.results.lambada_openai.acc,100*$r.results.piqa.acc)
}
$lines|Set-Content $Output -Encoding ascii
