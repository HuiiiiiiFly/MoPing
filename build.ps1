param([string]$Output = "MoPing.exe")
$ErrorActionPreference = "Stop"
Push-Location $PSScriptRoot
try {
    $fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
    $csc = "$fx\csc.exe"
    if (!(Test-Path -LiteralPath ".\Moon.ico")) {
        & $csc /nologo /codepage:65001 /nowarn:0649 /out:IconMaker.exe IconMaker.cs Style.cs
        if ($LASTEXITCODE -ne 0) { throw 'Could not compile icon maker' }
        & ".\IconMaker.exe"
    }
    & $csc /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32manifest:app.manifest /win32icon:Moon.ico /lib:"$fx\WPF" /r:UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll /out:"$Output" Program.cs Settings.cs Dashboard.cs Style.cs Windows.cs WebView.cs Shade.cs Audio.cs Plan.cs Landscape.cs Controls.cs
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    Get-Item -LiteralPath $Output
} finally {
    Pop-Location
}
