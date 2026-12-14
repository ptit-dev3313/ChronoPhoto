$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force dist | Out-Null
dotnet build src -c Release
if ($LASTEXITCODE) {throw "Build failed"}
Copy-Item src\bin\Release\net48\ChronoPhoto.exe dist
if (!(Test-Path .wix4\wix.exe)) {dotnet tool install wix --tool-path .wix4 --version 4.0.6}
.\.wix4\wix.exe build Setup.wxs -o dist\ChronoPhoto-Setup.msi -pdbtype none
if ($LASTEXITCODE) {throw "MSI failed"}
