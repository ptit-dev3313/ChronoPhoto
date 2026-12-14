$ErrorActionPreference="Stop"
Add-Type -AssemblyName PresentationFramework
[void][Reflection.Assembly]::LoadFrom("$PWD\dist\ChronoPhoto.exe")
$dir=New-Item -ItemType Directory -Path "$env:TEMP\chrono-$([guid]::NewGuid())"
Add-Type -AssemblyName System.Drawing
$bmp=[Drawing.Bitmap]::new(2,2)
$bmp.Save("$dir\nodate.jpg",[Drawing.Imaging.ImageFormat]::Jpeg)
$bmp.Dispose()
# Synthetic EXIF with DateTimeOriginal in a little-endian TIFF directory.
$jpeg=[IO.File]::ReadAllBytes("$dir\nodate.jpg")
[byte[]]$app1=@(255,216,255,225,0,72,69,120,105,102,0,0,73,73,42,0,8,0,0,0,
 1,0,105,135,4,0,1,0,0,0,26,0,0,0,0,0,0,0,
 1,0,3,144,2,0,20,0,0,0,44,0,0,0,0,0,0,0)
[byte[]]$sample=$app1+[Text.Encoding]::ASCII.GetBytes("2024:03:24 14:25:36") + 0 + $jpeg[2..($jpeg.Length-1)]
$paths=[string[]]@("$dir\first.jpg","$dir\second.jpg","$dir\third.jpg")
foreach($path in $paths){
[IO.File]::WriteAllBytes($path,$sample)
[IO.File]::SetCreationTime($path,[datetime]'2026-02-11T20:44:43')
}
$hash=(Get-FileHash $paths[0]).Hash
$occupied="$dir\IMG_20240324_142536.jpg"
[IO.File]::WriteAllText($occupied,'keep')
$rows=[ChronoPhoto.Photo]::Plan($paths)
$rows | Format-Table Name,NewName,State
if($rows[0].NewName -ne 'IMG_20240324_142536_01.jpg'){throw 'wrong date'}
[IO.File]::WriteAllText($rows[2].Target,'keep')
if($rows[2].Move($false)){throw 'overwrite'}
foreach($r in $rows[0..1]){
if(!$r.Move($false)){throw $r.Detail}
if((Get-FileHash $r.Target).Hash -ne $hash){throw 'content'}
if(!$r.Move($true)){throw $r.Detail}
}
$missing=[ChronoPhoto.Photo]::Plan([string[]]@("$dir\nodate.jpg"))[0]
if($missing.Ready -or $missing.State -ne "Sans date"){throw "missing date"}
$missing | Format-Table Name,State
if([IO.File]::ReadAllText($occupied) -ne 'keep'){throw 'collision'}
if($dir.Parent.FullName -eq [IO.Path]::GetFullPath($env:TEMP) -and $dir.Name -like 'chrono-*'){Remove-Item -LiteralPath $dir.FullName -Recurse}


if(Test-Path dist/update.sig){
 $data=[IO.File]::ReadAllBytes("$PWD\dist\update.txt")
 $sig=[IO.File]::ReadAllBytes("$PWD\dist\update.sig")
 $lines=[ChronoPhoto.Updates]::Verify($data,$sig)
 if($lines[1] -ne (Get-FileHash dist/ChronoPhoto.exe).Hash -or $lines[2] -ne (Get-FileHash dist/ChronoPhoto-Setup.msi).Hash){throw "Invalid hashes"}
 $data[0]=0
 $rejected=$false
 try{[ChronoPhoto.Updates]::Verify($data,$sig)}catch{$rejected=$true}
 if(!$rejected){throw "Tampered manifest accepted"}
 "Signature and hashes OK"
}
