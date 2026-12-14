Add-Type -AssemblyName System.Drawing
$b=[Drawing.Bitmap]::new(128,128)
$g=[Drawing.Graphics]::FromImage($b)
$g.SmoothingMode='AntiAlias'
$brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#2354CF'))
$g.FillEllipse($brush,1,1,126,126)
$p=[Drawing.Pen]::new([Drawing.Color]::White,7)
$p.StartCap=$p.EndCap='Round'
$g.DrawRectangle($p,24,40,80,54)
$g.DrawLine($p,39,29,57,29)
$g.DrawEllipse($p,46,49,36,36)
$g.DrawLine($p,64,58,64,67)
$g.DrawLine($p,64,67,71,71)
$f=[IO.File]::Create("$PWD\src\chrono.ico")
[Drawing.Icon]::FromHandle($b.GetHicon()).Save($f)
$f.Dispose()
$g.Dispose()
$b.Dispose()
