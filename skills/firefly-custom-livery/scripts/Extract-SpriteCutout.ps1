<#
.SYNOPSIS
    Portable sprite preparation tool for NIO firefly custom liveries:
      - Mode 'WhiteFlood': Outer BFS flood-fill removal of #FFFFFF background (preserves white dresses/highlights!)
      - Mode 'WebPToPng' : Decodes WebP/PNG via native Windows WIC preserving straight-alpha RGBA and zeros dirty A==0 RGB.
.EXAMPLE
    .\Extract-SpriteCutout.ps1 -InputPath .\char.jpg -OutputPath .\char_cut.png -Mode WhiteFlood
    .\Extract-SpriteCutout.ps1 -InputPath .\skill.webp -OutputPath .\skill_clean.png -Mode WebPToPng
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$InputPath,

    [Parameter(Mandatory = $true)]
    [string]$OutputPath,

    [ValidateSet('WhiteFlood', 'WebPToPng')]
    [string]$Mode = 'WhiteFlood',

    [int]$WhiteMinThreshold = 246,
    [int]$WhiteMaxSatDiff = 12
)

$ErrorActionPreference = 'Stop'
$inFull = (Resolve-Path $InputPath).Path
$outDir = Split-Path -Parent $OutputPath
if ($outDir -and -not (Test-Path $outDir)) { New-Item -ItemType Directory -Force -Path $outDir | Out-Null }

if ($Mode -eq 'WebPToPng') {
    Add-Type -AssemblyName PresentationCore
    Add-Type -AssemblyName System.Drawing
    $uri = New-Object System.Uri($inFull)
    $dec = [System.Windows.Media.Imaging.BitmapDecoder]::Create(
        $uri,
        [System.Windows.Media.Imaging.BitmapCreateOptions]::PreservePixelFormat,
        [System.Windows.Media.Imaging.BitmapCacheOption]::OnLoad
    )
    $tmp = [System.IO.Path]::ChangeExtension([System.IO.Path]::GetTempFileName(), '.png')
    $enc = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $enc.Frames.Add($dec.Frames[0])
    $fs = [System.IO.File]::Create($tmp)
    $enc.Save($fs)
    $fs.Close()

    # Zero dirty RGB on A==0 pixels (prevents dark/gray halo bleed under bilinear filtering)
    $bmp = New-Object System.Drawing.Bitmap($tmp)
    $w = $bmp.Width; $h = $bmp.Height
    $rect = New-Object System.Drawing.Rectangle(0, 0, $w, $h)
    $data = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadWrite, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $buf = New-Object byte[] ($data.Stride * $h)
    [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $buf, 0, $buf.Length)
    $cleaned = 0
    for ($y = 0; $y -lt $h; $y++) {
        $row = $y * $data.Stride
        for ($x = 0; $x -lt $w; $x++) {
            $i = $row + $x * 4
            if ($buf[$i + 3] -eq 0 -and ($buf[$i] -ne 0 -or $buf[$i + 1] -ne 0 -or $buf[$i + 2] -ne 0)) {
                $buf[$i] = 0; $buf[$i + 1] = 0; $buf[$i + 2] = 0
                $cleaned++
            }
        }
    }
    [System.Runtime.InteropServices.Marshal]::Copy($buf, 0, $data.Scan0, $buf.Length)
    $bmp.UnlockBits($data)
    $bmp.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Remove-Item $tmp -Force -ErrorAction SilentlyContinue
    Write-Output "Decoded & cleaned straight-alpha sprite ($w x $h, zeroed $cleaned dirty A==0 px) -> $OutputPath"
    exit 0
}

# Mode = WhiteFlood (outer BFS flood-fill preserving interior white attire!)
$cs = @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class SpriteFloodCutout
{
    public static int Run(string inPath, string outPath, int minThr, int maxSatDiff)
    {
        using (Bitmap src = new Bitmap(inPath))
        {
            int w = src.Width, h = src.Height;
            using (Bitmap dst = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(dst)) g.DrawImage(src, 0, 0, w, h);
                BitmapData data = dst.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                byte[] buf = new byte[data.Stride * h];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);

                bool[] isBg = new bool[w * h];
                int[] qx = new int[w * h];
                int[] qy = new int[w * h];
                int head = 0, tail = 0;

                Func<int, int, bool> IsBgWhite = (x, y) => {
                    int i = y * data.Stride + x * 4;
                    int b = buf[i], g2 = buf[i + 1], r = buf[i + 2];
                    int mn = Math.Min(r, Math.Min(g2, b));
                    int mx = Math.Max(r, Math.Max(g2, b));
                    return mn >= minThr && (mx - mn) <= maxSatDiff;
                };

                for (int x = 0; x < w; x++)
                {
                    if (IsBgWhite(x, 0) && !isBg[x]) { isBg[x] = true; qx[tail] = x; qy[tail] = 0; tail++; }
                    int b = (h - 1) * w + x;
                    if (IsBgWhite(x, h - 1) && !isBg[b]) { isBg[b] = true; qx[tail] = x; qy[tail] = h - 1; tail++; }
                }
                for (int y = 0; y < h; y++)
                {
                    int l = y * w;
                    if (IsBgWhite(0, y) && !isBg[l]) { isBg[l] = true; qx[tail] = 0; qy[tail] = y; tail++; }
                    int r = y * w + (w - 1);
                    if (IsBgWhite(w - 1, y) && !isBg[r]) { isBg[r] = true; qx[tail] = w - 1; qy[tail] = y; tail++; }
                }

                while (head < tail)
                {
                    int cx = qx[head], cy = qy[head]; head++;
                    int nx = cx - 1; if (nx >= 0 && !isBg[cy * w + nx] && IsBgWhite(nx, cy)) { isBg[cy * w + nx] = true; qx[tail] = nx; qy[tail] = cy; tail++; }
                    nx = cx + 1; if (nx < w && !isBg[cy * w + nx] && IsBgWhite(nx, cy)) { isBg[cy * w + nx] = true; qx[tail] = nx; qy[tail] = cy; tail++; }
                    int ny = cy - 1; if (ny >= 0 && !isBg[ny * w + cx] && IsBgWhite(cx, ny)) { isBg[ny * w + cx] = true; qx[tail] = cx; qy[tail] = ny; tail++; }
                    ny = cy + 1; if (ny < h && !isBg[ny * w + cx] && IsBgWhite(cx, ny)) { isBg[ny * w + cx] = true; qx[tail] = cx; qy[tail] = ny; tail++; }
                }

                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int pos = y * w + x;
                        int i = y * data.Stride + x * 4;
                        if (isBg[pos])
                        {
                            buf[i] = 0; buf[i + 1] = 0; buf[i + 2] = 0; buf[i + 3] = 0;
                        }
                        else
                        {
                            bool edge = (x > 0 && isBg[pos - 1]) || (x < w - 1 && isBg[pos + 1]) || (y > 0 && isBg[pos - w]) || (y < h - 1 && isBg[pos + w]);
                            if (edge && buf[i] >= 225 && buf[i + 1] >= 225 && buf[i + 2] >= 225)
                                buf[i + 3] = (byte)(buf[i + 3] * 0.40);
                        }
                    }

                Marshal.Copy(buf, 0, data.Scan0, buf.Length);
                dst.UnlockBits(data);
                dst.Save(outPath, ImageFormat.Png);
                return tail;
            }
        }
    }
}
"@
Add-Type -TypeDefinition $cs -ReferencedAssemblies System.Drawing
$removed = [SpriteFloodCutout]::Run($inFull, $OutputPath, $WhiteMinThreshold, $WhiteMaxSatDiff)
Write-Output "WhiteFlood cutout complete (removed $removed exterior white px) -> $OutputPath"
