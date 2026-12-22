param([switch]$Package,[string]$Compiler="${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",[string]$Core="$env:ProgramFiles\Clash Verge\verge-mihomo.exe")
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force build | Out-Null
Copy-Item -LiteralPath $Core -Destination build\verge-mihomo.exe
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /win32manifest:app.manifest /win32icon:Flow.ico /out:build\MFlow.exe /r:System.Web.Extensions.dll Flow.cs Manual.cs Diagnostics.cs Dashboard.cs Upstream.cs Desktop.cs
if($LASTEXITCODE){throw "C# build failed"}
Copy-Item rules.yaml build\rules.yaml
if(!$Package){return}
& $Compiler /Q Setup.iss
if($LASTEXITCODE){throw "Setup build failed"}





