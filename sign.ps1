$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
# Persistent RSA key in the current Windows user's cryptographic provider.
$params=New-Object Security.Cryptography.CspParameters(24)
$params.KeyContainerName='ChronoPhoto-Release-v1'
$key=New-Object Security.Cryptography.RSACryptoServiceProvider(3072,$params)
try {
 $public=$key.ToXmlString($false)
 if(!(Test-Path src/public.xml)){ $public | Set-Content src/public.xml -Encoding ascii; return }
 if((Get-Content src/public.xml -Raw).Trim() -ne $public){throw "Wrong signing key"}
 $version=[string]([xml](Get-Content src/ChronoPhoto.csproj -Raw)).Project.PropertyGroup.Version
 $files='ChronoPhoto.exe','ChronoPhoto-Setup.msi'
 $lines=@($version)
 foreach($file in $files){$lines+=(Get-FileHash "dist/$file" -Algorithm SHA256).Hash}
 $bytes=[Text.Encoding]::ASCII.GetBytes(($lines -join "`n"))
 [IO.File]::WriteAllBytes("$PWD\dist\update.txt",$bytes)
 [IO.File]::WriteAllBytes("$PWD\dist\update.sig",$key.SignData($bytes,'SHA256'))
} finally {$key.Dispose()}
