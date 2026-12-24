using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

/// <summary>
/// Reusable core library for NIO firefly (蔚来萤火虫) 4x supersampled livery rendering,
/// separable Lanczos-3 downsampling, Unsharp Mask sharpening, Structure-Tensor SDF
/// sub-pixel UV edge anti-aliasing, and pro-itasha vector/cutout helpers.
/// </summary>
public static class FireflyLiveryCore
{
    public const int SIZE = 1024;
    public const int SIZE_2K = 2048;
    public const int SS = 4;
    public const int MASTER_SIZE = SIZE * SS; // 4096x4096

    public static void SetupGraphics(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
    }

    public static void DrawRotated(Graphics g, Image img, float cx, float cy, float w, float h, float deg)
    {
        Matrix old = g.Transform;
        g.TranslateTransform(cx, cy);
        g.RotateTransform(deg);
        g.DrawImage(img, -w / 2f, -h / 2f, w, h);
        g.Transform = old;
    }

    /// <summary>
    /// Renders final 1024x1024 PNG/JPG and 2048x2048 Hi-Res PNG from a 4096x4096 master canvas
    /// using Lanczos-3 downsampling, controlled USM, and silky Structure-Tensor SDF masking.
    /// </summary>
    public static void ExportMasterToOutputs(
        Bitmap master4096, string templatePath,
        string out1024Png, string out1024Jpg, string out2048Png)
    {
        using (Bitmap tmpl = new Bitmap(templatePath))
        {
            float[] alpha2k, alpha1k;
            BuildSilkyCurvedAlphaMasks(tmpl, out alpha2k, out alpha1k);

            using (Bitmap ds1024 = Lanczos3Downsample(master4096, SIZE, SIZE))
            using (Bitmap sharp1024 = ApplyUnsharpMask(ds1024, 0.85f, 0.36f, 4))
            using (Bitmap final1024 = ApplySilkyMask1024(tmpl, sharp1024, alpha1k))
            {
                if (!string.IsNullOrEmpty(out1024Png)) final1024.Save(out1024Png, ImageFormat.Png);
                if (!string.IsNullOrEmpty(out1024Jpg)) SaveJpeg(final1024, out1024Jpg, 98L);
            }

            if (!string.IsNullOrEmpty(out2048Png))
            {
                using (Bitmap ds2048 = Lanczos3Downsample(master4096, SIZE_2K, SIZE_2K))
                using (Bitmap sharp2048 = ApplyUnsharpMask(ds2048, 1.05f, 0.42f, 4))
                using (Bitmap final2048 = ApplySilkyMask2048(sharp2048, alpha2k))
                {
                    final2048.Save(out2048Png, ImageFormat.Png);
                }
            }
        }
    }

    public static Bitmap CutoutWhiteBackground(Bitmap src, int minThr = 246, int maxSatDiff = 12)
    {
        int w = src.Width, h = src.Height;
        Bitmap dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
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
                if (isBg[pos]) { buf[i] = 0; buf[i + 1] = 0; buf[i + 2] = 0; buf[i + 3] = 0; }
                else
                {
                    bool edge = (x > 0 && isBg[pos - 1]) || (x < w - 1 && isBg[pos + 1]) || (y > 0 && isBg[pos - w]) || (y < h - 1 && isBg[pos + w]);
                    if (edge && buf[i] >= 225 && buf[i + 1] >= 225 && buf[i + 2] >= 225)
                        buf[i + 3] = (byte)(buf[i + 3] * 0.40);
                }
            }

        Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        dst.UnlockBits(data);
        return dst;
    }

    public static void DrawCharacterWithWhiteRim(Graphics g, Bitmap charCut, float x, float y, float w, float h, float rimPx)
    {
        using (ImageAttributes whiteIA = new ImageAttributes())
        {
            float[][] m = {
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0.90f, 0 },
                new float[] { 1, 1, 1, 0, 1 }
            };
            whiteIA.SetColorMatrix(new ColorMatrix(m));
            int steps = 12;
            for (int i = 0; i < steps; i++)
            {
                double ang = i * Math.PI * 2.0 / steps;
                float dx = (float)(Math.Cos(ang) * rimPx);
                float dy = (float)(Math.Sin(ang) * rimPx);
                PointF[] destPts = {
                    new PointF(x + dx, y + dy),
                    new PointF(x + dx + w, y + dy),
                    new PointF(x + dx, y + dy + h)
                };
                g.DrawImage(charCut, destPts, new RectangleF(0, 0, charCut.Width, charCut.Height), GraphicsUnit.Pixel, whiteIA);
            }
        }
        g.DrawImage(charCut, x, y, w, h);
    }

    public static void DrawGiantItashaWord(Graphics g, string word, float cx, float cy, float fontSize, float rotDeg, float shearX,
        Color fillTop, Color fillBot, Color outlineColor, float outerStroke, float innerWhiteStroke)
    {
        Matrix old = g.Transform;
        g.TranslateTransform(cx, cy);
        g.RotateTransform(rotDeg);
        g.MultiplyTransform(new Matrix(1f, 0f, shearX, 1f, 0f, 0f));

        using (GraphicsPath path = new GraphicsPath())
        using (FontFamily ff = new FontFamily("Impact"))
        using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            path.AddString(word, ff, (int)FontStyle.Regular, fontSize, new PointF(0, 0), sf);
            Matrix sh = new Matrix(); sh.Translate(3.2f, 3.2f);
            using (GraphicsPath sp = (GraphicsPath)path.Clone())
            {
                sp.Transform(sh);
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(65, 36, 42, 98))) g.FillPath(sb, sp);
            }
            using (Pen op = new Pen(outlineColor, outerStroke * 2f) { LineJoin = LineJoin.Round }) g.DrawPath(op, path);
            using (Pen wp = new Pen(Color.White, innerWhiteStroke * 2f) { LineJoin = LineJoin.Round }) g.DrawPath(wp, path);
            RectangleF b = path.GetBounds();
            if (b.Width > 0 && b.Height > 0)
                using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(0, b.Top), new PointF(0, b.Bottom), fillTop, fillBot))
                    g.FillPath(lb, path);
        }
        g.Transform = old;
    }

    public static void DrawStrokedScriptOverlay(Graphics g, string text, float cx, float cy, float size, float rotDeg,
        Color gradA, Color gradB, Color outerWhite, float strokeW, Color dropShadow)
    {
        Matrix old = g.Transform;
        g.TranslateTransform(cx, cy);
        g.RotateTransform(rotDeg);
        using (GraphicsPath path = new GraphicsPath())
        using (FontFamily ff = new FontFamily("Monotype Corsiva"))
        using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            path.AddString(text, ff, (int)FontStyle.Italic, size, new PointF(0, 0), sf);
            using (Pen sp = new Pen(Color.FromArgb(160, dropShadow.R, dropShadow.G, dropShadow.B), strokeW * 2f + 2.6f) { LineJoin = LineJoin.Round })
                g.DrawPath(sp, path);
            using (Pen wp = new Pen(outerWhite, strokeW * 2f) { LineJoin = LineJoin.Round })
                g.DrawPath(wp, path);
            RectangleF b = path.GetBounds();
            if (b.Width > 0 && b.Height > 0)
                using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(b.Left, b.Top), new PointF(b.Right, b.Bottom), gradA, gradB))
                    g.FillPath(lb, path);
        }
        g.Transform = old;
    }

    static double Lanczos3(double x)
    {
        if (x == 0.0) return 1.0;
        double ax = Math.Abs(x);
        if (ax >= 3.0) return 0.0;
        double pix = Math.PI * ax;
        return (Math.Sin(pix) / pix) * (Math.Sin(pix / 3.0) / (pix / 3.0));
    }

    public static Bitmap Lanczos3Downsample(Bitmap src, int dstW, int dstH)
    {
        int srcW = src.Width, srcH = src.Height;
        BitmapData sData = src.LockBits(new Rectangle(0, 0, srcW, srcH), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] sBuf = new byte[sData.Stride * srcH];
        Marshal.Copy(sData.Scan0, sBuf, 0, sBuf.Length);
        src.UnlockBits(sData);

        double scaleX = (double)srcW / dstW, scaleY = (double)srcH / dstH;
        double radX = 3.0 * Math.Max(1.0, scaleX), radY = 3.0 * Math.Max(1.0, scaleY);

        int[][] hIdx = new int[dstW][]; float[][] hWt = new float[dstW][];
        for (int dx = 0; dx < dstW; dx++)
        {
            double center = (dx + 0.5) * scaleX - 0.5;
            int left = Math.Max(0, (int)Math.Floor(center - radX));
            int right = Math.Min(srcW - 1, (int)Math.Ceiling(center + radX));
            int n = right - left + 1;
            int[] idx = new int[n]; float[] wt = new float[n]; double wsum = 0.0;
            for (int k = 0; k < n; k++) { int sx = left + k; double w = Lanczos3((sx - center) / Math.Max(1.0, scaleX)); idx[k] = sx * 4; wt[k] = (float)w; wsum += w; }
            float inv = (float)(1.0 / wsum); for (int k = 0; k < n; k++) wt[k] *= inv;
            hIdx[dx] = idx; hWt[dx] = wt;
        }

        float[] tmp = new float[srcH * dstW * 3];
        for (int y = 0; y < srcH; y++)
        {
            int sRow = y * sData.Stride, tRow = y * dstW * 3;
            for (int dx = 0; dx < dstW; dx++)
            {
                int[] idx = hIdx[dx]; float[] wt = hWt[dx]; float b = 0f, g = 0f, r = 0f;
                for (int k = 0; k < idx.Length; k++) { int si = sRow + idx[k]; float w = wt[k]; b += sBuf[si] * w; g += sBuf[si + 1] * w; r += sBuf[si + 2] * w; }
                int ti = tRow + dx * 3; tmp[ti] = b; tmp[ti + 1] = g; tmp[ti + 2] = r;
            }
        }

        int[][] vIdx = new int[dstH][]; float[][] vWt = new float[dstH][];
        for (int dy = 0; dy < dstH; dy++)
        {
            double center = (dy + 0.5) * scaleY - 0.5;
            int top = Math.Max(0, (int)Math.Floor(center - radY));
            int bot = Math.Min(srcH - 1, (int)Math.Ceiling(center + radY));
            int n = bot - top + 1;
            int[] idx = new int[n]; float[] wt = new float[n]; double wsum = 0.0;
            for (int k = 0; k < n; k++) { int sy = top + k; double w = Lanczos3((sy - center) / Math.Max(1.0, scaleY)); idx[k] = sy * dstW * 3; wt[k] = (float)w; wsum += w; }
            float inv = (float)(1.0 / wsum); for (int k = 0; k < n; k++) wt[k] *= inv;
            vIdx[dy] = idx; vWt[dy] = wt;
        }

        Bitmap dst = new Bitmap(dstW, dstH, PixelFormat.Format32bppArgb);
        BitmapData dData = dst.LockBits(new Rectangle(0, 0, dstW, dstH), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        byte[] dBuf = new byte[dData.Stride * dstH];
        for (int dy = 0; dy < dstH; dy++)
        {
            int[] idx = vIdx[dy]; float[] wt = vWt[dy]; int dRow = dy * dData.Stride;
            for (int dx = 0; dx < dstW; dx++)
            {
                int dx3 = dx * 3; float b = 0f, g = 0f, r = 0f;
                for (int k = 0; k < idx.Length; k++) { int ti = idx[k] + dx3; float w = wt[k]; b += tmp[ti] * w; g += tmp[ti + 1] * w; r += tmp[ti + 2] * w; }
                int di = dRow + dx * 4;
                dBuf[di] = ClampByte(b); dBuf[di + 1] = ClampByte(g); dBuf[di + 2] = ClampByte(r); dBuf[di + 3] = 255;
            }
        }
        Marshal.Copy(dBuf, 0, dData.Scan0, dBuf.Length);
        dst.UnlockBits(dData);
        return dst;
    }

    public static Bitmap ApplyUnsharpMask(Bitmap src, float sigma, float amount, int threshold)
    {
        int w = src.Width, h = src.Height;
        BitmapData sData = src.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] sBuf = new byte[sData.Stride * h];
        Marshal.Copy(sData.Scan0, sBuf, 0, sBuf.Length);
        src.UnlockBits(sData);

        int rad = Math.Max(1, (int)Math.Ceiling(sigma * 2.5f));
        float[] kern = new float[rad * 2 + 1]; float ksum = 0f;
        for (int i = -rad; i <= rad; i++) { float v = (float)Math.Exp(-(i * i) / (2.0 * sigma * sigma)); kern[i + rad] = v; ksum += v; }
        for (int i = 0; i < kern.Length; i++) kern[i] /= ksum;

        float[] tmp = new float[w * h * 3], blur = new float[w * h * 3];
        for (int y = 0; y < h; y++)
        {
            int sRow = y * sData.Stride, tRow = y * w * 3;
            for (int x = 0; x < w; x++)
            {
                float b = 0f, g = 0f, r = 0f;
                for (int k = -rad; k <= rad; k++) { int sx = Math.Max(0, Math.Min(w - 1, x + k)); int si = sRow + sx * 4; float kw = kern[k + rad]; b += sBuf[si] * kw; g += sBuf[si + 1] * kw; r += sBuf[si + 2] * kw; }
                int ti = tRow + x * 3; tmp[ti] = b; tmp[ti + 1] = g; tmp[ti + 2] = r;
            }
        }
        for (int y = 0; y < h; y++)
        {
            int bRow = y * w * 3;
            for (int x = 0; x < w; x++)
            {
                float b = 0f, g = 0f, r = 0f; int x3 = x * 3;
                for (int k = -rad; k <= rad; k++) { int sy = Math.Max(0, Math.Min(h - 1, y + k)); int ti = sy * w * 3 + x3; float kw = kern[k + rad]; b += tmp[ti] * kw; g += tmp[ti + 1] * kw; r += tmp[ti + 2] * kw; }
                int bi = bRow + x3; blur[bi] = b; blur[bi + 1] = g; blur[bi + 2] = r;
            }
        }

        Bitmap dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        BitmapData dData = dst.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        byte[] dBuf = new byte[dData.Stride * h];
        for (int y = 0; y < h; y++)
        {
            int sRow = y * sData.Stride, bRow = y * w * 3, dRow = y * dData.Stride;
            for (int x = 0; x < w; x++)
            {
                int si = sRow + x * 4, bi = bRow + x * 3, di = dRow + x * 4;
                for (int c = 0; c < 3; c++)
                {
                    float diff = sBuf[si + c] - blur[bi + c];
                    dBuf[di + c] = Math.Abs(diff) >= threshold ? ClampByte(sBuf[si + c] + diff * amount) : sBuf[si + c];
                }
                dBuf[di + 3] = sBuf[si + 3];
            }
        }
        Marshal.Copy(dBuf, 0, dData.Scan0, dBuf.Length);
        dst.UnlockBits(dData);
        return dst;
    }

    static byte ClampByte(float v) { int iv = (int)Math.Round(v); return iv < 0 ? (byte)0 : (iv > 255 ? (byte)255 : (byte)iv); }

    static float CatmullRom(float x)
    {
        float ax = Math.Abs(x);
        if (ax >= 2f) return 0f;
        if (ax < 1f) return 1.5f * ax * ax * ax - 2.5f * ax * ax + 1f;
        return -0.5f * ax * ax * ax + 2.5f * ax * ax - 4f * ax + 2f;
    }

    static float[] SeparableGaussian2D(float[] src, int w, int h, float sigma)
    {
        int rad = Math.Max(1, (int)Math.Ceiling(sigma * 2.6f));
        float[] kern = new float[rad * 2 + 1]; float ksum = 0f;
        for (int i = -rad; i <= rad; i++) { float v = (float)Math.Exp(-(i * i) / (2.0 * sigma * sigma)); kern[i + rad] = v; ksum += v; }
        for (int i = 0; i < kern.Length; i++) kern[i] /= ksum;
        float[] tmp = new float[w * h], dst = new float[w * h];
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                float acc = 0f;
                for (int k = -rad; k <= rad; k++) { int sx = x + k; if (sx < 0) sx = 0; else if (sx >= w) sx = w - 1; acc += src[row + sx] * kern[k + rad]; }
                tmp[row + x] = acc;
            }
        }
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                float acc = 0f;
                for (int k = -rad; k <= rad; k++) { int sy = y + k; if (sy < 0) sy = 0; else if (sy >= h) sy = h - 1; acc += tmp[sy * w + x] * kern[k + rad]; }
                dst[row + x] = acc;
            }
        }
        return dst;
    }

    static float SampleBilinear(float[] f, int w, int h, float x, float y)
    {
        if (x < 0f) x = 0f; else if (x > w - 1f) x = w - 1f;
        if (y < 0f) y = 0f; else if (y > h - 1f) y = h - 1f;
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        int x1 = Math.Min(w - 1, x0 + 1), y1 = Math.Min(h - 1, y0 + 1);
        float fx = x - x0, fy = y - y0;
        float v0 = f[y0 * w + x0] * (1f - fx) + f[y0 * w + x1] * fx;
        float v1 = f[y1 * w + x0] * (1f - fx) + f[y1 * w + x1] * fx;
        return v0 * (1f - fy) + v1 * fy;
    }

    static bool[] BuildNearWhite1k(Bitmap tmpl)
    {
        BitmapData tData = tmpl.LockBits(new Rectangle(0, 0, SIZE, SIZE), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        byte[] tBuf = new byte[tData.Stride * SIZE];
        Marshal.Copy(tData.Scan0, tBuf, 0, tBuf.Length);
        tmpl.UnlockBits(tData);
        bool[] core = new bool[SIZE * SIZE], nearW = new bool[SIZE * SIZE];
        for (int y = 0; y < SIZE; y++)
            for (int x = 0; x < SIZE; x++)
            {
                int ti = y * tData.Stride + x * 3;
                if ((tBuf[ti] + tBuf[ti + 1] + tBuf[ti + 2]) / 3.0f >= 244.5f) core[y * SIZE + x] = true;
            }
        for (int y = 0; y < SIZE; y++)
            for (int x = 0; x < SIZE; x++)
            {
                if (!core[y * SIZE + x]) continue;
                for (int ny = Math.Max(0, y - 2); ny <= Math.Min(SIZE - 1, y + 2); ny++)
                    for (int nx = Math.Max(0, x - 2); nx <= Math.Min(SIZE - 1, x + 2); nx++)
                        nearW[ny * SIZE + nx] = true;
            }
        return nearW;
    }

    public static void BuildSilkyCurvedAlphaMasks(Bitmap tmpl, out float[] alpha2kOut, out float[] alpha1kOut)
    {
        BitmapData tData = tmpl.LockBits(new Rectangle(0, 0, SIZE, SIZE), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        byte[] tBuf = new byte[tData.Stride * SIZE];
        Marshal.Copy(tData.Scan0, tBuf, 0, tBuf.Length);
        tmpl.UnlockBits(tData);

        float[] occ1k = new float[SIZE * SIZE];
        bool[] core1k = new bool[SIZE * SIZE];
        for (int y = 0; y < SIZE; y++)
            for (int x = 0; x < SIZE; x++)
            {
                int ti = y * tData.Stride + x * 3;
                float avg = (tBuf[ti] + tBuf[ti + 1] + tBuf[ti + 2]) / 3.0f;
                int pos = y * SIZE + x;
                if (avg >= 244.5f) core1k[pos] = true;
                float c = (avg - 238.0f) / (255.0f - 238.0f);
                occ1k[pos] = c < 0f ? 0f : (c > 1f ? 1f : c);
            }

        bool[] nearW1k = new bool[SIZE * SIZE];
        for (int y = 0; y < SIZE; y++)
            for (int x = 0; x < SIZE; x++)
            {
                if (!core1k[y * SIZE + x]) continue;
                for (int ny = Math.Max(0, y - 2); ny <= Math.Min(SIZE - 1, y + 2); ny++)
                    for (int nx = Math.Max(0, x - 2); nx <= Math.Min(SIZE - 1, x + 2); nx++)
                        nearW1k[ny * SIZE + nx] = true;
            }

        int N2 = SIZE_2K * SIZE_2K;
        float[] field = new float[N2];
        for (int y = 0; y < SIZE_2K; y++)
        {
            float sy = (y + 0.5f) * 0.5f - 0.5f; int iy = (int)Math.Floor(sy); float fy = sy - iy; int row = y * SIZE_2K;
            for (int x = 0; x < SIZE_2K; x++)
            {
                float sx = (x + 0.5f) * 0.5f - 0.5f; int ix = (int)Math.Floor(sx); float fx = sx - ix; float val = 0f;
                for (int dy = -1; dy <= 2; dy++)
                {
                    int py = Math.Max(0, Math.Min(SIZE - 1, iy + dy)); float wy = CatmullRom(dy - fy); float rsum = 0f;
                    for (int dx = -1; dx <= 2; dx++) { int px = Math.Max(0, Math.Min(SIZE - 1, ix + dx)); rsum += occ1k[py * SIZE + px] * CatmullRom(dx - fx); }
                    val += rsum * wy;
                }
                field[row + x] = val < 0f ? 0f : (val > 1f ? 1f : val);
            }
        }

        float[] gField = SeparableGaussian2D(field, SIZE_2K, SIZE_2K, 2.2f);
        float[] jxx = new float[N2], jxy = new float[N2], jyy = new float[N2];
        for (int y = 1; y < SIZE_2K - 1; y++)
        {
            int row = y * SIZE_2K;
            for (int x = 1; x < SIZE_2K - 1; x++)
            {
                int i = row + x;
                float gx = (gField[i + 1] - gField[i - 1]) * 0.5f;
                float gy = (gField[i + SIZE_2K] - gField[i - SIZE_2K]) * 0.5f;
                jxx[i] = gx * gx; jxy[i] = gx * gy; jyy[i] = gy * gy;
            }
        }
        float[] sxx = SeparableGaussian2D(jxx, SIZE_2K, SIZE_2K, 4.0f);
        float[] sxy = SeparableGaussian2D(jxy, SIZE_2K, SIZE_2K, 4.0f);
        float[] syy = SeparableGaussian2D(jyy, SIZE_2K, SIZE_2K, 4.0f);

        bool[] inBand = new bool[N2];
        float[] tangX = new float[N2], tangY = new float[N2], cohArr = new float[N2];
        for (int y = 0; y < SIZE_2K; y++)
        {
            int iy = Math.Max(0, Math.Min(SIZE - 1, (int)Math.Round((y + 0.5f) * 0.5f - 0.5f))); int row = y * SIZE_2K;
            for (int x = 0; x < SIZE_2K; x++)
            {
                int ix = Math.Max(0, Math.Min(SIZE - 1, (int)Math.Round((x + 0.5f) * 0.5f - 0.5f))); int i = row + x;
                if (nearW1k[iy * SIZE + ix] && gField[i] > 0.005f && gField[i] < 0.995f)
                {
                    inBand[i] = true;
                    float a = sxx[i], b = sxy[i], d = syy[i], trace = a + d;
                    if (trace >= 1e-7f)
                    {
                        float diff = a - d, disc = (float)Math.Sqrt(diff * diff + 4f * b * b);
                        float l1 = 0.5f * (trace + disc), l2 = 0.5f * (trace - disc);
                        cohArr[i] = (l1 - l2) / (l1 + l2 + 1e-6f);
                        double theta = 0.5 * Math.Atan2(2.0 * b, diff);
                        tangX[i] = (float)(-Math.Sin(theta)); tangY[i] = (float)(Math.Cos(theta));
                    }
                }
            }
        }

        int tRad = 8; float sigmaT = 3.6f; float[] tKern = new float[tRad * 2 + 1]; float tSum = 0f;
        for (int k = -tRad; k <= tRad; k++) { float w = (float)Math.Exp(-(k * k) / (2.0 * sigmaT * sigmaT)); tKern[k + tRad] = w; tSum += w; }
        for (int k = 0; k < tKern.Length; k++) tKern[k] /= tSum;

        float[] cur = field, nxt = new float[N2]; Array.Copy(cur, nxt, N2);
        for (int pass = 0; pass < 3; pass++)
        {
            for (int y = 2; y < SIZE_2K - 2; y++)
            {
                int row = y * SIZE_2K;
                for (int x = 2; x < SIZE_2K - 2; x++)
                {
                    int i = row + x;
                    if (!inBand[i] || cohArr[i] < 0.08f) { nxt[i] = cur[i]; continue; }
                    float tx = tangX[i], ty = tangY[i], acc = 0f;
                    for (int k = -tRad; k <= tRad; k++) acc += SampleBilinear(cur, SIZE_2K, SIZE_2K, x + k * tx, y + k * ty) * tKern[k + tRad];
                    float blend = (float)Math.Pow(cohArr[i], 1.5);
                    nxt[i] = cur[i] * (1f - blend) + acc * blend;
                }
            }
            float[] swap = cur; cur = nxt; nxt = swap;
        }

        float[] sField = SeparableGaussian2D(cur, SIZE_2K, SIZE_2K, 0.70f);
        float[] alpha2k = new float[N2], alpha2kFor1k = new float[N2];
        float iso = 0.42f, halfRamp2k = 0.95f, halfRamp1k = 1.35f;

        for (int y = 0; y < SIZE_2K; y++)
        {
            int iy = Math.Max(0, Math.Min(SIZE - 1, (int)Math.Round((y + 0.5f) * 0.5f - 0.5f))); int row = y * SIZE_2K;
            for (int x = 0; x < SIZE_2K; x++)
            {
                int ix = Math.Max(0, Math.Min(SIZE - 1, (int)Math.Round((x + 0.5f) * 0.5f - 0.5f))); int i = row + x;
                if (!nearW1k[iy * SIZE + ix]) { alpha2k[i] = 0f; alpha2kFor1k[i] = 0f; continue; }
                float v = sField[i];
                if (v >= 0.995f) { alpha2k[i] = 1f; alpha2kFor1k[i] = 1f; continue; }
                if (v <= 0.005f) { alpha2k[i] = 0f; alpha2kFor1k[i] = 0f; continue; }
                int xm = x > 0 ? x - 1 : 0, xp = x < SIZE_2K - 1 ? x + 1 : SIZE_2K - 1;
                int ym = y > 0 ? y - 1 : 0, yp = y < SIZE_2K - 1 ? y + 1 : SIZE_2K - 1;
                float gx = (sField[row + xp] - sField[row + xm]) * 0.5f;
                float gy = (sField[yp * SIZE_2K + x] - sField[ym * SIZE_2K + x]) * 0.5f;
                float dist = (v - iso) / Math.Max((float)Math.Sqrt(gx * gx + gy * gy), 0.14f);

                float t2 = (dist + halfRamp2k) / (2f * halfRamp2k);
                alpha2k[i] = t2 <= 0f ? 0f : (t2 >= 1f ? 1f : t2 * t2 * (3f - 2f * t2));
                float t1 = (dist + halfRamp1k) / (2f * halfRamp1k);
                alpha2kFor1k[i] = t1 <= 0f ? 0f : (t1 >= 1f ? 1f : t1 * t1 * (3f - 2f * t1));
            }
        }

        float[] alpha1k = new float[SIZE * SIZE];
        for (int y = 0; y < SIZE; y++)
        {
            int r2a = (y * 2) * SIZE_2K, r2b = (y * 2 + 1) * SIZE_2K;
            for (int x = 0; x < SIZE; x++)
            {
                int pos = y * SIZE + x;
                if (!nearW1k[pos]) { alpha1k[pos] = 0f; continue; }
                int x2 = x * 2;
                alpha1k[pos] = 0.25f * (alpha2kFor1k[r2a + x2] + alpha2kFor1k[r2a + x2 + 1] + alpha2kFor1k[r2b + x2] + alpha2kFor1k[r2b + x2 + 1]);
            }
        }
        alpha2kOut = alpha2k; alpha1kOut = alpha1k;
    }

    public static Bitmap ApplySilkyMask1024(Bitmap tmpl, Bitmap design1024, float[] alpha1024)
    {
        bool[] nearW1k = BuildNearWhite1k(tmpl);
        Bitmap outBmp = new Bitmap(SIZE, SIZE, PixelFormat.Format24bppRgb);
        BitmapData tData = tmpl.LockBits(new Rectangle(0, 0, SIZE, SIZE), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        BitmapData dData = design1024.LockBits(new Rectangle(0, 0, SIZE, SIZE), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        BitmapData oData = outBmp.LockBits(new Rectangle(0, 0, SIZE, SIZE), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);

        byte[] tBuf = new byte[tData.Stride * SIZE], dBuf = new byte[dData.Stride * SIZE], oBuf = new byte[oData.Stride * SIZE];
        Marshal.Copy(tData.Scan0, tBuf, 0, tBuf.Length); Marshal.Copy(dData.Scan0, dBuf, 0, dBuf.Length);

        for (int y = 0; y < SIZE; y++)
            for (int x = 0; x < SIZE; x++)
            {
                int pos = y * SIZE + x, ti = y * tData.Stride + x * 3, oi = y * oData.Stride + x * 3, di = y * dData.Stride + x * 4;
                if (!nearW1k[pos]) { oBuf[oi] = tBuf[ti]; oBuf[oi + 1] = tBuf[ti + 1]; oBuf[oi + 2] = tBuf[ti + 2]; continue; }
                float alpha = alpha1024[pos];
                if (alpha <= 0.004f) { oBuf[oi] = tBuf[ti]; oBuf[oi + 1] = tBuf[ti + 1]; oBuf[oi + 2] = tBuf[ti + 2]; }
                else if (alpha >= 0.996f) { oBuf[oi] = dBuf[di]; oBuf[oi + 1] = dBuf[di + 1]; oBuf[oi + 2] = dBuf[di + 2]; }
                else { oBuf[oi] = (byte)Math.Round(241f * (1f - alpha) + dBuf[di] * alpha); oBuf[oi + 1] = (byte)Math.Round(237f * (1f - alpha) + dBuf[di + 1] * alpha); oBuf[oi + 2] = (byte)Math.Round(236f * (1f - alpha) + dBuf[di + 2] * alpha); }
            }

        Marshal.Copy(oBuf, 0, oData.Scan0, oBuf.Length);
        tmpl.UnlockBits(tData); design1024.UnlockBits(dData); outBmp.UnlockBits(oData);
        return outBmp;
    }

    public static Bitmap ApplySilkyMask2048(Bitmap design2048, float[] alpha2048)
    {
        Bitmap out2k = new Bitmap(SIZE_2K, SIZE_2K, PixelFormat.Format24bppRgb);
        BitmapData dData = design2048.LockBits(new Rectangle(0, 0, SIZE_2K, SIZE_2K), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        BitmapData oData = out2k.LockBits(new Rectangle(0, 0, SIZE_2K, SIZE_2K), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
        byte[] dBuf = new byte[dData.Stride * SIZE_2K], oBuf = new byte[oData.Stride * SIZE_2K];
        Marshal.Copy(dData.Scan0, dBuf, 0, dBuf.Length);

        for (int y = 0; y < SIZE_2K; y++)
        {
            int row = y * SIZE_2K;
            for (int x = 0; x < SIZE_2K; x++)
            {
                int oi = y * oData.Stride + x * 3, di = y * dData.Stride + x * 4;
                float alpha = alpha2048[row + x];
                if (alpha <= 0.004f) { oBuf[oi] = 241; oBuf[oi + 1] = 237; oBuf[oi + 2] = 236; }
                else if (alpha >= 0.996f) { oBuf[oi] = dBuf[di]; oBuf[oi + 1] = dBuf[di + 1]; oBuf[oi + 2] = dBuf[di + 2]; }
                else { oBuf[oi] = (byte)Math.Round(241f * (1f - alpha) + dBuf[di] * alpha); oBuf[oi + 1] = (byte)Math.Round(237f * (1f - alpha) + dBuf[di + 1] * alpha); oBuf[oi + 2] = (byte)Math.Round(236f * (1f - alpha) + dBuf[di + 2] * alpha); }
            }
        }

        Marshal.Copy(oBuf, 0, oData.Scan0, oBuf.Length);
        design2048.UnlockBits(dData); out2k.UnlockBits(oData);
        return out2k;
    }

    public static void SaveJpeg(Bitmap bmp, string path, long quality = 98L)
    {
        ImageCodecInfo jpg = null;
        foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") jpg = c;
        using (EncoderParameters ep = new EncoderParameters(1))
        {
            ep.Param[0] = new EncoderParameter(Encoder.Quality, quality);
            bmp.Save(path, jpg, ep);
        }
    }
}
