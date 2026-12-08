Add-Type -AssemblyName System.Drawing
$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$frames = [System.Collections.Generic.List[byte[]]]::new()
foreach ($size in $sizes) {
    $bmp = [Drawing.Bitmap]::new($size,$size)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.ScaleTransform($size / 64.0, $size / 64.0)
    $shape = [Drawing.Drawing2D.GraphicsPath]::new()
    $shape.AddArc(2, 2, 22, 22, 180, 90)
    $shape.AddArc(40, 2, 22, 22, 270, 90)
    $shape.AddArc(40, 40, 22, 22, 0, 90)
    $shape.AddArc(2, 40, 22, 22, 90, 90)
    $shape.CloseFigure()
    $brush = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#19382F'))
    $g.FillPath($brush, $shape)
    $brush.Color = [Drawing.ColorTranslator]::FromHtml('#BDE9D6')
    $g.FillRectangle($brush, 13, 13, 17, 17)
    $brush.Color = [Drawing.ColorTranslator]::FromHtml('#F6C28B')
    $g.FillRectangle($brush, 34, 13, 17, 17)
    $brush.Color = [Drawing.ColorTranslator]::FromHtml('#93ADA5')
    $g.FillRectangle($brush, 13, 34, 17, 17)
    $brush.Color = [Drawing.ColorTranslator]::FromHtml('#F5DFAB')
    $g.FillRectangle($brush, 34, 34, 17, 17)
    $pen = [Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#19382F'), 3)
    $g.DrawLines($pen, [Drawing.Point[]]@([Drawing.Point]::new(37,21),[Drawing.Point]::new(41,25),[Drawing.Point]::new(48,17)))
    $ms = [IO.MemoryStream]::new()
    $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png)
    $frames.Add($ms.ToArray())
    $ms.Dispose()
    $pen.Dispose()
    $brush.Dispose()
    $shape.Dispose()
    $g.Dispose()
    $bmp.Dispose()
}
$writer = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $PSScriptRoot 'Aufgabenmatrix.ico')))
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $writer.Write([byte]($sizes[$i] % 256))
        $writer.Write([byte]($sizes[$i] % 256))
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$frames[$i].Length)
        $writer.Write([uint32]$offset)
        $offset += $frames[$i].Length
    }
    foreach ($frame in $frames) { $writer.Write([byte[]]$frame) }
} finally { $writer.Dispose() }
