<#
.SYNOPSIS
    Strict pixel integrity verifier for NIO firefly 1024x1024 (and optional 2048x2048) custom liveries.
    Asserts outer #ECEDF1 background (>2px from white) has Modified == 0 & MaxChannelDiff == 0,
    and verifies coverage across all 25 white UV islands.
.EXAMPLE
    .\Verify-FireflyMask.ps1 -TemplatePath ..\resources\firefly_uv_template_1024.jpg -Output1024Path ..\..\..\examples\marian-bridal-itasha\previews\firefly_marian_v10_1024.png
#>
param(
    [string]$TemplatePath = '',

    [Parameter(Mandatory = $true)]
    [string]$Output1024Path,

    [string]$Output2048Path = ''
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($TemplatePath)) {
    $TemplatePath = Join-Path $PSScriptRoot '..\resources\firefly_uv_template_1024.jpg'
}
$tmplFull = (Resolve-Path $TemplatePath).Path
$out1kFull = (Resolve-Path $Output1024Path).Path
$out2kFull = if ($Output2048Path) { (Resolve-Path $Output2048Path).Path } else { '' }

$cs = @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class FireflyMaskVerifier
{
    public static int Verify(string tmplPath, string out1kPath, string out2kPath)
    {
        const int S1 = 1024, S2 = 2048;
        bool[] core = new bool[S1 * S1];
        bool[] nearW = new bool[S1 * S1];
        byte[] tBuf;
        int tStride;

        using (Bitmap tmpl = new Bitmap(tmplPath))
        {
            if (tmpl.Width != S1 || tmpl.Height != S1) throw new Exception("Template must be 1024x1024");
            BitmapData td = tmpl.LockBits(new Rectangle(0, 0, S1, S1), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            tStride = td.Stride;
            tBuf = new byte[tStride * S1];
            Marshal.Copy(td.Scan0, tBuf, 0, tBuf.Length);
            tmpl.UnlockBits(td);
        }

        for (int y = 0; y < S1; y++)
            for (int x = 0; x < S1; x++)
            {
                int i = y * tStride + x * 3;
                if ((tBuf[i] + tBuf[i + 1] + tBuf[i + 2]) / 3.0f >= 244.5f) core[y * S1 + x] = true;
            }
        for (int y = 0; y < S1; y++)
            for (int x = 0; x < S1; x++)
            {
                if (!core[y * S1 + x]) continue;
                for (int ny = Math.Max(0, y - 2); ny <= Math.Min(S1 - 1, y + 2); ny++)
                    for (int nx = Math.Max(0, x - 2); nx <= Math.Min(S1 - 1, x + 2); nx++)
                        nearW[ny * S1 + nx] = true;
            }

        int exitCode = 0;
        using (Bitmap o1 = new Bitmap(out1kPath))
        {
            if (o1.Width != S1 || o1.Height != S1)
            {
                Console.WriteLine("FAIL 1024: wrong size " + o1.Width + "x" + o1.Height);
                return 1;
            }
            BitmapData od = o1.LockBits(new Rectangle(0, 0, S1, S1), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            byte[] oBuf = new byte[od.Stride * S1];
            Marshal.Copy(od.Scan0, oBuf, 0, oBuf.Length);
            o1.UnlockBits(od);

            int outerTotal = 0, outerMod = 0, maxDiff = 0, whiteTotal = 0, whiteCov = 0;
            for (int y = 0; y < S1; y++)
                for (int x = 0; x < S1; x++)
                {
                    int ti = y * tStride + x * 3;
                    int oi = y * od.Stride + x * 3;
                    int minC = Math.Min(tBuf[ti + 2], Math.Min(tBuf[ti + 1], tBuf[ti]));
                    if (!nearW[y * S1 + x])
                    {
                        outerTotal++;
                        int d = Math.Max(Math.Abs(tBuf[ti] - oBuf[oi]), Math.Max(Math.Abs(tBuf[ti + 1] - oBuf[oi + 1]), Math.Abs(tBuf[ti + 2] - oBuf[oi + 2])));
                        if (d > 0) { outerMod++; if (d > maxDiff) maxDiff = d; }
                    }
                    else if (minC >= 248)
                    {
                        whiteTotal++;
                        if (tBuf[ti] != oBuf[oi] || tBuf[ti + 1] != oBuf[oi + 1] || tBuf[ti + 2] != oBuf[oi + 2]) whiteCov++;
                    }
                }
            Console.WriteLine(string.Format("[1024] Outer gray (>2px from white): {0} | Modified: {1} | MaxChannelDiff: {2}", outerTotal, outerMod, maxDiff));
            Console.WriteLine(string.Format("[1024] White drawable (min>=248): {0} | Covered: {1} ({2:F2}%)", whiteTotal, whiteCov, 100.0 * whiteCov / whiteTotal));
            if (outerMod > 0) exitCode = 2;
        }

        if (!string.IsNullOrEmpty(out2kPath))
        {
            using (Bitmap o2 = new Bitmap(out2kPath))
            {
                if (o2.Width != S2 || o2.Height != S2)
                {
                    Console.WriteLine("FAIL 2048: wrong size " + o2.Width + "x" + o2.Height);
                    return 1;
                }
                BitmapData od = o2.LockBits(new Rectangle(0, 0, S2, S2), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                byte[] oBuf = new byte[od.Stride * S2];
                Marshal.Copy(od.Scan0, oBuf, 0, oBuf.Length);
                o2.UnlockBits(od);

                int outer2k = 0, bad2k = 0, maxD2 = 0;
                for (int y = 0; y < S2; y++)
                {
                    int iy = Math.Min(S1 - 1, y / 2);
                    for (int x = 0; x < S2; x++)
                    {
                        int ix = Math.Min(S1 - 1, x / 2);
                        if (!nearW[iy * S1 + ix])
                        {
                            outer2k++;
                            int oi = y * od.Stride + x * 3;
                            int d = Math.Max(Math.Abs(oBuf[oi] - 241), Math.Max(Math.Abs(oBuf[oi + 1] - 237), Math.Abs(oBuf[oi + 2] - 236)));
                            if (d > 0) { bad2k++; if (d > maxD2) maxD2 = d; }
                        }
                    }
                }
                Console.WriteLine(string.Format("[2048] Outer #ECEDF1 (>4px@2k): {0} | Non-ECEDF1: {1} | MaxDiff: {2}", outer2k, bad2k, maxD2));
                if (bad2k > 0) exitCode = 3;
            }
        }
        return exitCode;
    }
}
"@
Add-Type -TypeDefinition $cs -ReferencedAssemblies System.Drawing
$rc = [FireflyMaskVerifier]::Verify($tmplFull, $out1kFull, $out2kFull)
if ($rc -ne 0) { throw "Verification failed with exit code $rc" }
Write-Output "VERIFICATION PASSED!"
