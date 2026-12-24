using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

public class FireflyLiveryV10
{
    const int SIZE = 1024;
    const int SIZE_2K = 2048;
    const int SS = 4;
    const int MASTER_SIZE = SIZE * SS; // 4096x4096 4x supersampled canvas

    const string PROJ_DIR = @"C:\Users\MoonByul\.gemini\antigravity\scratch\firefly-marian-livery";
    const string LOCAL_ASSETS = @"C:\Users\MoonByul\.gemini\antigravity\scratch\firefly-marian-livery\assets_v9";
    const string SKILL_V9_PATH = @"C:\Users\MoonByul\.gemini\antigravity\scratch\firefly-marian-livery\skill_v9\official_skill_v9.png";
    const string LEFT_NOSKILL_V10_PATH = @"C:\Users\MoonByul\.gemini\antigravity\scratch\firefly-marian-livery\skill_v9\art_side_left_v10_noskill.png";
    const string ART_DIR_FALLBACK = @"C:\Users\MoonByul\.gemini\antigravity\brain\b8ab8ff7-0388-45df-a82d-7d550576c46d";
    const string UPLOAD_DIR_FALLBACK = @"C:\Users\MoonByul\.gemini\antigravity\brain\b8ab8ff7-0388-45df-a82d-7d550576c46d\.user_uploaded";
    const string OUT_DIR = @"C:\Users\MoonByul\.gemini\antigravity\scratch\firefly-marian-livery\output";

    static Bitmap OfficialSkillSprite;

    // Palette A: Bridal Pure Pearl White + Ice Sapphire + Lavender Violet + Champagne Gold + Blush Rose accent
    static readonly Color PearlTop = Color.FromArgb(255, 253, 254, 255);
    static readonly Color PearlBot = Color.FromArgb(255, 245, 248, 253);
    static readonly Color IceSapphire = Color.FromArgb(255, 95, 143, 255);     // #5F8FFF
    static readonly Color DeepSapphire = Color.FromArgb(255, 58, 98, 222);     // #3A62DE
    static readonly Color Lavender = Color.FromArgb(255, 140, 114, 234);       // #8C72EA
    static readonly Color SoftLavender = Color.FromArgb(255, 196, 184, 252);   // #C4B8FC
    static readonly Color Champagne = Color.FromArgb(255, 229, 188, 134);      // #E5BC86
    static readonly Color DeepGold = Color.FromArgb(255, 186, 140, 82);        // #BA8C52
    static readonly Color BlushRose = Color.FromArgb(255, 244, 184, 202);      // #F4B8CA
    static readonly Color InkIndigo = Color.FromArgb(255, 44, 50, 108);        // #2C326C (crisp high-contrast anchor)

    static string ResolveAsset(string filename, string fallbackDir)
    {
        string local = Path.Combine(LOCAL_ASSETS, filename);
        if (File.Exists(local)) return local;
        return Path.Combine(fallbackDir, filename);
    }

    public static void Main(string[] args)
    {
        Directory.CreateDirectory(OUT_DIR);
        Console.WriteLine("=== NIO FIREFLY x NIKKE MARIAN LIVERY v10 (4x SUPERSAMPLED 4096->1024/2048) ===");

        string tmplPath = ResolveAsset("media_1798032447419_b7e5de72.jpg", UPLOAD_DIR_FALLBACK);
        string hoodPath = ResolveAsset("art_hood_1798037307243.jpg", ART_DIR_FALLBACK);
        string rightPath = ResolveAsset("art_side_right_v5_stockings_1798041953991.jpg", ART_DIR_FALLBACK);
        string chibiHeadPath = ResolveAsset("media_1798033921202_f9d47499.png", UPLOAD_DIR_FALLBACK);
        string chibiBodyPath = ResolveAsset("media_1798033921179_28f8b632.jpg", UPLOAD_DIR_FALLBACK);

        if (!File.Exists(SKILL_V9_PATH))
            throw new FileNotFoundException("Verified official skill PNG missing!", SKILL_V9_PATH);
        if (!File.Exists(LEFT_NOSKILL_V10_PATH))
            throw new FileNotFoundException("Verified art_side_left_v10_noskill.png missing!", LEFT_NOSKILL_V10_PATH);

        using (Bitmap tmpl = new Bitmap(tmplPath))
        using (Bitmap skillRaw = new Bitmap(SKILL_V9_PATH))
        using (Bitmap artHoodRaw = new Bitmap(hoodPath))
        using (Bitmap artLeftNoSkill = new Bitmap(LEFT_NOSKILL_V10_PATH))
        using (Bitmap artRightRaw = new Bitmap(rightPath))
        using (Bitmap img7ChibiHead = new Bitmap(chibiHeadPath))
        using (Bitmap img8ChibiBodyRaw = new Bitmap(chibiBodyPath))
        {
            OfficialSkillSprite = skillRaw;
            Console.WriteLine("Loaded official_skill_v9.png: " + skillRaw.Width + "x" + skillRaw.Height + " (" + skillRaw.PixelFormat + ")");
            Console.WriteLine("Loaded art_side_left_v10_noskill.png: " + artLeftNoSkill.Width + "x" + artLeftNoSkill.Height + " (" + artLeftNoSkill.PixelFormat + ")");
            Console.WriteLine("Cutting clean alpha silhouettes for Hood, Right Side & Rear Q-chibi...");

            using (Bitmap artHood = CutoutWhiteBackground(artHoodRaw, 246, 12, false))
            using (Bitmap artRight = CutoutWhiteBackground(artRightRaw, 246, 12, false))
            using (Bitmap chibiBody = CutoutWhiteBackground(img8ChibiBodyRaw, 238, 22, true))
            using (Bitmap master4096 = new Bitmap(MASTER_SIZE, MASTER_SIZE, PixelFormat.Format32bppArgb))
            {
                Console.WriteLine("Rendering 4096x4096 4x supersampled master canvas...");
                using (Graphics g = Graphics.FromImage(master4096))
                {
                    SetupGraphics(g);
                    // Work in exact 0..1024 UV logical coordinates scaled natively by 4x!
                    g.ScaleTransform(SS, SS);

                    // =====================================================
                    // 1. PURE CRISP PEARL WHITE AUTOMOTIVE BASE
                    // =====================================================
                    using (LinearGradientBrush bg = new LinearGradientBrush(
                        new PointF(0, 0), new PointF(SIZE, SIZE), PearlTop, PearlBot))
                    {
                        g.FillRectangle(bg, 0, 0, SIZE, SIZE);
                    }
                    DrawSubtleBgFacets(g);

                    // =====================================================
                    // 2. CONTINUOUS LEFT SIDE (Z5 Driver, 0° upright)
                    //    UV X: 145..805, Y: 650..840 -> 660 x 190 @ 4x (2640x760)
                    //    Uses art_side_left_v10_noskill.png + official_skill_v9.png
                    //    composited cleanly in SourceOver (ZERO white rim around skill!)
                    // =====================================================
                    using (Bitmap leftPanel = BuildLeftSide4x(artLeftNoSkill))
                    {
                        g.DrawImage(leftPanel, new RectangleF(145f, 650f, 660f, 190f));
                    }

                    // =====================================================
                    // 3. CONTINUOUS RIGHT SIDE (Z6 Passenger, rotated 180°)
                    //    UV X: 145..805, Y: 184..374 -> 660 x 190 @ 4x (2640x760)
                    // =====================================================
                    using (Bitmap rightPanel = BuildRightSide4x(artRight))
                    {
                        DrawRotated(g, rightPanel, 145f + 330f, 184f + 95f, 660f, 190f, 180f);
                    }

                    // =====================================================
                    // 4. FRONT ASSEMBLY: HOOD + FRONT BUMPER (404x290 @ 4x)
                    //    Rotated +90° CW centered at (145f, 511.5f)
                    //    X = 290 - v, Y = 309.5 + u
                    // =====================================================
                    using (Bitmap frontUnit = BuildFrontAssembly4x(artHood))
                    {
                        DrawRotated(g, frontUnit, 145f, 511.5f, 404f, 290f, 90f);
                    }

                    // =====================================================
                    // 5. UNIFIED SEAMLESS ROOF + A-PILLARS + REAR CROWN +
                    //    REAR HATCH + C-PILLAR DYNAMIC RING (ONE continuous pass!)
                    //    v10: Rear-to-Front upright (-90° CCW) + Luxury Bridal Serif MARIAN!
                    // =====================================================
                    DrawUnifiedRoofAndPillars(g);

                    // =====================================================
                    // 6. C-PILLAR FLAT SAFE-ZONE Q-CHIBIS (drawn ON TOP of
                    //    C-pillar ring so ZERO overwriting and ZERO occlusion!)
                    // =====================================================
                    DrawCPillarChibiAccents(g, img7ChibiHead);

                    // =====================================================
                    // 7. REAR TAILGATE + REAR BUMPER (404x166 @ 4x)
                    //    Rotated -90° CCW centered at (899f, 511.5f)
                    //    X = 816 + v, Y = 713.5 - u
                    // =====================================================
                    using (Bitmap rearUnit = BuildRearAssembly4x(chibiBody))
                    {
                        DrawRotated(g, rearUnit, 899f, 511.5f, 404f, 166f, -90f);
                    }

                    // =====================================================
                    // 8. SIDE MIRRORS (x4) & 8 TINY DETACHED PARTS
                    // =====================================================
                    DrawMirrors(g);
                    DrawTinyDetachedParts(g);
                }

                // =========================================================
                // 9. SILKY STRUCTURE-TENSOR SUB-PIXEL CURVED UV MASK (2048 + 1024)
                //    Eliminates 1px JPEG stairsteps along shallow curves while
                //    keeping 3px door shutlines open, sharp corners crisp, and
                //    outer gray background (>2px@1k / >4px@2k) 100% BIT-IDENTICAL!
                // =========================================================
                Console.WriteLine("Computing structure-tensor tangent-smoothed sub-pixel UV mask (2048 + 1024)...");
                float[] alpha2048;
                float[] alpha1024;
                BuildSilkyCurvedAlphaMasks(tmpl, out alpha2048, out alpha1024);

                Console.WriteLine("Lanczos-3 downsampling 4096 -> 1024 + controlled Unsharp Mask...");
                using (Bitmap design1024Raw = Lanczos3Downsample(master4096, SIZE, SIZE))
                using (Bitmap design1024Sharp = ApplyUnsharpMask(design1024Raw, 0.80f, 0.36f, 4))
                using (Bitmap final1024 = ApplySilkyMask1024(tmpl, design1024Sharp, alpha1024))
                {
                    string png1024 = Path.Combine(OUT_DIR, "firefly_marian_v10_1024.png");
                    string mainPng = Path.Combine(OUT_DIR, "firefly_marian_livery_1024.png");
                    string jpg1024 = Path.Combine(OUT_DIR, "firefly_marian_v10_1024.jpg");
                    string mainJpg = Path.Combine(OUT_DIR, "firefly_marian_livery_1024.jpg");

                    final1024.Save(png1024, ImageFormat.Png);
                    final1024.Save(mainPng, ImageFormat.Png);
                    SaveJpeg(final1024, jpg1024, 98L);
                    SaveJpeg(final1024, mainJpg, 98L);

                    Console.WriteLine("Saved 1024 lossless PNG: " + png1024);
                    Console.WriteLine("Saved 1024 HQ JPG (Q=98): " + jpg1024);

                    RunAutomatedVerification1024(tmpl, final1024);

                    Console.WriteLine("Lanczos-3 downsampling 4096 -> 2048 + gentle Unsharp Mask...");
                    using (Bitmap design2048Raw = Lanczos3Downsample(master4096, SIZE_2K, SIZE_2K))
                    using (Bitmap design2048Sharp = ApplyUnsharpMask(design2048Raw, 0.85f, 0.30f, 3))
                    using (Bitmap final2048 = ApplySilkyMask2048(design2048Sharp, alpha2048))
                    {
                        string png2048 = Path.Combine(OUT_DIR, "firefly_marian_v10_2048.png");
                        final2048.Save(png2048, ImageFormat.Png);
                        Console.WriteLine("Saved 2048 Hi-Res PNG: " + png2048);
                        RunAutomatedVerification2048(tmpl, final2048);

                        // Generate QA sheets
                        GeneratePartsSheet(final1024, Path.Combine(OUT_DIR, "firefly_marian_parts_sheet.png"));
                        GenerateSeamCheckSheet(final1024, Path.Combine(OUT_DIR, "firefly_marian_seam_check.png"));
                        GenerateUvPreviewOverlay(final1024, Path.Combine(OUT_DIR, "firefly_marian_uv_preview.png"));
                        GenerateArtShowcase(artHood, artLeftNoSkill, artRight, Path.Combine(OUT_DIR, "firefly_marian_original_arts.png"));
                        GenerateV10CompareSheet(final1024, final2048, Path.Combine(OUT_DIR, "firefly_marian_v10_clarity_compare.png"));
                    }
                }
            }
        }
        Console.WriteLine("V10 BUILD COMPLETE!");
    }

    static void SetupGraphics(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.CompositingMode = CompositingMode.SourceOver;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
    }

    static void DrawRotated(Graphics g, Image img, float cx, float cy, float w, float h, float deg)
    {
        Matrix old = g.Transform;
        g.TranslateTransform(cx, cy);
        g.RotateTransform(deg);
        g.DrawImage(img, new RectangleF(-w / 2f, -h / 2f, w, h));
        g.Transform = old;
    }

    static void DrawSubtleBgFacets(Graphics g)
    {
        PointF[][] facets = new PointF[][] {
            new PointF[] { new PointF(0, 0), new PointF(340, 0), new PointF(180, 420), new PointF(0, 260) },
            new PointF[] { new PointF(680, 0), new PointF(1024, 0), new PointF(1024, 380), new PointF(760, 200) },
            new PointF[] { new PointF(640, 1024), new PointF(1024, 620), new PointF(1024, 1024) }
        };
        using (SolidBrush b = new SolidBrush(Color.FromArgb(14, 120, 148, 238)))
        {
            foreach (var p in facets) g.FillPolygon(b, p);
        }
    }

    // =========================================================================
    // 1. FRONT ASSEMBLY: HOOD (v:16..140, u:76..326) + FRONT BUMPER (v:177..271)
    //    Rendered at 4x (1616x1160), rotated +90° CW centered at (145, 511.5)
    //    X = 290 - v, Y = 309.5 + u
    //    Safe lower front bumper band (#6): v:224..254, u:75..328
    // =========================================================================
    static Bitmap BuildFrontAssembly4x(Bitmap artHood)
    {
        int W = 404, H = 290;
        Bitmap bmp = new Bitmap(W * SS, H * SS, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            SetupGraphics(g);
            g.ScaleTransform(SS, SS);
            g.Clear(PearlTop);

            DrawSoftGlow(g, 134, 86, 94, 74, Color.FromArgb(38, 166, 186, 255));

            PointF[] mainBand = {
                new PointF(214, -6), new PointF(346, -6),
                new PointF(252, 296), new PointF(132, 296)
            };
            FillPatternedPolygon(g, mainBand, IceSapphire, Lavender, new PointF(180, 0), new PointF(300, 290), true, 101);

            PointF[] upperRightBand = {
                new PointF(352, -6), new PointF(412, -6),
                new PointF(342, 296), new PointF(260, 296)
            };
            FillPatternedPolygon(g, upperRightBand, SoftLavender, Color.FromArgb(255, 154, 134, 242), new PointF(260, 0), new PointF(404, 290), true, 102);

            PointF[] blushSlice = {
                new PointF(196, -6), new PointF(211, -6),
                new PointF(126, 296), new PointF(114, 296)
            };
            FillPatternedPolygon(g, blushSlice, BlushRose, Color.FromArgb(255, 252, 214, 224), new PointF(180, 0), new PointF(120, 290), false, 103);

            PointF[] goldLine1 = { new PointF(185, -6), new PointF(192, -6), new PointF(108, 296), new PointF(102, 296) };
            using (SolidBrush gb = new SolidBrush(Champagne)) g.FillPolygon(gb, goldLine1);
            PointF[] goldLine2 = { new PointF(344, -6), new PointF(351, -6), new PointF(258, 296), new PointF(251, 296) };
            using (SolidBrush gb = new SolidBrush(Champagne)) g.FillPolygon(gb, goldLine2);

            DrawShard(g, new PointF[] { new PointF(220, 14), new PointF(274, 2), new PointF(238, 62) }, Color.FromArgb(140, 255, 255, 255));
            DrawShard(g, new PointF[] { new PointF(286, 54), new PointF(362, 18), new PointF(318, 106) }, Color.FromArgb(115, 255, 255, 255));
            DrawShard(g, new PointF[] { new PointF(146, 178), new PointF(226, 148), new PointF(192, 212) }, Color.FromArgb(145, 244, 184, 202));
            DrawShard(g, new PointF[] { new PointF(76, 226), new PointF(146, 202), new PointF(116, 258) }, Color.FromArgb(195, 140, 114, 234));
            DrawShard(g, new PointF[] { new PointF(40, 254), new PointF(96, 230), new PointF(78, 268) }, Color.FromArgb(175, 229, 188, 134));
            DrawShard(g, new PointF[] { new PointF(340, 214), new PointF(394, 190), new PointF(376, 248) }, Color.FromArgb(195, 95, 143, 255));

            DrawSinglePetal(g, 74, 34, 24f, 11f, Color.FromArgb(155, 244, 184, 202));
            DrawSinglePetal(g, 54, 114, -38f, 11f, Color.FromArgb(145, 198, 186, 252));
            DrawSinglePetal(g, 92, 132, 52f, 9f, Color.FromArgb(140, 229, 188, 134));
            DrawFourPointStar(g, 66, 72, 6.2f, Color.FromArgb(225, 95, 143, 255));
            DrawFourPointStar(g, 66, 72, 3.2f, Color.White);

            DrawGiantItashaWord(g, "MARIAN", 252f, 55f, 34.5f, -22f, -0.22f,
                Color.FromArgb(255, 242, 247, 255), Color.FromArgb(255, 166, 190, 255), InkIndigo, 3.3f, 1.5f, true);

            Matrix old = g.Transform;
            g.TranslateTransform(134f, 84f);
            g.RotateTransform(-7f);
            DrawCharacterWithWhiteRim(g, artHood, -75f, -73f, 150f, 150f, 1.8f);
            g.Transform = old;

            DrawStrokedScriptOverlay(g, "Last Affection", 262f, 100f, 20.5f, -22f,
                BlushRose, Color.FromArgb(255, 124, 92, 224), Color.White, 3.4f, InkIndigo);

            // SAFE LOWER FRONT BUMPER BAND (v: 224..254, u: 75..328)
            DrawOfficialSkill(g, 202f, 241f, 54f, 0f);
            DrawSmallNikkeBadge(g, 276f, 227f, 42f, Color.White, Color.FromArgb(255, 246, 242, 255), InkIndigo);

            DrawTinySparkles(g, 26, 20, 10, W - 52, 130, 901);
        }
        return bmp;
    }

    // =========================================================================
    // 2. UNIFIED SEAMLESS ROOF + A-PILLARS + REAR CROWN + REAR HATCH + C-PILLARS
    //    Drawn directly in global 0..1024 UV coordinates (4x supersampled!)
    //    v10 UPGRADES (#12):
    //      - Rear-to-Front upright orientation (-90° CCW on UV, matching rear-over-roof 3D camera!)
    //      - Refined luxury bridal serif M A R I A N (Palatino Linotype, wide optical tracking,
    //        indigo->sapphire->lavender gradient + crisp white halo + champagne-gold filigree!)
    //      - All elements strictly inside shark-fin-safe box X:416..604, Y:462..561!
    // =========================================================================
    static void DrawUnifiedRoofAndPillars(Graphics g)
    {
        // --- A. A-PILLARS (X: 248..400) seamlessly entering Roof wings at X=394 ---
        PointF[] aRight = {
            new PointF(248, 338), new PointF(400, 384),
            new PointF(400, 422), new PointF(248, 366)
        };
        FillPatternedPolygon(g, aRight, Lavender, BlushRose, new PointF(248, 340), new PointF(400, 420), false, 505);
        using (Pen p = new Pen(Champagne, 2.4f)) g.DrawLine(p, 248, 366, 396, 420);

        PointF[] aLeft = {
            new PointF(248, 658), new PointF(400, 602),
            new PointF(400, 640), new PointF(248, 686)
        };
        FillPatternedPolygon(g, aLeft, IceSapphire, Lavender, new PointF(248, 686), new PointF(400, 604), false, 501);
        using (Pen p = new Pen(Champagne, 2.4f)) g.DrawLine(p, 248, 658, 396, 604);

        // --- B. PURE PEARL WHITE UNIFIED ROOF -> REAR CROWN -> REAR HATCH BASE ---
        using (SolidBrush pearlB = new SolidBrush(PearlTop))
        {
            g.FillRectangle(pearlB, 390f, 386f, 434f, 252f);
        }
        DrawSoftGlow(g, 508f, 511.5f, 92f, 52f, Color.FromArgb(26, 168, 186, 252));

        // --- C. UNIFIED RIGHT WING + RIGHT C-PILLAR DYNAMIC RING (ZERO seam at X=622!) ---
        PointF[] rightWingUnified = {
            new PointF(390, 360), new PointF(636, 360),
            new PointF(662, 290), new PointF(724, 246),
            new PointF(790, 286), new PointF(762, 342),
            new PointF(738, 368), new PointF(826, 368),
            new PointF(826, 436), new PointF(390, 436)
        };
        FillPatternedPolygon(g, rightWingUnified, Lavender, SoftLavender, new PointF(390, 360), new PointF(824, 436), true, 502);
        using (Pen gp = new Pen(Champagne, 2.6f)) g.DrawLine(gp, 636, 386, 712, 268);

        PointF[] rightBlush = {
            new PointF(390, 436), new PointF(826, 436),
            new PointF(826, 448), new PointF(390, 448)
        };
        FillPatternedPolygon(g, rightBlush, BlushRose, Color.FromArgb(255, 252, 214, 224), new PointF(390, 436), new PointF(826, 448), false, 504);

        // --- D. UNIFIED LEFT WING + LEFT C-PILLAR DYNAMIC RING (ZERO seam at X=622!) ---
        PointF[] leftWingUnified = {
            new PointF(390, 587), new PointF(826, 587),
            new PointF(826, 656), new PointF(738, 656),
            new PointF(762, 682), new PointF(790, 738),
            new PointF(724, 778), new PointF(662, 734),
            new PointF(636, 664), new PointF(390, 664)
        };
        FillPatternedPolygon(g, leftWingUnified, IceSapphire, DeepSapphire, new PointF(390, 587), new PointF(824, 664), true, 503);
        using (Pen gp = new Pen(Champagne, 2.6f)) g.DrawLine(gp, 636, 638, 712, 756);

        PointF[] leftAccent = {
            new PointF(390, 575), new PointF(826, 575),
            new PointF(826, 587), new PointF(390, 587)
        };
        FillPatternedPolygon(g, leftAccent, SoftLavender, Lavender, new PointF(390, 575), new PointF(826, 587), false, 506);

        // --- E. SYMMETRIC TRANSLUCENT SPEED SLASHES ACROSS BOTH WINGS ---
        DrawShard(g, new PointF[] { new PointF(438, 386), new PointF(452, 386), new PointF(476, 448), new PointF(462, 448) }, Color.FromArgb(115, 255, 255, 255));
        DrawShard(g, new PointF[] { new PointF(438, 638), new PointF(452, 638), new PointF(476, 575), new PointF(462, 575) }, Color.FromArgb(115, 255, 255, 255));
        DrawShard(g, new PointF[] { new PointF(552, 386), new PointF(566, 386), new PointF(590, 448), new PointF(576, 448) }, Color.FromArgb(115, 255, 255, 255));
        DrawShard(g, new PointF[] { new PointF(552, 638), new PointF(566, 638), new PointF(590, 575), new PointF(576, 575) }, Color.FromArgb(115, 255, 255, 255));

        // --- F. CONTINUOUS ZERO-STEP CHAMPAGNE-GOLD & INNER ACCENT PINSTRIPES ---
        using (SolidBrush gb = new SolidBrush(Champagne))
        {
            g.FillRectangle(gb, 390f, 450f, 436f, 3.0f);
            g.FillRectangle(gb, 390f, 570f, 436f, 3.0f);
        }
        using (SolidBrush ab = new SolidBrush(Color.FromArgb(175, 140, 114, 234)))
        {
            g.FillRectangle(ab, 390f, 456.2f, 436f, 1.4f);
            g.FillRectangle(ab, 390f, 565.4f, 436f, 1.4f);
        }

        // --- G. ROOF CENTERPIECE: REAR-TO-FRONT UPRIGHT (-90° CCW), INSIDE X:416..604, Y:462..561 ---
        // Standing behind the car (+X) looking forward (-X):
        //   TOP = -X (front windshield), BOTTOM = +X (rear crown, 20px clear of X=622 shark-fin!)
        //   LEFT = +Y (driver side), RIGHT = -Y (passenger side)

        // Top (front) sleek forward-pointing IceSapphire V-chevron (X: 418..436, tip pointing forward -X!)
        using (Pen vp = new Pen(Color.FromArgb(185, 95, 143, 255), 2.1f))
        {
            g.DrawLines(vp, new PointF[] { new PointF(436f, 474f), new PointF(418f, 511.5f), new PointF(436f, 549f) });
        }
        // Bottom (rear) sleek Champagne V-chevron framing base (X: 584..602 — 20px clear of shark-fin X=622!)
        using (Pen vp = new Pen(Color.FromArgb(190, 229, 188, 134), 2.1f))
        {
            g.DrawLines(vp, new PointF[] { new PointF(584f, 474f), new PointF(602f, 511.5f), new PointF(584f, 549f) });
        }

        // Delicate flanking gold bars beside official skill emblem (at X=468)
        using (Pen lp = new Pen(Color.FromArgb(190, 229, 188, 134), 1.5f))
        {
            g.DrawLine(lp, 468f, 463f, 468f, 474f);
            g.DrawLine(lp, 468f, 549f, 468f, 560f);
        }

        // 1. Authentic Official Skill Emblem at TOP (X=468, Y=511.5, drawSize=108px, rotated -90° CCW!)
        DrawOfficialSkill(g, 468f, 511.5f, 108f, -90f);

        // 2. Refined Luxury Bridal Serif "M A R I A N" (Palatino Linotype, wide tracking, -90° CCW!)
        DrawLuxuryBridalSerifWord(g, "MARIAN", 522f, 511.5f, 19.5f, 3.6f, -90f);

        // 3. Delicate Champagne-Gold Bridal Filigree Divider (——— ◇ ———) between MARIAN & Last Affection
        using (Pen fp = new Pen(Color.FromArgb(210, 212, 168, 110), 1.2f))
        {
            g.DrawLine(fp, 538.5f, 480f, 538.5f, 505.5f);
            g.DrawLine(fp, 538.5f, 517.5f, 538.5f, 543f);
        }
        DrawFourPointStar(g, 538.5f, 511.5f, 3.6f, DeepGold);
        DrawFourPointStar(g, 538.5f, 511.5f, 1.8f, Champagne);

        // 4. High-Contrast Flowing Script "Last Affection" cleanly below divider (X=557, Y=511.5, -90° CCW!)
        Matrix oldT = g.Transform;
        g.TranslateTransform(557f, 511.5f);
        g.RotateTransform(-90f);
        DrawStrokedScriptOverlay(g, "Last Affection", 0f, 0f, 18.8f, 0f,
            DeepSapphire, Lavender, Color.White, 2.2f, Color.FromArgb(175, 44, 50, 108));
        g.Transform = oldT;

        // Clean delicate floating bridal petals inside Roof Safe Box (strictly inside X:416..604!)
        DrawSinglePetal(g, 442f, 480f, -65f, 7.2f, Color.FromArgb(165, 244, 184, 202));
        DrawSinglePetal(g, 442f, 543f, 65f, 7.2f, Color.FromArgb(160, 196, 184, 252));
        DrawSinglePetal(g, 578f, 482f, 40f, 6.8f, Color.FromArgb(160, 229, 188, 134));
        DrawSinglePetal(g, 578f, 541f, -40f, 6.8f, Color.FromArgb(160, 244, 184, 202));
    }

    // Refined luxury bridal serif typography helper (Palatino Linotype + custom optical wide tracking +
    // deep-indigo->sapphire->lavender gradient + crisp white halo + champagne-gold diamond flourishes!)
    static void DrawLuxuryBridalSerifWord(Graphics g, string word, float cx, float cy, float fontSize, float trackingPx, float rotDeg)
    {
        Matrix old = g.Transform;
        g.TranslateTransform(cx, cy);
        g.RotateTransform(rotDeg);

        using (FontFamily ff = new FontFamily("Palatino Linotype"))
        using (StringFormat sf = StringFormat.GenericTypographic)
        {
            sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
            int n = word.Length;
            GraphicsPath[] glyphs = new GraphicsPath[n];
            RectangleF[] bounds = new RectangleF[n];
            float totalW = 0f;

            for (int i = 0; i < n; i++)
            {
                glyphs[i] = new GraphicsPath();
                glyphs[i].AddString(word[i].ToString(), ff, (int)FontStyle.Bold, fontSize, new PointF(0, 0), sf);
                bounds[i] = glyphs[i].GetBounds();
                totalW += bounds[i].Width;
                if (i < n - 1) totalW += trackingPx;
            }

            using (GraphicsPath combined = new GraphicsPath())
            {
                float curX = -totalW / 2f;
                for (int i = 0; i < n; i++)
                {
                    // Align all uppercase baselines cleanly using glyph top/height centroid
                    Matrix m = new Matrix();
                    m.Translate(curX - bounds[i].Left, 0f);
                    glyphs[i].Transform(m);
                    combined.AddPath(glyphs[i], false);
                    curX += bounds[i].Width + trackingPx;
                    glyphs[i].Dispose();
                }

                RectangleF cb = combined.GetBounds();
                Matrix centerY = new Matrix();
                centerY.Translate(0f, -(cb.Top + cb.Height / 2f));
                combined.Transform(centerY);
                cb = combined.GetBounds();

                // 1. Whisper-soft sapphire drop shadow for crisp floating poise on Pearl White
                using (GraphicsPath sh = (GraphicsPath)combined.Clone())
                {
                    Matrix sm = new Matrix();
                    sm.Translate(0.7f, 1.0f);
                    sh.Transform(sm);
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(58, 58, 88, 175)))
                        g.FillPath(sb, sh);
                }

                // 2. Crisp pure-white bridal halo
                using (Pen wp = new Pen(Color.White, 2.8f) { LineJoin = LineJoin.Round })
                    g.DrawPath(wp, combined);

                // 3. Subtle champagne-gold luxury rim hairline
                using (Pen gp = new Pen(Color.FromArgb(145, 212, 168, 110), 1.0f) { LineJoin = LineJoin.Round })
                    g.DrawPath(gp, combined);

                // 4. Sculpted Deep Indigo -> Royal Sapphire -> Bridal Lavender gradient fill
                if (cb.Width > 0 && cb.Height > 0)
                {
                    using (LinearGradientBrush lb = new LinearGradientBrush(
                        new PointF(cb.Left, cb.Top), new PointF(cb.Left, cb.Bottom),
                        InkIndigo, Color.FromArgb(255, 96, 108, 224)))
                    {
                        ColorBlend blend = new ColorBlend();
                        blend.Colors = new Color[] {
                            InkIndigo,
                            DeepSapphire,
                            Color.FromArgb(255, 118, 96, 222)
                        };
                        blend.Positions = new float[] { 0.0f, 0.52f, 1.0f };
                        lb.InterpolationColors = blend;
                        g.FillPath(lb, combined);
                    }
                }

                // 5. Flanking delicate Champagne-Gold bridal sparkle flourishes (✦  M A R I A N  ✦)
                float starOff = totalW / 2f + 6.5f;
                if (starOff < 46f)
                {
                    DrawFourPointStar(g, -starOff, 0f, 3.0f, Champagne);
                    DrawFourPointStar(g, starOff, 0f, 3.0f, Champagne);
                }
            }
        }
        g.Transform = old;
    }

    // =========================================================================
    // 3. C-PILLAR FLAT SAFE-ZONE Q-CHIBI SIGNATURES (ZERO OCCLUSION!)
    // =========================================================================
    static void DrawCPillarChibiAccents(Graphics g, Bitmap img7ChibiHead)
    {
        DrawPeekingChibiSticker(g, img7ChibiHead, 740f, 720f, 38f, 8f);
        DrawPeekingChibiSticker(g, img7ChibiHead, 740f, 304f, 38f, 180f - 8f);
    }

    // =========================================================================
    // 4. LEFT SIDE / DRIVER SIDE (Z5, 0° upright, 660x190 @ 4x = 2640x760)
    //    v10 UPGRADE (#12 & #14):
    //      - Uses art_side_left_v10_noskill.png (AI skill cleanly erased!)
    //      - Composites official_skill_v9.png in SourceOver AFTER DrawCharacterWithWhiteRim
    //        at exact normalized palm coords (0.261161, 0.263228), scale 0.152*charW, 0°!
    //        -> ZERO chunky white rim around the skill!
    // =========================================================================
    static Bitmap BuildLeftSide4x(Bitmap artLeftNoSkill)
    {
        int W = 660, H = 190;
        Bitmap bmp = new Bitmap(W * SS, H * SS, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            SetupGraphics(g);
            g.ScaleTransform(SS, SS);
            g.Clear(PearlTop);

            PointF[] frontSlash = {
                new PointF(-10, 42), new PointF(210, 42),
                new PointF(145, 195), new PointF(-10, 195)
            };
            FillPatternedPolygon(g, frontSlash, IceSapphire, Lavender, new PointF(0, 42), new PointF(200, 190), true, 301);

            PointF[] midRibbonBand = {
                new PointF(175, 195), new PointF(285, 195),
                new PointF(515, 22), new PointF(405, 22)
            };
            FillPatternedPolygon(g, midRibbonBand, SoftLavender, IceSapphire, new PointF(200, 190), new PointF(500, 22), true, 302);

            PointF[] rearBand = {
                new PointF(472, 195), new PointF(670, 195),
                new PointF(670, 8), new PointF(568, 8)
            };
            FillPatternedPolygon(g, rearBand, Lavender, DeepSapphire, new PointF(480, 190), new PointF(660, 10), true, 303);

            PointF[] blushCut = { new PointF(148, 195), new PointF(168, 195), new PointF(240, 42), new PointF(220, 42) };
            FillPatternedPolygon(g, blushCut, BlushRose, Color.FromArgb(255, 250, 210, 222), new PointF(148, 195), new PointF(240, 42), false, 304);
            PointF[] goldCut1 = { new PointF(242, 42), new PointF(249, 42), new PointF(176, 195), new PointF(170, 195) };
            using (SolidBrush gb = new SolidBrush(Champagne)) g.FillPolygon(gb, goldCut1);
            PointF[] goldCut2 = { new PointF(558, 8), new PointF(565, 8), new PointF(468, 195), new PointF(461, 195) };
            using (SolidBrush gb = new SolidBrush(Champagne)) g.FillPolygon(gb, goldCut2);

            DrawShard(g, new PointF[] { new PointF(12, 86), new PointF(96, 52), new PointF(54, 134) }, Color.FromArgb(140, 255, 255, 255));
            DrawShard(g, new PointF[] { new PointF(295, 118), new PointF(392, 64), new PointF(352, 152) }, Color.FromArgb(130, 255, 255, 255));
            DrawShard(g, new PointF[] { new PointF(420, 128), new PointF(538, 66), new PointF(492, 156) }, Color.FromArgb(155, 244, 184, 202));

            DrawSinglePetal(g, 56, 78, -28f, 10f, Color.FromArgb(165, 255, 255, 255));
            DrawSinglePetal(g, 146, 118, 32f, 10f, Color.FromArgb(155, 244, 184, 202));

            // 1. Draw clean no-skill Left Side Marian WITH crisp white die-cut rim
            float charX = 142f, charY = 36f, charW = 246f, charH = 138f;
            DrawCharacterWithWhiteRim(g, artLeftNoSkill, charX, charY, charW, charH, 1.7f);

            // 2. Composite TRUE authentic official_skill_v9.png directly over her raised gloved palm
            //    in SourceOver (ZERO white rim around the skill!) using #14 exact normalized ratios:
            //    lx = 206.25, ly = 72.33 -> UV X = 351.25, Y = 722.33 (100% clear of L-CAM, shutlines & L-HDL1!)
            float skillCx = charX + 0.261161f * charW;
            float skillCy = charY + 0.263228f * charH;
            float skillDrawSize = 0.152f * charW; // 37.39px (within #14's 0.143..0.155 recommended band!)
            DrawOfficialSkill(g, skillCx, skillCy, skillDrawSize, 0f);

            // SAFE LEFT REAR DOOR ZONE (lx: 370..480, ly: 50..162)
            DrawSmallNikkeBadge(g, 376f, 52f, 42f, Color.White, Color.FromArgb(255, 246, 242, 255), InkIndigo);
            DrawGiantItashaWord(g, "MARIAN", 426f, 96f, 27.5f, -4f, -0.20f,
                Color.FromArgb(255, 246, 250, 255), SoftLavender, InkIndigo, 3.0f, 1.4f, true);
            DrawStrokedScriptOverlay(g, "Last Affection", 426f, 136f, 19.0f, -5f,
                Color.FromArgb(255, 96, 140, 255), Color.FromArgb(255, 152, 108, 240), Color.White, 3.4f, InkIndigo);

            DrawSinglePetal(g, 456, 62, 26f, 9f, Color.FromArgb(165, 244, 184, 202));
            DrawTinySparkles(g, 24, 48, 12, 460, 108, 305);
        }
        return bmp;
    }

    // =========================================================================
    // 5. RIGHT SIDE / PASSENGER SIDE (Z6, 660x190 @ 4x = 2640x760 -> rotated 180°)
    // =========================================================================
    static Bitmap BuildRightSide4x(Bitmap artRight)
    {
        int W = 660, H = 190;
        Bitmap bmp = new Bitmap(W * SS, H * SS, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            SetupGraphics(g);
            g.ScaleTransform(SS, SS);
            g.Clear(PearlTop);

            PointF[] rearBand = {
                new PointF(-10, 8), new PointF(92, 8),
                new PointF(188, 195), new PointF(-10, 195)
            };
            FillPatternedPolygon(g, rearBand, DeepSapphire, Lavender, new PointF(0, 10), new PointF(180, 190), true, 401);

            PointF[] midRibbonBand = {
                new PointF(145, 22), new PointF(255, 22),
                new PointF(485, 195), new PointF(375, 195)
            };
            FillPatternedPolygon(g, midRibbonBand, IceSapphire, SoftLavender, new PointF(160, 22), new PointF(460, 190), true, 402);

            PointF[] frontSlash = {
                new PointF(450, 42), new PointF(670, 42),
                new PointF(670, 195), new PointF(515, 195)
            };
            FillPatternedPolygon(g, frontSlash, Lavender, IceSapphire, new PointF(460, 42), new PointF(660, 190), true, 403);

            PointF[] blushCut = { new PointF(420, 42), new PointF(440, 42), new PointF(512, 195), new PointF(492, 195) };
            FillPatternedPolygon(g, blushCut, BlushRose, Color.FromArgb(255, 250, 210, 222), new PointF(420, 42), new PointF(512, 195), false, 404);
            PointF[] goldCut1 = { new PointF(411, 42), new PointF(418, 42), new PointF(490, 195), new PointF(484, 195) };
            using (SolidBrush gb = new SolidBrush(Champagne)) g.FillPolygon(gb, goldCut1);
            PointF[] goldCut2 = { new PointF(95, 8), new PointF(102, 8), new PointF(199, 195), new PointF(192, 195) };
            using (SolidBrush gb = new SolidBrush(Champagne)) g.FillPolygon(gb, goldCut2);

            DrawShard(g, new PointF[] { new PointF(564, 52), new PointF(648, 86), new PointF(606, 134) }, Color.FromArgb(140, 255, 255, 255));
            DrawShard(g, new PointF[] { new PointF(268, 64), new PointF(365, 118), new PointF(308, 152) }, Color.FromArgb(130, 255, 255, 255));
            DrawShard(g, new PointF[] { new PointF(122, 66), new PointF(240, 128), new PointF(168, 156) }, Color.FromArgb(155, 244, 184, 202));

            DrawSinglePetal(g, 604, 78, 28f, 10f, Color.FromArgb(165, 255, 255, 255));
            DrawSinglePetal(g, 514, 118, -32f, 10f, Color.FromArgb(155, 244, 184, 202));

            // SAFE RIGHT REAR DOOR ZONE (lx: 180..290, ly: 50..162)
            DrawSmallNikkeBadge(g, 186f, 51f, 42f, Color.White, Color.FromArgb(255, 246, 242, 255), InkIndigo);
            DrawGiantItashaWord(g, "MARIAN", 220f, 94f, 26.0f, 4f, -0.20f,
                Color.FromArgb(255, 246, 250, 255), SoftLavender, InkIndigo, 3.0f, 1.4f, true);
            DrawCharacterWithWhiteRim(g, artRight, 268f, 35f, 234f, 132f, 1.8f);
            DrawStrokedScriptOverlay(g, "Last Affection", 220f, 135f, 18.5f, 5f,
                BlushRose, Color.FromArgb(255, 96, 140, 255), Color.White, 3.4f, InkIndigo);

            DrawSinglePetal(g, 204, 148, -24f, 9f, Color.FromArgb(165, 244, 184, 202));
            DrawTinySparkles(g, 176, 48, 12, 460, 108, 405);
        }
        return bmp;
    }

    // =========================================================================
    // 6. REAR TAILGATE + REAR BUMPER (Z8, 404x166 @ 4x -> rotated -90° CCW)
    // =========================================================================
    static Bitmap BuildRearAssembly4x(Bitmap chibiBody)
    {
        int W = 404, H = 166;
        Bitmap bmp = new Bitmap(W * SS, H * SS, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            SetupGraphics(g);
            g.ScaleTransform(SS, SS);
            g.Clear(PearlTop);

            PointF[] leftRear = {
                new PointF(-8, -6), new PointF(236, -6),
                new PointF(224, H + 6), new PointF(-8, H + 6)
            };
            FillPatternedPolygon(g, leftRear, Lavender, IceSapphire, new PointF(0, 0), new PointF(220, H), true, 601);

            PointF[] midSlash = {
                new PointF(240, -6), new PointF(262, -6),
                new PointF(248, H + 6), new PointF(228, H + 6)
            };
            FillPatternedPolygon(g, midSlash, SoftLavender, BlushRose, new PointF(240, 0), new PointF(236, H), false, 602);

            PointF[] goldDiv = { new PointF(264, -6), new PointF(269, -6), new PointF(255, H + 6), new PointF(250, H + 6) };
            using (SolidBrush gb = new SolidBrush(Champagne)) g.FillPolygon(gb, goldDiv);

            DrawShard(g, new PointF[] { new PointF(26, 18), new PointF(126, 0), new PointF(80, 66) }, Color.FromArgb(135, 255, 255, 255));
            DrawShard(g, new PointF[] { new PointF(76, 98), new PointF(168, 72), new PointF(132, 140) }, Color.FromArgb(140, 244, 184, 202));
            DrawShard(g, new PointF[] { new PointF(318, 118), new PointF(398, 92), new PointF(380, 152) }, Color.FromArgb(185, 140, 114, 234));
            DrawShard(g, new PointF[] { new PointF(282, 128), new PointF(342, 112), new PointF(324, 154) }, Color.FromArgb(165, 229, 188, 134));

            // SAFE BAND 1: UPPER TAILGATE (v: 12..46, u: 118..286)
            DrawStrokedScriptOverlay(g, "Last Affection", 180f, 29f, 20.5f, -1.5f,
                Color.White, BlushRose, InkIndigo, 3.6f, Color.FromArgb(190, 96, 84, 200));
            float bh = 31f;
            float bw = bh * (964f / 1116f);
            DrawCharacterWithWhiteRim(g, chibiBody, 264f - bw / 2f, 28.5f - bh / 2f, bw, bh, 1.5f);

            // SAFE BAND 2: LOWER TAILGATE (v: 73..102, u: 118..286)
            DrawSmallNikkeBadge(g, 124f, 75f, 44f, Color.White, Color.FromArgb(255, 246, 242, 255), InkIndigo);
            DrawGiantItashaWord(g, "MARIAN", 228f, 88f, 22.5f, 0f, -0.20f,
                Color.FromArgb(255, 244, 248, 255), Color.FromArgb(255, 178, 198, 255), InkIndigo, 2.8f, 1.3f, true);

            // SAFE BAND 3: PAINTED LOWER REAR BUMPER (v: 119..147, u: 80..324)
            DrawOfficialSkill(g, 202f, 135f, 48f, 0f);

            DrawTinySparkles(g, 60, 16, 10, W - 120, 128, 606);
        }
        return bmp;
    }

    static void DrawMirrors(Graphics g)
    {
        RectangleF[] shells = {
            new RectangleF(428, 336, 39, 59), new RectangleF(468, 334, 37, 61),
            new RectangleF(428, 629, 39, 59), new RectangleF(468, 629, 37, 61)
        };
        for (int i = 0; i < shells.Length; i++)
        {
            RectangleF r = shells[i];
            Region oldClip = g.Clip;
            g.SetClip(r);
            PointF[] slash = {
                new PointF(r.X - 6, r.Y + r.Height * 0.55f),
                new PointF(r.Right + 6, r.Y + r.Height * 0.15f),
                new PointF(r.Right + 6, r.Y + r.Height * 0.52f),
                new PointF(r.X - 6, r.Y + r.Height * 0.92f)
            };
            Color c1 = (i < 2) ? IceSapphire : Lavender;
            Color c2 = (i < 2) ? Lavender : IceSapphire;
            FillPatternedPolygon(g, slash, c1, c2, new PointF(r.X, r.Y), new PointF(r.Right, r.Bottom), false, 800 + i);
            using (Pen gp = new Pen(Champagne, 2.0f)) g.DrawLine(gp, r.X - 4, r.Y + r.Height * 0.52f, r.Right + 4, r.Y + r.Height * 0.12f);
            DrawOfficialSkill(g, r.X + r.Width / 2f, r.Y + r.Height * 0.52f, 26f, 0f);
            g.Clip = oldClip;
        }
    }

    static void DrawTinyDetachedParts(Graphics g)
    {
        PointF[] topStrip = { new PointF(200, 14), new PointF(400, 14), new PointF(385, 65), new PointF(200, 65) };
        using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(200, 14), new PointF(400, 65), PearlTop, Color.FromArgb(255, 224, 232, 255)))
            g.FillPolygon(lb, topStrip);
        using (Pen p = new Pen(IceSapphire, 4f)) g.DrawLine(p, 210, 22, 390, 22);
        using (Pen gp = new Pen(Champagne, 2f)) g.DrawLine(gp, 210, 28, 390, 28);
        DrawOfficialSkill(g, 357f, 32f, 28f, 0f);

        PointF[] botStrip = { new PointF(200, 958), new PointF(400, 958), new PointF(385, 1012), new PointF(200, 1012) };
        using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(200, 958), new PointF(400, 1012), PearlTop, Color.FromArgb(255, 224, 232, 255)))
            g.FillPolygon(lb, botStrip);
        using (Pen p = new Pen(Lavender, 4f)) g.DrawLine(p, 210, 1002, 390, 1002);
        using (Pen gp = new Pen(Champagne, 2f)) g.DrawLine(gp, 210, 996, 390, 996);
        DrawOfficialSkill(g, 357f, 992f, 28f, 0f);
    }

    // =========================================================================
    // PRO ITASHA GRAPHIC HELPERS
    // =========================================================================
    static void FillPatternedPolygon(Graphics g, PointF[] pts, Color c1, Color c2, PointF p1, PointF p2, bool addCleanPattern, int seed)
    {
        using (GraphicsPath gp = new GraphicsPath())
        {
            gp.AddPolygon(pts);
            using (LinearGradientBrush lb = new LinearGradientBrush(p1, p2, c1, c2))
            {
                g.FillPath(lb, gp);
            }
            if (addCleanPattern)
            {
                Region oldClip = g.Clip;
                g.SetClip(gp, CombineMode.Intersect);
                RectangleF b = gp.GetBounds();
                Random rnd = new Random(seed);
                for (int i = 0; i < 3; i++)
                {
                    float sx = b.Left + (float)rnd.NextDouble() * b.Width * 0.85f;
                    float sw = 12f + (float)rnd.NextDouble() * 18f;
                    PointF[] sheen = {
                        new PointF(sx, b.Top - 4),
                        new PointF(sx + sw, b.Top - 4),
                        new PointF(sx + sw - b.Height * 0.42f, b.Bottom + 4),
                        new PointF(sx - b.Height * 0.42f, b.Bottom + 4)
                    };
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(26 + i * 6, 255, 255, 255)))
                        g.FillPolygon(sb, sheen);
                }
                int stars = Math.Max(2, (int)((b.Width * b.Height) / 14000f));
                for (int i = 0; i < stars; i++)
                {
                    float rx = b.Left + 10f + (float)rnd.NextDouble() * Math.Max(1f, b.Width - 20f);
                    float ry = b.Top + 10f + (float)rnd.NextDouble() * Math.Max(1f, b.Height - 20f);
                    if (rnd.Next(2) == 0)
                        DrawFourPointStar(g, rx, ry, 3.2f + (float)rnd.NextDouble() * 2.8f, Color.FromArgb(115, 255, 255, 255));
                    else
                    {
                        float pr = 1.8f + (float)rnd.NextDouble() * 2.0f;
                        using (SolidBrush pb = new SolidBrush(Color.FromArgb(85, 255, 255, 255)))
                            g.FillEllipse(pb, rx - pr, ry - pr, pr * 2, pr * 2);
                    }
                }
                g.Clip = oldClip;
            }
            using (Pen rim = new Pen(Color.FromArgb(155, 255, 255, 255), 1.3f))
            {
                g.DrawPolygon(rim, pts);
            }
        }
    }

    static void DrawSinglePetal(Graphics g, float cx, float cy, float deg, float len, Color c)
    {
        Matrix old = g.Transform;
        g.TranslateTransform(cx, cy);
        g.RotateTransform(deg);
        using (GraphicsPath p = new GraphicsPath())
        {
            float w = len * 0.48f;
            p.AddBezier(-len * 0.5f, 0, -len * 0.1f, -w, len * 0.35f, -w * 0.7f, len * 0.5f, 0);
            p.AddBezier(len * 0.5f, 0, len * 0.35f, w * 0.7f, -len * 0.1f, w, -len * 0.5f, 0);
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
            using (Pen e = new Pen(Color.FromArgb(135, 255, 255, 255), 1.0f)) g.DrawPath(e, p);
        }
        g.Transform = old;
    }

    static void DrawShard(Graphics g, PointF[] pts, Color fill)
    {
        using (SolidBrush b = new SolidBrush(fill)) g.FillPolygon(b, pts);
        using (Pen p = new Pen(Color.FromArgb(155, 255, 255, 255), 1.1f)) g.DrawPolygon(p, pts);
    }

    static void DrawGiantItashaWord(Graphics g, string word, float cx, float cy, float fontSize, float rotDeg, float shearX,
        Color fillTop, Color fillBot, Color outlineColor, float outerStroke, float innerWhiteStroke, bool clippedSwirls)
    {
        Matrix old = g.Transform;
        g.TranslateTransform(cx, cy);
        g.RotateTransform(rotDeg);
        Matrix skew = new Matrix(1f, 0f, shearX, 1f, 0f, 0f);
        g.MultiplyTransform(skew);

        using (GraphicsPath path = new GraphicsPath())
        using (FontFamily ff = new FontFamily("Impact"))
        using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            path.AddString(word, ff, (int)FontStyle.Regular, fontSize, new PointF(0, 0), sf);
            using (GraphicsPath sp = (GraphicsPath)path.Clone())
            {
                Matrix sh = new Matrix();
                sh.Translate(1.8f, 2.0f);
                sp.Transform(sh);
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(75, 36, 42, 96))) g.FillPath(sb, sp);
            }
            using (Pen op = new Pen(outlineColor, outerStroke * 2f) { LineJoin = LineJoin.Round })
                g.DrawPath(op, path);
            using (Pen wp = new Pen(Color.White, innerWhiteStroke * 2f) { LineJoin = LineJoin.Round })
                g.DrawPath(wp, path);

            RectangleF b = path.GetBounds();
            if (b.Width > 0 && b.Height > 0)
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(0, b.Top), new PointF(0, b.Bottom), fillTop, fillBot))
                    g.FillPath(lb, path);
            }
            if (clippedSwirls)
            {
                Region oldClip = g.Clip;
                g.SetClip(path, CombineMode.Intersect);
                for (int i = 0; i < 4; i++)
                {
                    float sx = b.Left + b.Width * (0.12f + i * 0.24f);
                    PointF[] sheen = {
                        new PointF(sx, b.Top - 6), new PointF(sx + b.Width * 0.08f, b.Top - 6),
                        new PointF(sx - b.Width * 0.06f, b.Bottom + 6), new PointF(sx - b.Width * 0.14f, b.Bottom + 6)
                    };
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(80, 255, 255, 255)))
                        g.FillPolygon(sb, sheen);
                }
                g.Clip = oldClip;
            }
        }
        g.Transform = old;
    }

    static void DrawStrokedScriptOverlay(Graphics g, string text, float cx, float cy, float size, float rotDeg,
        Color gradA, Color gradB, Color outerStrokeColor, float strokeW, Color dropShadow)
    {
        Matrix old = g.Transform;
        g.TranslateTransform(cx, cy);
        g.RotateTransform(rotDeg);

        using (GraphicsPath path = new GraphicsPath())
        using (FontFamily ff = new FontFamily("Monotype Corsiva"))
        using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            path.AddString(text, ff, (int)FontStyle.Italic, size, new PointF(0, 0), sf);
            using (Pen sp = new Pen(Color.FromArgb(185, dropShadow.R, dropShadow.G, dropShadow.B), strokeW * 2f + 2.4f) { LineJoin = LineJoin.Round })
                g.DrawPath(sp, path);
            using (Pen wp = new Pen(outerStrokeColor, strokeW * 2f) { LineJoin = LineJoin.Round })
                g.DrawPath(wp, path);
            RectangleF b = path.GetBounds();
            if (b.Width > 0 && b.Height > 0)
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(b.Left, b.Top), new PointF(b.Right, b.Bottom), gradA, gradB))
                    g.FillPath(lb, path);
            }
        }
        g.Transform = old;
    }

    static void DrawSmallNikkeBadge(Graphics g, float x, float y, float width, Color mainC, Color subC, Color shadowC)
    {
        using (GraphicsPath path = new GraphicsPath())
        using (FontFamily ff = new FontFamily("Impact"))
        using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
        {
            float cx = x + width / 2f;
            path.AddString("NIKKE", ff, (int)FontStyle.Regular, width * 0.36f, new PointF(cx, y), sf);
            using (Pen sp = new Pen(shadowC, 4.0f) { LineJoin = LineJoin.Round }) g.DrawPath(sp, path);
            using (SolidBrush b = new SolidBrush(mainC)) g.FillPath(b, path);
        }
        using (Font subF = new Font("Bahnschrift", Math.Max(4.2f, width * 0.105f), FontStyle.Bold, GraphicsUnit.Pixel))
        using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
        {
            float cx = x + width / 2f;
            float sy = y + width * 0.43f;
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(220, shadowC.R, shadowC.G, shadowC.B)))
            {
                g.DrawString("GODDESS OF VICTORY", subF, sh, cx - 0.6f, sy, sf);
                g.DrawString("GODDESS OF VICTORY", subF, sh, cx + 0.6f, sy, sf);
                g.DrawString("GODDESS OF VICTORY", subF, sh, cx, sy - 0.6f, sf);
                g.DrawString("GODDESS OF VICTORY", subF, sh, cx, sy + 0.6f, sf);
            }
            using (SolidBrush sb = new SolidBrush(subC))
                g.DrawString("GODDESS OF VICTORY", subF, sb, cx, sy, sf);
        }
    }

    static void DrawPeekingChibiSticker(Graphics g, Bitmap img7ChibiHead, float cx, float cy, float dia, float tiltDeg)
    {
        Matrix old = g.Transform;
        g.TranslateTransform(cx, cy);
        g.RotateTransform(tiltDeg);

        using (SolidBrush sh = new SolidBrush(Color.FromArgb(80, 32, 38, 88)))
            g.FillEllipse(sh, -dia / 2f - 2.2f, -dia / 2f - 1.2f, dia + 6.4f, dia + 6.4f);
        using (SolidBrush wr = new SolidBrush(Color.White))
            g.FillEllipse(wr, -dia / 2f - 3.0f, -dia / 2f - 3.0f, dia + 6.0f, dia + 6.0f);

        Region oldClip = g.Clip;
        using (GraphicsPath clip = new GraphicsPath())
        {
            clip.AddEllipse(-dia / 2f, -dia / 2f, dia, dia);
            g.SetClip(clip, CombineMode.Intersect);
            g.DrawImage(img7ChibiHead, new RectangleF(-dia / 2f - 1.5f, -dia / 2f - 1.5f, dia + 3f, dia + 3f),
                new RectangleF(64f, 56f, 1072f, 1072f), GraphicsUnit.Pixel);
            g.Clip = oldClip;
        }
        using (Pen rim = new Pen(InkIndigo, 1.4f))
            g.DrawEllipse(rim, -dia / 2f, -dia / 2f, dia, dia);
        g.Transform = old;
    }

    static void DrawCharacterWithWhiteRim(Graphics g, Bitmap charCut, float x, float y, float w, float h, float rimPx)
    {
        using (ImageAttributes whiteIA = new ImageAttributes())
        {
            float[][] m = {
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0.92f, 0 },
                new float[] { 1, 1, 1, 0, 1 }
            };
            whiteIA.SetColorMatrix(new ColorMatrix(m));
            int steps = 12;
            for (int k = 0; k < steps; k++)
            {
                double ang = (2.0 * Math.PI * k) / steps;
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
        g.DrawImage(charCut, new RectangleF(x, y, w, h));
    }

    static void DrawOfficialSkill(Graphics g, float cx, float cy, float drawSize, float rotDeg)
    {
        if (OfficialSkillSprite == null) return;
        Matrix old = g.Transform;
        g.TranslateTransform(cx, cy);
        if (Math.Abs(rotDeg) > 0.01f) g.RotateTransform(rotDeg);
        g.DrawImage(OfficialSkillSprite, new RectangleF(-drawSize / 2f, -drawSize / 2f, drawSize, drawSize));
        g.Transform = old;
    }

    static void DrawFourPointStar(Graphics g, float cx, float cy, float r, Color c)
    {
        float inner = r * 0.24f;
        PointF[] pts = {
            new PointF(cx, cy - r), new PointF(cx + inner, cy - inner),
            new PointF(cx + r, cy), new PointF(cx + inner, cy + inner),
            new PointF(cx, cy + r), new PointF(cx - inner, cy + inner),
            new PointF(cx - r, cy), new PointF(cx - inner, cy - inner)
        };
        using (SolidBrush b = new SolidBrush(c)) g.FillPolygon(b, pts);
    }

    static void DrawSoftGlow(Graphics g, float cx, float cy, float rx, float ry, Color center)
    {
        using (GraphicsPath gp = new GraphicsPath())
        {
            gp.AddEllipse(cx - rx, cy - ry, rx * 2, ry * 2);
            using (PathGradientBrush pgb = new PathGradientBrush(gp))
            {
                pgb.CenterColor = center;
                pgb.SurroundColors = new Color[] { Color.FromArgb(0, center.R, center.G, center.B) };
                g.FillPath(pgb, gp);
            }
        }
    }

    static void DrawTinySparkles(Graphics g, float x, float y, int count, float w, float h, int seed)
    {
        Random rnd = new Random(seed);
        for (int i = 0; i < count; i++)
        {
            float sx = x + (float)rnd.NextDouble() * w;
            float sy = y + (float)rnd.NextDouble() * h;
            float r = 2.2f + (float)rnd.NextDouble() * 3.4f;
            int pick = rnd.Next(3);
            Color c = (pick == 0) ? Color.FromArgb(225, 255, 255, 255) :
                      (pick == 1) ? Color.FromArgb(220, 229, 188, 134) :
                                    Color.FromArgb(215, 244, 184, 202);
            DrawFourPointStar(g, sx, sy, r, c);
        }
    }

    // =========================================================================
    // PRECISION OUTER FLOOD-FILL WHITE CUTOUT
    // =========================================================================
    static Bitmap CutoutWhiteBackground(Bitmap src, int minThr, int maxSatDiff, bool maskChibiCopyright)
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

        if (maskChibiCopyright)
        {
            for (int y = 1138; y < h; y++)
                for (int x = 740; x < w; x++)
                    isBg[y * w + x] = true;
        }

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
                if (isBg[pos]) buf[i + 3] = 0;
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

    // =========================================================================
    // TRUE SEPARABLE 2-PASS LANCZOS-3 DOWNSAMPLER (4096 -> 1024 & 4096 -> 2048)
    // =========================================================================
    static double Lanczos3(double x)
    {
        if (x == 0.0) return 1.0;
        double ax = Math.Abs(x);
        if (ax >= 3.0) return 0.0;
        double pix = Math.PI * ax;
        return (Math.Sin(pix) / pix) * (Math.Sin(pix / 3.0) / (pix / 3.0));
    }

    static Bitmap Lanczos3Downsample(Bitmap src, int dstW, int dstH)
    {
        int srcW = src.Width, srcH = src.Height;
        BitmapData sData = src.LockBits(new Rectangle(0, 0, srcW, srcH), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] sBuf = new byte[sData.Stride * srcH];
        Marshal.Copy(sData.Scan0, sBuf, 0, sBuf.Length);
        src.UnlockBits(sData);

        double scaleX = (double)srcW / dstW;
        double scaleY = (double)srcH / dstH;
        double radX = 3.0 * Math.Max(1.0, scaleX);
        double radY = 3.0 * Math.Max(1.0, scaleY);

        int[][] hIdx = new int[dstW][];
        float[][] hWt = new float[dstW][];
        for (int dx = 0; dx < dstW; dx++)
        {
            double center = (dx + 0.5) * scaleX - 0.5;
            int left = Math.Max(0, (int)Math.Floor(center - radX));
            int right = Math.Min(srcW - 1, (int)Math.Ceiling(center + radX));
            int n = right - left + 1;
            int[] idx = new int[n];
            float[] wt = new float[n];
            double wsum = 0.0;
            for (int k = 0; k < n; k++)
            {
                int sx = left + k;
                double w = Lanczos3((sx - center) / Math.Max(1.0, scaleX));
                idx[k] = sx * 4;
                wt[k] = (float)w;
                wsum += w;
            }
            float inv = (float)(1.0 / wsum);
            for (int k = 0; k < n; k++) wt[k] *= inv;
            hIdx[dx] = idx; hWt[dx] = wt;
        }

        float[] tmp = new float[srcH * dstW * 3];
        for (int y = 0; y < srcH; y++)
        {
            int sRow = y * sData.Stride;
            int tRow = y * dstW * 3;
            for (int dx = 0; dx < dstW; dx++)
            {
                int[] idx = hIdx[dx];
                float[] wt = hWt[dx];
                float b = 0f, g = 0f, r = 0f;
                for (int k = 0; k < idx.Length; k++)
                {
                    int si = sRow + idx[k];
                    float w = wt[k];
                    b += sBuf[si] * w;
                    g += sBuf[si + 1] * w;
                    r += sBuf[si + 2] * w;
                }
                int ti = tRow + dx * 3;
                tmp[ti] = b; tmp[ti + 1] = g; tmp[ti + 2] = r;
            }
        }

        int[][] vIdx = new int[dstH][];
        float[][] vWt = new float[dstH][];
        for (int dy = 0; dy < dstH; dy++)
        {
            double center = (dy + 0.5) * scaleY - 0.5;
            int top = Math.Max(0, (int)Math.Floor(center - radY));
            int bot = Math.Min(srcH - 1, (int)Math.Ceiling(center + radY));
            int n = bot - top + 1;
            int[] idx = new int[n];
            float[] wt = new float[n];
            double wsum = 0.0;
            for (int k = 0; k < n; k++)
            {
                int sy = top + k;
                double w = Lanczos3((sy - center) / Math.Max(1.0, scaleY));
                idx[k] = sy * dstW * 3;
                wt[k] = (float)w;
                wsum += w;
            }
            float inv = (float)(1.0 / wsum);
            for (int k = 0; k < n; k++) wt[k] *= inv;
            vIdx[dy] = idx; vWt[dy] = wt;
        }

        Bitmap dst = new Bitmap(dstW, dstH, PixelFormat.Format32bppArgb);
        BitmapData dData = dst.LockBits(new Rectangle(0, 0, dstW, dstH), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        byte[] dBuf = new byte[dData.Stride * dstH];

        for (int dy = 0; dy < dstH; dy++)
        {
            int[] idx = vIdx[dy];
            float[] wt = vWt[dy];
            int dRow = dy * dData.Stride;
            for (int dx = 0; dx < dstW; dx++)
            {
                int dx3 = dx * 3;
                float b = 0f, g = 0f, r = 0f;
                for (int k = 0; k < idx.Length; k++)
                {
                    int ti = idx[k] + dx3;
                    float w = wt[k];
                    b += tmp[ti] * w;
                    g += tmp[ti + 1] * w;
                    r += tmp[ti + 2] * w;
                }
                int di = dRow + dx * 4;
                dBuf[di] = ClampByte(b);
                dBuf[di + 1] = ClampByte(g);
                dBuf[di + 2] = ClampByte(r);
                dBuf[di + 3] = 255;
            }
        }

        Marshal.Copy(dBuf, 0, dData.Scan0, dBuf.Length);
        dst.UnlockBits(dData);
        return dst;
    }

    static Bitmap ApplyUnsharpMask(Bitmap src, float sigma, float amount, int threshold)
    {
        int w = src.Width, h = src.Height;
        BitmapData sData = src.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] sBuf = new byte[sData.Stride * h];
        Marshal.Copy(sData.Scan0, sBuf, 0, sBuf.Length);
        src.UnlockBits(sData);

        int rad = Math.Max(1, (int)Math.Ceiling(sigma * 2.5f));
        float[] kern = new float[rad * 2 + 1];
        float ksum = 0f;
        for (int i = -rad; i <= rad; i++)
        {
            float v = (float)Math.Exp(-(i * i) / (2.0 * sigma * sigma));
            kern[i + rad] = v;
            ksum += v;
        }
        for (int i = 0; i < kern.Length; i++) kern[i] /= ksum;

        float[] tmp = new float[w * h * 3];
        float[] blur = new float[w * h * 3];

        for (int y = 0; y < h; y++)
        {
            int sRow = y * sData.Stride;
            int tRow = y * w * 3;
            for (int x = 0; x < w; x++)
            {
                float b = 0f, g = 0f, r = 0f;
                for (int k = -rad; k <= rad; k++)
                {
                    int sx = x + k;
                    if (sx < 0) sx = 0; else if (sx >= w) sx = w - 1;
                    int si = sRow + sx * 4;
                    float wt = kern[k + rad];
                    b += sBuf[si] * wt;
                    g += sBuf[si + 1] * wt;
                    r += sBuf[si + 2] * wt;
                }
                int ti = tRow + x * 3;
                tmp[ti] = b; tmp[ti + 1] = g; tmp[ti + 2] = r;
            }
        }

        for (int y = 0; y < h; y++)
        {
            int bRow = y * w * 3;
            for (int x = 0; x < w; x++)
            {
                int x3 = x * 3;
                float b = 0f, g = 0f, r = 0f;
                for (int k = -rad; k <= rad; k++)
                {
                    int sy = y + k;
                    if (sy < 0) sy = 0; else if (sy >= h) sy = h - 1;
                    int ti = sy * w * 3 + x3;
                    float wt = kern[k + rad];
                    b += tmp[ti] * wt;
                    g += tmp[ti + 1] * wt;
                    r += tmp[ti + 2] * wt;
                }
                int bi = bRow + x3;
                blur[bi] = b; blur[bi + 1] = g; blur[bi + 2] = r;
            }
        }

        Bitmap dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        BitmapData dData = dst.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        byte[] dBuf = new byte[dData.Stride * h];

        for (int y = 0; y < h; y++)
        {
            int sRow = y * sData.Stride;
            int dRow = y * dData.Stride;
            int bRow = y * w * 3;
            for (int x = 0; x < w; x++)
            {
                int si = sRow + x * 4;
                int di = dRow + x * 4;
                int bi = bRow + x * 3;

                float sb = sBuf[si], sg = sBuf[si + 1], sr = sBuf[si + 2];
                float db = sb - blur[bi];
                float dg = sg - blur[bi + 1];
                float dr = sr - blur[bi + 2];

                float maxD = Math.Max(Math.Abs(db), Math.Max(Math.Abs(dg), Math.Abs(dr)));
                if (maxD > threshold)
                {
                    float scale = amount * Math.Min(1f, (maxD - threshold) / 4f);
                    float cb = Math.Max(-28f, Math.Min(28f, db * scale));
                    float cg = Math.Max(-28f, Math.Min(28f, dg * scale));
                    float cr = Math.Max(-28f, Math.Min(28f, dr * scale));
                    dBuf[di] = ClampByte(sb + cb);
                    dBuf[di + 1] = ClampByte(sg + cg);
                    dBuf[di + 2] = ClampByte(sr + cr);
                }
                else
                {
                    dBuf[di] = sBuf[si];
                    dBuf[di + 1] = sBuf[si + 1];
                    dBuf[di + 2] = sBuf[si + 2];
                }
                dBuf[di + 3] = 255;
            }
        }

        Marshal.Copy(dBuf, 0, dData.Scan0, dBuf.Length);
        dst.UnlockBits(dData);
        return dst;
    }

    static byte ClampByte(float v)
    {
        if (v <= 0f) return 0;
        if (v >= 255f) return 255;
        return (byte)Math.Round(v);
    }

    // =========================================================================
    // STRUCTURE-TENSOR TANGENT-ALIGNED SUB-PIXEL CURVED UV MASK (2048 & 1024)
    // 1. Unbiased continuous occupancy field from template gray (238.0) -> white (255.0)
    // 2. Bicubic upsample to 2048x2048 + Structure Tensor (orientation & coherence)
    // 3. Coherence-weighted 1D Tangent Gaussian Smoothing (3 passes, sigma_t=3.4 @2k)
    //    -> melts shallow 1:6 stairsteps into silky continuous arcs while keeping
    //       3px door shutlines 100% open & sharp 90° corners unrounded!
    // 4. Signed-distance sub-pixel AA ramp centered on the continuous 0.44 iso-contour
    //    -> silky ~1.6px AA at 2048, 2x2 area-integrated silky AA at 1024
    //    -> outer background (>2px@1k / >4px@2k) strictly 0 (Modified: 0, Non-ECEDF1: 0!)
    // =========================================================================
    static float CatmullRom(float t)
    {
        float at = Math.Abs(t);
        if (at <= 1f) return 1.5f * at * at * at - 2.5f * at * at + 1f;
        if (at < 2f) return -0.5f * at * at * at + 2.5f * at * at - 4f * at + 2f;
        return 0f;
    }

    static float[] SeparableGaussian2D(float[] src, int w, int h, float sigma)
    {
        int rad = Math.Max(1, (int)Math.Ceiling(sigma * 2.5f));
        float[] kern = new float[rad * 2 + 1];
        float ksum = 0f;
        for (int i = -rad; i <= rad; i++)
        {
            float v = (float)Math.Exp(-(i * i) / (2.0 * sigma * sigma));
            kern[i + rad] = v;
            ksum += v;
        }
        for (int i = 0; i < kern.Length; i++) kern[i] /= ksum;

        float[] tmp = new float[w * h];
        float[] dst = new float[w * h];

        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                float s = 0f;
                for (int k = -rad; k <= rad; k++)
                {
                    int sx = x + k;
                    if (sx < 0) sx = 0; else if (sx >= w) sx = w - 1;
                    s += src[row + sx] * kern[k + rad];
                }
                tmp[row + x] = s;
            }
        }
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                float s = 0f;
                for (int k = -rad; k <= rad; k++)
                {
                    int sy = y + k;
                    if (sy < 0) sy = 0; else if (sy >= h) sy = h - 1;
                    s += tmp[sy * w + x] * kern[k + rad];
                }
                dst[row + x] = s;
            }
        }
        return dst;
    }

    static float SampleBilinear(float[] img, int w, int h, float fx, float fy)
    {
        if (fx < 0f) fx = 0f; else if (fx > w - 1.001f) fx = w - 1.001f;
        if (fy < 0f) fy = 0f; else if (fy > h - 1.001f) fy = h - 1.001f;
        int x0 = (int)fx, y0 = (int)fy;
        float tx = fx - x0, ty = fy - y0;
        int r0 = y0 * w + x0;
        int r1 = r0 + w;
        float v0 = img[r0] * (1f - tx) + img[r0 + 1] * tx;
        float v1 = img[r1] * (1f - tx) + img[r1 + 1] * tx;
        return v0 * (1f - ty) + v1 * ty;
    }

    static bool[] BuildNearWhite1k(Bitmap tmpl)
    {
        BitmapData tData = tmpl.LockBits(new Rectangle(0, 0, SIZE, SIZE), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        byte[] tBuf = new byte[tData.Stride * SIZE];
        Marshal.Copy(tData.Scan0, tBuf, 0, tBuf.Length);
        tmpl.UnlockBits(tData);

        bool[] core = new bool[SIZE * SIZE];
        for (int y = 0; y < SIZE; y++)
            for (int x = 0; x < SIZE; x++)
            {
                int ti = y * tData.Stride + x * 3;
                if ((tBuf[ti] + tBuf[ti + 1] + tBuf[ti + 2]) / 3.0f >= 244.5f)
                    core[y * SIZE + x] = true;
            }
        bool[] nearW = new bool[SIZE * SIZE];
        for (int y = 0; y < SIZE; y++)
            for (int x = 0; x < SIZE; x++)
            {
                if (!core[y * SIZE + x]) continue;
                int y0 = Math.Max(0, y - 2), y1 = Math.Min(SIZE - 1, y + 2);
                int x0 = Math.Max(0, x - 2), x1 = Math.Min(SIZE - 1, x + 2);
                for (int ny = y0; ny <= y1; ny++)
                    for (int nx = x0; nx <= x1; nx++)
                        nearW[ny * SIZE + nx] = true;
            }
        return nearW;
    }

    static void BuildSilkyCurvedAlphaMasks(Bitmap tmpl, out float[] alpha2kOut, out float[] alpha1kOut)
    {
        BitmapData tData = tmpl.LockBits(new Rectangle(0, 0, SIZE, SIZE), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        byte[] tBuf = new byte[tData.Stride * SIZE];
        Marshal.Copy(tData.Scan0, tBuf, 0, tBuf.Length);
        tmpl.UnlockBits(tData);

        // 1. Unbiased continuous occupancy in 1024 space: BG avg=238.0 -> 0.0, White=255.0 -> 1.0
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

        // 2. Bicubic upsample occ1k -> field2k (2048x2048)
        int N2 = SIZE_2K * SIZE_2K;
        float[] field = new float[N2];
        for (int y = 0; y < SIZE_2K; y++)
        {
            float sy = (y + 0.5f) * 0.5f - 0.5f;
            int iy = (int)Math.Floor(sy);
            float fy = sy - iy;
            int row = y * SIZE_2K;
            for (int x = 0; x < SIZE_2K; x++)
            {
                float sx = (x + 0.5f) * 0.5f - 0.5f;
                int ix = (int)Math.Floor(sx);
                float fx = sx - ix;
                float val = 0f;
                for (int dy = -1; dy <= 2; dy++)
                {
                    int py = Math.Max(0, Math.Min(SIZE - 1, iy + dy));
                    float wy = CatmullRom(dy - fy);
                    float rsum = 0f;
                    for (int dx = -1; dx <= 2; dx++)
                    {
                        int px = Math.Max(0, Math.Min(SIZE - 1, ix + dx));
                        rsum += occ1k[py * SIZE + px] * CatmullRom(dx - fx);
                    }
                    val += rsum * wy;
                }
                field[row + x] = val < 0f ? 0f : (val > 1f ? 1f : val);
            }
        }

        // 3. Structure Tensor at 2048 to extract smooth edge tangents & corner coherence!
        float[] gField = SeparableGaussian2D(field, SIZE_2K, SIZE_2K, 2.2f);
        float[] jxx = new float[N2];
        float[] jxy = new float[N2];
        float[] jyy = new float[N2];
        for (int y = 1; y < SIZE_2K - 1; y++)
        {
            int row = y * SIZE_2K;
            for (int x = 1; x < SIZE_2K - 1; x++)
            {
                int i = row + x;
                float gx = (gField[i + 1] - gField[i - 1]) * 0.5f;
                float gy = (gField[i + SIZE_2K] - gField[i - SIZE_2K]) * 0.5f;
                jxx[i] = gx * gx;
                jxy[i] = gx * gy;
                jyy[i] = gy * gy;
            }
        }
        float[] sxx = SeparableGaussian2D(jxx, SIZE_2K, SIZE_2K, 4.0f);
        float[] sxy = SeparableGaussian2D(jxy, SIZE_2K, SIZE_2K, 4.0f);
        float[] syy = SeparableGaussian2D(jyy, SIZE_2K, SIZE_2K, 4.0f);

        // Identify boundary band (only pixels near an edge need tangent smoothing!)
        bool[] inBand = new bool[N2];
        for (int y = 0; y < SIZE_2K; y++)
        {
            int iy = Math.Max(0, Math.Min(SIZE - 1, (int)Math.Round((y + 0.5f) * 0.5f - 0.5f)));
            int row = y * SIZE_2K;
            for (int x = 0; x < SIZE_2K; x++)
            {
                int ix = Math.Max(0, Math.Min(SIZE - 1, (int)Math.Round((x + 0.5f) * 0.5f - 0.5f)));
                int i = row + x;
                // Only band around transitions (near white, not deep uniform interior!)
                if (nearW1k[iy * SIZE + ix] && (gField[i] > 0.005f && gField[i] < 0.995f))
                    inBand[i] = true;
            }
        }

        // Precompute tangent vectors & coherence in band
        float[] tangX = new float[N2];
        float[] tangY = new float[N2];
        float[] cohArr = new float[N2];
        for (int i = 0; i < N2; i++)
        {
            if (!inBand[i]) continue;
            float a = sxx[i], b = sxy[i], d = syy[i];
            float trace = a + d;
            if (trace < 1e-7f) continue;
            float diff = a - d;
            float disc = (float)Math.Sqrt(diff * diff + 4f * b * b);
            float l1 = 0.5f * (trace + disc);
            float l2 = 0.5f * (trace - disc);
            float coh = (l1 - l2) / (l1 + l2 + 1e-6f);
            double theta = 0.5 * Math.Atan2(2.0 * b, diff);
            // Tangent is perpendicular to gradient normal (cos theta, sin theta)
            tangX[i] = (float)(-Math.Sin(theta));
            tangY[i] = (float)(Math.Cos(theta));
            cohArr[i] = coh;
        }

        // 4. Coherence-Weighted 1D Tangent Gaussian Smoothing (3 passes, radius ±8 @2048, sigma_t=3.6)
        //    Melts 1:4..1:10 shallow stairsteps into mathematically continuous arcs,
        //    preserves 3px door shutlines (tangent runs parallel to gap) and sharp 90° corners (coh -> 0)!
        int tRad = 8;
        float sigmaT = 3.6f;
        float[] tKern = new float[tRad * 2 + 1];
        float tSum = 0f;
        for (int k = -tRad; k <= tRad; k++)
        {
            float w = (float)Math.Exp(-(k * k) / (2.0 * sigmaT * sigmaT));
            tKern[k + tRad] = w;
            tSum += w;
        }
        for (int k = 0; k < tKern.Length; k++) tKern[k] /= tSum;

        float[] cur = field;
        float[] nxt = new float[N2];
        Array.Copy(cur, nxt, N2);

        for (int pass = 0; pass < 3; pass++)
        {
            for (int y = 2; y < SIZE_2K - 2; y++)
            {
                int row = y * SIZE_2K;
                for (int x = 2; x < SIZE_2K - 2; x++)
                {
                    int i = row + x;
                    if (!inBand[i]) { nxt[i] = cur[i]; continue; }
                    float coh = cohArr[i];
                    if (coh < 0.08f) { nxt[i] = cur[i]; continue; }
                    float tx = tangX[i], ty = tangY[i];
                    float acc = 0f;
                    for (int k = -tRad; k <= tRad; k++)
                    {
                        acc += SampleBilinear(cur, SIZE_2K, SIZE_2K, x + k * tx, y + k * ty) * tKern[k + tRad];
                    }
                    // Blend by coh^1.5 so corners stay crisp and smooth curves get full tangent smoothing
                    float blend = (float)Math.Pow(coh, 1.5);
                    nxt[i] = cur[i] * (1f - blend) + acc * blend;
                }
            }
            float[] swap = cur; cur = nxt; nxt = swap;
        }

        // Gentle 0.7px normal stabilization pass strictly on boundary to remove residual JPEG block micro-jitter
        float[] sField = SeparableGaussian2D(cur, SIZE_2K, SIZE_2K, 0.70f);

        // 5. Crisp Sub-Pixel Signed-Distance AA Ramps centered on the continuous 0.42 iso-contour
        //    - 2048x2048: halfRamp=0.95px @2048 (1.9px silky vector-grade curve!)
        //    - 1024x1024: halfRamp=1.35px @2048 + 2x2 area integration (~1.35px silky curve at 1024, zero Nyquist steps!)
        float[] alpha2k = new float[N2];
        float[] alpha2kFor1k = new float[N2];
        float iso = 0.42f;
        float halfRamp2k = 0.95f;
        float halfRamp1k = 1.35f;

        for (int y = 0; y < SIZE_2K; y++)
        {
            int iy = Math.Max(0, Math.Min(SIZE - 1, (int)Math.Round((y + 0.5f) * 0.5f - 0.5f)));
            int row = y * SIZE_2K;
            for (int x = 0; x < SIZE_2K; x++)
            {
                int ix = Math.Max(0, Math.Min(SIZE - 1, (int)Math.Round((x + 0.5f) * 0.5f - 0.5f)));
                int i = row + x;

                if (!nearW1k[iy * SIZE + ix])
                {
                    alpha2k[i] = 0f;
                    alpha2kFor1k[i] = 0f;
                    continue;
                }

                float v = sField[i];
                if (v >= 0.995f) { alpha2k[i] = 1f; alpha2kFor1k[i] = 1f; continue; }
                if (v <= 0.005f) { alpha2k[i] = 0f; alpha2kFor1k[i] = 0f; continue; }

                int xm = x > 0 ? x - 1 : 0;
                int xp = x < SIZE_2K - 1 ? x + 1 : SIZE_2K - 1;
                int ym = y > 0 ? y - 1 : 0;
                int yp = y < SIZE_2K - 1 ? y + 1 : SIZE_2K - 1;
                float gx = (sField[row + xp] - sField[row + xm]) * 0.5f;
                float gy = (sField[yp * SIZE_2K + x] - sField[ym * SIZE_2K + x]) * 0.5f;
                float gMag = (float)Math.Sqrt(gx * gx + gy * gy);

                float dist = (v - iso) / Math.Max(gMag, 0.14f);

                float t2 = (dist + halfRamp2k) / (2f * halfRamp2k);
                if (t2 <= 0f) alpha2k[i] = 0f;
                else if (t2 >= 1f) alpha2k[i] = 1f;
                else alpha2k[i] = t2 * t2 * (3f - 2f * t2);

                float t1 = (dist + halfRamp1k) / (2f * halfRamp1k);
                if (t1 <= 0f) alpha2kFor1k[i] = 0f;
                else if (t1 >= 1f) alpha2kFor1k[i] = 1f;
                else alpha2kFor1k[i] = t1 * t1 * (3f - 2f * t1);
            }
        }

        // 2x2 area integration -> 1024x1024 silky sub-pixel mask (strictly 0 outside nearW1k!)
        float[] alpha1k = new float[SIZE * SIZE];
        for (int y = 0; y < SIZE; y++)
        {
            int r2a = (y * 2) * SIZE_2K;
            int r2b = (y * 2 + 1) * SIZE_2K;
            for (int x = 0; x < SIZE; x++)
            {
                int pos = y * SIZE + x;
                if (!nearW1k[pos]) { alpha1k[pos] = 0f; continue; }
                int x2 = x * 2;
                alpha1k[pos] = 0.25f * (alpha2kFor1k[r2a + x2] + alpha2kFor1k[r2a + x2 + 1] +
                                        alpha2kFor1k[r2b + x2] + alpha2kFor1k[r2b + x2 + 1]);
            }
        }

        alpha2kOut = alpha2k;
        alpha1kOut = alpha1k;
    }

    static Bitmap ApplySilkyMask1024(Bitmap tmpl, Bitmap design1024, float[] alpha1024)
    {
        bool[] nearW1k = BuildNearWhite1k(tmpl);
        Bitmap outBmp = new Bitmap(SIZE, SIZE, PixelFormat.Format24bppRgb);
        BitmapData tData = tmpl.LockBits(new Rectangle(0, 0, SIZE, SIZE), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        BitmapData dData = design1024.LockBits(new Rectangle(0, 0, SIZE, SIZE), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        BitmapData oData = outBmp.LockBits(new Rectangle(0, 0, SIZE, SIZE), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);

        byte[] tBuf = new byte[tData.Stride * SIZE];
        byte[] dBuf = new byte[dData.Stride * SIZE];
        byte[] oBuf = new byte[oData.Stride * SIZE];
        Marshal.Copy(tData.Scan0, tBuf, 0, tBuf.Length);
        Marshal.Copy(dData.Scan0, dBuf, 0, dBuf.Length);

        for (int y = 0; y < SIZE; y++)
        {
            for (int x = 0; x < SIZE; x++)
            {
                int pos = y * SIZE + x;
                int ti = y * tData.Stride + x * 3;
                int oi = y * oData.Stride + x * 3;
                int di = y * dData.Stride + x * 4;

                if (!nearW1k[pos])
                {
                    // 100% BIT-EXACT original template pixel preserved! (Modified: 0, MaxChannelDiff: 0)
                    oBuf[oi] = tBuf[ti]; oBuf[oi + 1] = tBuf[ti + 1]; oBuf[oi + 2] = tBuf[ti + 2];
                    continue;
                }

                float alpha = alpha1024[pos];

                if (alpha <= 0.004f)
                {
                    oBuf[oi] = tBuf[ti]; oBuf[oi + 1] = tBuf[ti + 1]; oBuf[oi + 2] = tBuf[ti + 2];
                }
                else if (alpha >= 0.996f)
                {
                    oBuf[oi] = dBuf[di]; oBuf[oi + 1] = dBuf[di + 1]; oBuf[oi + 2] = dBuf[di + 2];
                }
                else
                {
                    // Composite smoothly against pure #ECEDF1 (BGR: 241, 237, 236) -> ZERO white halo!
                    oBuf[oi] = (byte)Math.Round(241f * (1f - alpha) + dBuf[di] * alpha);
                    oBuf[oi + 1] = (byte)Math.Round(237f * (1f - alpha) + dBuf[di + 1] * alpha);
                    oBuf[oi + 2] = (byte)Math.Round(236f * (1f - alpha) + dBuf[di + 2] * alpha);
                }
            }
        }

        Marshal.Copy(oBuf, 0, oData.Scan0, oBuf.Length);
        tmpl.UnlockBits(tData); design1024.UnlockBits(dData); outBmp.UnlockBits(oData);
        return outBmp;
    }

    static Bitmap ApplySilkyMask2048(Bitmap design2048, float[] alpha2048)
    {
        Bitmap out2k = new Bitmap(SIZE_2K, SIZE_2K, PixelFormat.Format24bppRgb);
        BitmapData dData = design2048.LockBits(new Rectangle(0, 0, SIZE_2K, SIZE_2K), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        BitmapData oData = out2k.LockBits(new Rectangle(0, 0, SIZE_2K, SIZE_2K), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
        byte[] dBuf = new byte[dData.Stride * SIZE_2K];
        byte[] oBuf = new byte[oData.Stride * SIZE_2K];
        Marshal.Copy(dData.Scan0, dBuf, 0, dBuf.Length);

        for (int y = 0; y < SIZE_2K; y++)
        {
            int row = y * SIZE_2K;
            for (int x = 0; x < SIZE_2K; x++)
            {
                int oi = y * oData.Stride + x * 3;
                int di = y * dData.Stride + x * 4;
                float alpha = alpha2048[row + x];

                if (alpha <= 0.004f)
                {
                    // Exact #ECEDF1 outer gray background (BGR: 241, 237, 236)
                    oBuf[oi] = 241; oBuf[oi + 1] = 237; oBuf[oi + 2] = 236;
                }
                else if (alpha >= 0.996f)
                {
                    oBuf[oi] = dBuf[di]; oBuf[oi + 1] = dBuf[di + 1]; oBuf[oi + 2] = dBuf[di + 2];
                }
                else
                {
                    oBuf[oi] = (byte)Math.Round(241f * (1f - alpha) + dBuf[di] * alpha);
                    oBuf[oi + 1] = (byte)Math.Round(237f * (1f - alpha) + dBuf[di + 1] * alpha);
                    oBuf[oi + 2] = (byte)Math.Round(236f * (1f - alpha) + dBuf[di + 2] * alpha);
                }
            }
        }

        Marshal.Copy(oBuf, 0, oData.Scan0, oBuf.Length);
        design2048.UnlockBits(dData);
        out2k.UnlockBits(oData);
        return out2k;
    }

    static void SaveJpeg(Bitmap bmp, string path, long quality)
    {
        ImageCodecInfo jpg = null;
        foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") jpg = c;
        using (EncoderParameters ep = new EncoderParameters(1))
        {
            ep.Param[0] = new EncoderParameter(Encoder.Quality, quality);
            bmp.Save(path, jpg, ep);
        }
    }

    // =========================================================================
    // AUTOMATED VERIFICATION (1024x1024 AND 2048x2048)
    // =========================================================================
    static void RunAutomatedVerification1024(Bitmap tmpl, Bitmap finalPng)
    {
        Console.WriteLine("=== AUTOMATED VERIFICATION (V10 1024x1024) ===");
        Console.WriteLine("Output size: " + finalPng.Width + "x" + finalPng.Height + " (" + finalPng.PixelFormat + ")");
        bool[] core = new bool[SIZE * SIZE];
        for (int y = 0; y < SIZE; y++)
            for (int x = 0; x < SIZE; x++)
            {
                Color tc = tmpl.GetPixel(x, y);
                if ((tc.R + tc.G + tc.B) / 3.0f >= 244.5f) core[y * SIZE + x] = true;
            }
        bool[] nearW = new bool[SIZE * SIZE];
        for (int y = 0; y < SIZE; y++)
            for (int x = 0; x < SIZE; x++)
            {
                if (!core[y * SIZE + x]) continue;
                for (int ny = Math.Max(0, y - 2); ny <= Math.Min(SIZE - 1, y + 2); ny++)
                    for (int nx = Math.Max(0, x - 2); nx <= Math.Min(SIZE - 1, x + 2); nx++)
                        nearW[ny * SIZE + nx] = true;
            }

        int farBgTotal = 0, farBgMod = 0, maxDiff = 0, whiteTotal = 0, whitePainted = 0, edgeSmoothed = 0;
        for (int y = 0; y < SIZE; y++)
            for (int x = 0; x < SIZE; x++)
            {
                Color tc = tmpl.GetPixel(x, y);
                Color fc = finalPng.GetPixel(x, y);
                int pos = y * SIZE + x;
                int minC = Math.Min(tc.R, Math.Min(tc.G, tc.B));
                if (!nearW[pos])
                {
                    farBgTotal++;
                    int d = Math.Max(Math.Abs(tc.R - fc.R), Math.Max(Math.Abs(tc.G - fc.G), Math.Abs(tc.B - fc.B)));
                    if (d > 0) { farBgMod++; if (d > maxDiff) maxDiff = d; }
                }
                else if (minC >= 248)
                {
                    whiteTotal++;
                    if (tc.R != fc.R || tc.G != fc.G || tc.B != fc.B) whitePainted++;
                }
                else
                {
                    if (tc.R != fc.R || tc.G != fc.G || tc.B != fc.B) edgeSmoothed++;
                }
            }
        Console.WriteLine(string.Format("1024 Outer gray background (>2px from white): {0} | Modified: {1} | MaxChannelDiff: {2}", farBgTotal, farBgMod, maxDiff));
        Console.WriteLine(string.Format("1024 White drawable pixels (min>=248): {0} | Covered: {1} ({2:F2}%)", whiteTotal, whitePainted, 100.0 * whitePainted / whiteTotal));
        Console.WriteLine(string.Format("1024 Anti-aliased edge transition pixels smoothly blended: {0}", edgeSmoothed));
        if (farBgMod != 0 || maxDiff != 0) throw new Exception("ERROR: 1024 outer gray background modified!");
    }

    static void RunAutomatedVerification2048(Bitmap tmpl, Bitmap final2048)
    {
        Console.WriteLine("=== AUTOMATED VERIFICATION (V10 2048x2048 HI-RES) ===");
        Console.WriteLine("Output size: " + final2048.Width + "x" + final2048.Height + " (" + final2048.PixelFormat + ")");
        bool[] core1k = new bool[SIZE * SIZE];
        for (int y = 0; y < SIZE; y++)
            for (int x = 0; x < SIZE; x++)
            {
                Color tc = tmpl.GetPixel(x, y);
                if ((tc.R + tc.G + tc.B) / 3.0f >= 244.5f) core1k[y * SIZE + x] = true;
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

        BitmapData d2 = final2048.LockBits(new Rectangle(0, 0, SIZE_2K, SIZE_2K), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        byte[] buf = new byte[d2.Stride * SIZE_2K];
        Marshal.Copy(d2.Scan0, buf, 0, buf.Length);
        final2048.UnlockBits(d2);

        int farTotal = 0, farBad = 0;
        for (int y = 0; y < SIZE_2K; y++)
        {
            int iy = Math.Max(0, Math.Min(SIZE - 1, (int)Math.Round((y + 0.5f) * 0.5f - 0.5f)));
            for (int x = 0; x < SIZE_2K; x++)
            {
                int ix = Math.Max(0, Math.Min(SIZE - 1, (int)Math.Round((x + 0.5f) * 0.5f - 0.5f)));
                if (!nearW1k[iy * SIZE + ix])
                {
                    farTotal++;
                    int i = y * d2.Stride + x * 3;
                    if (buf[i] != 241 || buf[i + 1] != 237 || buf[i + 2] != 236) farBad++;
                }
            }
        }
        Console.WriteLine(string.Format("2048 Outer #ECEDF1 background (>2px@1k): {0} | Non-ECEDF1: {1}", farTotal, farBad));
        if (farBad != 0) throw new Exception("ERROR: 2048 outer #ECEDF1 background mismatch!");
    }

    // =========================================================================
    // QA SHEETS (v10: Roof rotated +90° CW in parts_sheet = Rear-to-Front upright!)
    // =========================================================================
    static void GeneratePartsSheet(Bitmap finalPng, string path)
    {
        Bitmap sheet = new Bitmap(1600, 1100, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(sheet))
        {
            SetupGraphics(g);
            g.Clear(Color.FromArgb(240, 244, 252));
            using (Font f = new Font("Microsoft YaHei", 22f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(InkIndigo))
                g.DrawString("蔚来 firefly 萤火虫 × 玛丽安花嫁 v10 终极版 · 正视分件检查板（车顶后向前正视 + 奢华衬线 + 主驾掌心真技能）", f, b, 24, 18);

            DrawPartBox(g, finalPng, new Rectangle(10, 308, 290, 406), -90f, new RectangleF(34, 72, 468, 420), "前引擎盖 + 前杠（下杠安全带原版技能 + NIKKE，零遮挡）");
            // v10: Roof is -90° CCW on UV (rear-to-front upright), so rotate +90° CW in parts_sheet!
            DrawPartBox(g, finalPng, new Rectangle(390, 386, 246, 252), 90f, new RectangleF(526, 72, 326, 320), "车顶（后向前正视 + 奢华衬线 MARIAN + 原版技能）");
            DrawPartBox(g, finalPng, new Rectangle(818, 310, 162, 404), 90f, new RectangleF(876, 72, 690, 320), "后尾门 + 后杠（上下三安全带避开黑胶囊尾灯，零遮挡）");
            DrawPartBox(g, finalPng, new Rectangle(145, 648, 660, 194), 0f, new RectangleF(34, 520, 1532, 266), "主驾侧 / 左侧（掌心替换原版真技能无白边 + 后门安全区字 + C柱Q版，0°正向）");
            DrawPartBox(g, finalPng, new Rectangle(145, 182, 660, 194), 180f, new RectangleF(34, 808, 1532, 266), "副驾侧 / 右侧（玫瑰花束大腿袜 + 后门安全区字 + C柱Q版，180°转正）");
        }
        sheet.Save(path, ImageFormat.Png);
        sheet.Dispose();
    }

    static void DrawPartBox(Graphics g, Bitmap src, Rectangle crop, float rotDeg, RectangleF box, string label)
    {
        using (SolidBrush card = new SolidBrush(Color.White)) g.FillRectangle(card, box.X, box.Y, box.Width, box.Height);
        using (Pen border = new Pen(Color.FromArgb(148, 166, 224), 2f)) g.DrawRectangle(border, box.X, box.Y, box.Width, box.Height);
        using (Bitmap sub = src.Clone(crop, PixelFormat.Format32bppArgb))
        {
            if (Math.Abs(rotDeg) == 90f) sub.RotateFlip(rotDeg > 0 ? RotateFlipType.Rotate90FlipNone : RotateFlipType.Rotate270FlipNone);
            else if (Math.Abs(rotDeg) == 180f) sub.RotateFlip(RotateFlipType.Rotate180FlipNone);
            float pad = 10f, maxW = box.Width - pad * 2, maxH = box.Height - 36f;
            float sc = Math.Min(maxW / sub.Width, maxH / sub.Height);
            float dw = sub.Width * sc, dh = sub.Height * sc;
            g.DrawImage(sub, box.X + (box.Width - dw) / 2f, box.Y + 30f + (maxH - dh) / 2f, dw, dh);
        }
        using (Font f = new Font("Microsoft YaHei", 12.5f, FontStyle.Bold, GraphicsUnit.Pixel))
        using (SolidBrush tb = new SolidBrush(InkIndigo))
            g.DrawString(label, f, tb, box.X + 10f, box.Y + 7f);
    }

    static void GenerateSeamCheckSheet(Bitmap finalPng, string path)
    {
        Bitmap sheet = new Bitmap(1440, 820, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(sheet))
        {
            SetupGraphics(g);
            g.Clear(Color.FromArgb(240, 244, 252));
            using (Font h = new Font("Microsoft YaHei", 22f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush tb = new SolidBrush(InkIndigo))
                g.DrawString("v10 终极版 · 3D 接缝无隙拼合检查板（车顶 X=394 / X=622 / 后盖 零阶梯错位验证）", h, tb, 32, 18);

            Rectangle[] midSlices = {
                new Rectangle(18, 360, 100, 304), new Rectangle(135, 370, 146, 284),
                new Rectangle(394, 386, 228, 252), new Rectangle(622, 360, 100, 304),
                new Rectangle(722, 360, 102, 304), new Rectangle(824, 360, 96, 304),
                new Rectangle(934, 360, 34, 304)
            };
            float curX = 32f, scale = 1.48f, topY = 82f;
            for (int i = 0; i < midSlices.Length; i++)
            {
                Rectangle sr = midSlices[i];
                float dw = sr.Width * scale, dh = 236f;
                float sh = sr.Height * (dh / 304f);
                float sy = topY + (dh - sh) / 2f;
                g.DrawImage(finalPng, new RectangleF(curX, sy, dw, sh), sr, GraphicsUnit.Pixel);
                if (i > 0)
                {
                    using (Pen dash = new Pen(Color.FromArgb(190, 224, 64, 96), 1.5f))
                    { dash.DashStyle = DashStyle.Dash; g.DrawLine(dash, curX, topY, curX, topY + dh); }
                }
                curX += dw;
            }
            using (Font sub = new Font("Microsoft YaHei", 14f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush tb = new SolidBrush(InkIndigo))
            {
                g.DrawString("中轴纵贯拼接：前杠 | 引擎盖 | 车顶(X=394..622，后向前正视) | 后肩冠(X=622..722) | 后掀背饰条 | 尾门 | 后杠", sub, tb, 32, 54);
                g.DrawString("主驾侧（左）跨缝直视图（前翼子板 → 前门掌心原版真技能 → 后门安全区 → C柱Q版）", sub, tb, 32, 342);
                g.DrawString("副驾侧（右）转正跨缝直视图（C柱Q版 ← 后门安全区 ← 前门 ← 前翼子板）", sub, tb, 32, 578);
            }
            g.DrawImage(finalPng, new RectangleF(32, 372, 1370, 192), new Rectangle(151, 660, 643, 176), GraphicsUnit.Pixel);
            using (Bitmap rSub = finalPng.Clone(new Rectangle(151, 187, 643, 176), PixelFormat.Format32bppArgb))
            {
                rSub.RotateFlip(RotateFlipType.Rotate180FlipNone);
                g.DrawImage(rSub, new RectangleF(32, 608, 1370, 192));
            }
        }
        sheet.Save(path, ImageFormat.Png);
        sheet.Dispose();
    }

    static void GenerateUvPreviewOverlay(Bitmap finalPng, string path)
    {
        Bitmap ov = new Bitmap(SIZE, SIZE, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(ov))
        {
            SetupGraphics(g);
            g.DrawImage(finalPng, 0, 0, SIZE, SIZE);

            using (Pen rp = new Pen(Color.FromArgb(200, 230, 40, 60), 1.5f))
            {
                g.DrawRectangle(rp, 70, 410, 36, 204);
                g.DrawRectangle(rp, 66, 368, 48, 68);
                g.DrawRectangle(rp, 66, 588, 48, 68);
                g.DrawRectangle(rp, 864, 416, 24, 192);
                g.DrawRectangle(rp, 856, 357, 40, 76);
                g.DrawRectangle(rp, 856, 591, 40, 76);
                g.DrawRectangle(rp, 622, 492, 66, 40);
                g.DrawRectangle(rp, 226, 700, 48, 30);
                g.DrawRectangle(rp, 226, 294, 48, 30);
                g.DrawRectangle(rp, 430, 710, 46, 20);
                g.DrawRectangle(rp, 430, 294, 46, 20);
                g.DrawRectangle(rp, 638, 710, 42, 20);
                g.DrawRectangle(rp, 638, 294, 42, 20);
            }
            using (Pen gp = new Pen(Color.FromArgb(200, 20, 180, 90), 1.5f) { DashStyle = DashStyle.Dash })
            {
                g.DrawRectangle(gp, 36, 385, 30, 253);
                g.DrawRectangle(gp, 416, 462, 188, 99);
                g.DrawRectangle(gp, 515, 700, 110, 112);
                g.DrawRectangle(gp, 515, 212, 110, 112);
                g.DrawRectangle(gp, 708, 692, 64, 60);
                g.DrawRectangle(gp, 708, 272, 64, 60);
                g.DrawRectangle(gp, 828, 428, 34, 168);
                g.DrawRectangle(gp, 889, 428, 29, 168);
                g.DrawRectangle(gp, 935, 390, 28, 244);
            }
            using (Font f = new Font("Microsoft YaHei", 13.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(200, 32, 38, 84)))
            using (SolidBrush fg = new SolidBrush(Color.White))
            {
                Action<string, float, float> tag = (txt, tx, ty) => {
                    SizeF sz = g.MeasureString(txt, f);
                    g.FillRectangle(bg, tx - 4, ty - 2, sz.Width + 8, sz.Height + 4);
                    g.DrawString(txt, f, fg, tx, ty);
                };
                tag("v10 UV 零遮挡校验图（红框=3D遮挡硬件 | 绿虚框=100%安全展示区 | 车顶 -90°CCW 车尾向前正视）", 14, 12);
                tag("◀ 车头 FRONT", 16, 280);
                tag("车尾 REAR ▶", 878, 280);
                tag("车顶 -90°CCW (后向前正视)", 416, 360);
                tag("副驾侧 RIGHT (180°)", 338, 152);
                tag("主驾侧 LEFT (0°正向)", 338, 848);
            }
        }
        ov.Save(path, ImageFormat.Png);
        ov.Dispose();
    }

    static void GenerateArtShowcase(Bitmap hood, Bitmap leftNoSkill, Bitmap right, string path)
    {
        Bitmap s = new Bitmap(1600, 620, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(s))
        {
            SetupGraphics(g);
            g.Clear(Color.FromArgb(228, 234, 248));
            using (Font f = new Font("Microsoft YaHei", 20f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(InkIndigo))
                g.DrawString("v10 原创立绘素材（主驾侧已无痕清除 AI 技能并直贴官方原版技能）", f, b, 30, 18);

            g.DrawImage(hood, new Rectangle(30, 74, 460, 460));
            g.DrawImage(leftNoSkill, new Rectangle(520, 74, 510, 286));
            // Preview official skill mounted on leftNoSkill at exact normalized ratio!
            DrawOfficialSkill(g, 520f + 0.261161f * 510f, 74f + 0.263228f * 286f, 0.152f * 510f, 0f);
            g.DrawImage(right, new Rectangle(1060, 246, 510, 286));

            using (Font f = new Font("Microsoft YaHei", 14f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(InkIndigo))
            {
                g.DrawString("① 引擎盖专用 · 斜仰回眸半身", f, b, 30, 548);
                g.DrawString("② 主驾侧专用 · 掌心直贴官方原版技能（无白边）", f, b, 520, 374);
                g.DrawString("③ 副驾侧专用 · 温柔回眸捧玫瑰花束", f, b, 1060, 546);
            }
        }
        s.Save(path, ImageFormat.Png);
        s.Dispose();
    }

    static void GenerateV10CompareSheet(Bitmap v10_1k, Bitmap v10_2k, string path)
    {
        string v9Path = Path.Combine(OUT_DIR, "firefly_marian_v9_1024.png");
        if (!File.Exists(v9Path)) return;

        using (Bitmap v9 = new Bitmap(v9Path))
        using (Bitmap sheet = new Bitmap(1560, 920, PixelFormat.Format24bppRgb))
        using (Graphics g = Graphics.FromImage(sheet))
        {
            SetupGraphics(g);
            g.Clear(Color.FromArgb(236, 240, 248));
            using (Font hf = new Font("Microsoft YaHei", 20f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font lf = new Font("Microsoft YaHei", 13f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush tb = new SolidBrush(InkIndigo))
            {
                g.DrawString("v9 vs v10 (1024 & 2048 Hi-Res) · 三项定向升级放大对比（主驾掌心真技能 + 车顶翻转正视 & 奢华衬线）", hf, tb, 24, 14);
                // 5 crops: Left palm skill closeup, Roof upright (rotated +90CW), Roof UV + X=622 seam, Right rear door, Rear tailgate
                Rectangle[] crops = {
                    new Rectangle(315, 685, 110, 100),
                    new Rectangle(410, 448, 200, 128),
                    new Rectangle(460, 420, 210, 180),
                    new Rectangle(510, 205, 130, 130),
                    new Rectangle(820, 410, 155, 200)
                };
                string[] labels = { "主驾侧掌心技能放大(4x)", "车顶后向前正视(旋转+90°预览)", "车顶原始UV+X=622无缝接缝", "副驾侧后门+裙边无重叠", "后尾门+后杠三安全带" };
                for (int i = 0; i < crops.Length; i++)
                {
                    int colX = 24 + i * 304;
                    g.DrawString(labels[i], lf, tb, colX, 52);
                    Rectangle r1 = crops[i];
                    Rectangle r2 = new Rectangle(r1.X * 2, r1.Y * 2, r1.Width * 2, r1.Height * 2);

                    if (i == 1)
                    {
                        // Rotate roof crop +90° CW so rear-to-front upright view is immediately obvious!
                        DrawRotatedCropNearest(g, v9, r1, RotateFlipType.Rotate90FlipNone, new Rectangle(colX, 74, 286, 256));
                        DrawRotatedCropNearest(g, v10_1k, r1, RotateFlipType.Rotate90FlipNone, new Rectangle(colX, 354, 286, 256));
                        DrawRotatedCropNearest(g, v10_2k, r2, RotateFlipType.Rotate90FlipNone, new Rectangle(colX, 634, 286, 256));
                    }
                    else
                    {
                        g.InterpolationMode = InterpolationMode.NearestNeighbor;
                        g.DrawImage(v9, new Rectangle(colX, 74, 286, 256), r1, GraphicsUnit.Pixel);
                        g.DrawImage(v10_1k, new Rectangle(colX, 354, 286, 256), r1, GraphicsUnit.Pixel);
                        g.DrawImage(v10_2k, new Rectangle(colX, 634, 286, 256), r2, GraphicsUnit.Pixel);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    }

                    using (Pen p = new Pen(InkIndigo, 1.5f))
                    {
                        g.DrawRectangle(p, colX, 74, 286, 256);
                        g.DrawRectangle(p, colX, 354, 286, 256);
                        g.DrawRectangle(p, colX, 634, 286, 256);
                    }
                    g.DrawString("v9 1024", lf, tb, colX + 4, 333);
                    g.DrawString("v10 1024 (4x SS + Lanczos3 + USM)", lf, tb, colX + 4, 613);
                    g.DrawString("v10 2048 Hi-Res", lf, tb, colX + 4, 893);
                }
            }
            sheet.Save(path, ImageFormat.Png);
        }
    }

    static void DrawRotatedCropNearest(Graphics g, Bitmap src, Rectangle crop, RotateFlipType rf, Rectangle dest)
    {
        using (Bitmap sub = src.Clone(crop, PixelFormat.Format24bppRgb))
        {
            sub.RotateFlip(rf);
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.DrawImage(sub, dest);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        }
    }
}
