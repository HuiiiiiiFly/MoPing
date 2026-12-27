param([string]$Destination = (Join-Path $PSScriptRoot "dist"), [string]$Wix = "wix")
$ErrorActionPreference = "Stop"
$folder=(New-Item -ItemType Directory -Path $Destination -Force).FullName
$exe=Join-Path $folder '墨屏.exe'
$package=Join-Path $folder 'MoPing-1.1.1-x64.msi'
Push-Location $PSScriptRoot
try {
    & .\build.ps1 -Output $exe
    if ($LASTEXITCODE -ne 0) { throw 'C# build failed' }
    & $Wix build Setup.wxs -d "AppPath=$exe" -arch x64 -pdbtype none -out $package
    if($LASTEXITCODE -ne 0){throw 'WiX build failed'}
    Get-FileHash $exe,$package | Format-Table -AutoSize
} finally {
    Pop-Location
}
