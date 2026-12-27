$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try{
    $fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
    $bin=(New-Item -Type Directory -Path "$PSScriptRoot\bin" -Force).FullName
    $s=(Get-Content Program.cs -Encoding UTF8 -Raw).Replace('watcher.Enable(on);','watcher.Enable(false);').Replace('watcher.PureBlack=Settings.PureBlack;', 'watcher.PureBlack=false;').Replace('State.Plan=Schedule.Parse(Settings.Read("Schedule",""));','State.Plan=new Schedule();').Replace('watcher.Muting=Settings.Read("Mute","1")!="0";','watcher.Muting=true;')
    Set-Content "$bin\UIProgram.cs" $s -Encoding UTF8
    & "$fx\csc.exe" /nologo /codepage:65001 /target:exe /main:MoPing.WindowTest /platform:x64 /optimize+ /win32manifest:app.manifest /win32icon:Moon.ico /lib:"$fx\WPF" /r:UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll /out:"$bin\WindowTest.exe" "$bin\UIProgram.cs" tests\WindowTest.cs Settings.cs Dashboard.cs Style.cs Windows.cs WebView.cs Shade.cs Audio.cs Plan.cs Landscape.cs Controls.cs
    if($LASTEXITCODE -ne 0){throw "UI build failed"}
    Set-Location $bin
    $p=Start-Process "$bin\WindowTest.exe" -PassThru -WindowStyle Hidden -RedirectStandardOutput "$bin\results.log" -RedirectStandardError "$bin\errors.log"
    if(!$p.WaitForExit(11000)){throw 'UI test timeout'}
    Get-Content results.log,errors.log
    if($p.ExitCode -ne 0){throw "UI test failed on $($p.ExitCode) views"}
}finally{Pop-Location}
