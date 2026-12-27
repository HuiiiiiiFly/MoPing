param([switch]$Audio)
$ErrorActionPreference="Stop"
Push-Location (Split-Path $PSScriptRoot)
try{
    $base="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
    $f=New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot "bin") -Force
    $exe=Join-Path $f.FullName "MoPingTestAudio.exe"
    $audioSrc=Join-Path $f.FullName "AudioTest.cs"
    $s=Get-Content Audio.cs -Raw -Encoding UTF8
    $s=$s.Replace('!CanMute(file) || stopping','file!="mopingtestaudio.exe" || stopping')
    Set-Content $audioSrc $s -Encoding UTF8
    & "$base\csc.exe" /nologo /codepage:65001 /t:exe /platform:x64 /lib:"$base\WPF" /r:UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll /out:"$exe" Windows.cs WebView.cs Style.cs Plan.cs Shade.cs $audioSrc tests\Tests.cs
    if ($LASTEXITCODE -ne 0){throw "Test build failed"}
    if($Audio){ & $exe audio }else{ & $exe }
    if($LASTEXITCODE -ne 0){throw "Test failed"}
}finally{Pop-Location}
