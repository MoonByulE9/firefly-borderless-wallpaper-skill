# Rendering, 4x Supersampling, Alpha Cutout & Silky UV Edge Anti-Aliasing

## 1. Why `1024` Direct Rendering Looks Blurry & How `4x` Fixes It
- Drawing small typography (`14–22 px`), thin `1 px` pinstripes, and scaled `1344×756` character art straight onto a `1024×1024` GDI+ surface introduces soft bilinear mush and jagged diagonal text strokes.
- **Solution in `FireflyLiveryCore`**:
  1. Render everything at **`4096 × 4096`** (`ScaleTransform(4, 4)` in logical `0..1024` coords).
  2. Downsample via **true 2-pass separable Lanczos-3** (`Lanczos3Downsample`) to `1024×1024` and `2048×2048`.
  3. Apply a **subtle controlled Unsharp Mask** BEFORE template masking (`1024`: `sigma=0.85, amount=0.36, threshold=4`; `2048`: `sigma=1.05, amount=0.42, threshold=4`). Never sharpen AFTER masking, or outer curved UV borders ring.

## 2. Why Curved UV Borders Stairstep & How Structure-Tensor SDF Eliminates Them
- The official `1024×1024` JPEG template (`firefly_uv_template_1024.jpg`) encodes borders across `~17` gray levels (`238..255`) with quantized `1 px` stairsteps along shallow `1:4..1:10` arcs (wheel arches, hood, bumper corners, C-pillars, tailgate) plus `8×8` JPEG ringing.
- A tiny `3×3` Gaussian or hard `minC <= 247` cutoff preserves those flat `4–8 px` stairsteps — and upscaling directly to `2048` turns `1 px` steps into `2 px` blocks.
- **Our `BuildSilkyCurvedAlphaMasks` Pipeline**:
  1. Map `avg 238.0..255.0 -> 0..1` occupancy, then Catmull-Rom upsample to `2048×2048`.
  2. Compute the smoothed 2D **Structure Tensor** (`rho = 4.0`) to extract exact local boundary tangent `(tx, ty)` and corner coherence `coh`.
  3. Run **3 passes of coherence-weighted 1D Gaussian smoothing along the tangent** (`radius = ±8 @2048, sigma_t = 3.6`, blended by `coh^1.5`): melts shallow staircases into smooth continuous arcs while preserving sharp `90°` corners (`coh -> 0`) and keeping `3 px` door shutlines wide open.
  4. Evaluate sub-pixel **Signed Distance** to the smooth `0.42` iso-contour and apply C1 smoothstep ramps (`2048`: `halfRamp = 0.95 px`; `1024`: `halfRamp = 1.35 px` + `2×2` area integration).
  5. Strictly zero alpha outside `nearW1k` (`>2 px` at `1024` / `>4 px` at `2048`) and composite edges against pure `#ECEDF1` (`BGR: 241, 237, 236`) -> **zero white halos, zero outer background changes (`Modified: 0`)**.

## 3. Extracting Official Game `.webp` Sprites & White-BG Art
- **White-background art (`CutoutWhiteBackground`)**: Run BFS flood-fill from all 4 borders (`min(R,G,B) >= 246` and `max-min <= 12`). Never use a global chroma key, or white bridal dresses, gloves, and highlights become holes!
- **Official `.webp` game sprites (`Extract-SpriteCutout.ps1`)**:
  - Decode via WPF `BitmapDecoder` (WIC natively supports RGBA WebP on Windows 10/11).
  - Check whether `A == 0` pixels contain real additive data or VP8 macroblock junk! In NIKKE Live2D `.webp` exports, `A == 0` is neutral `(111, 108, 111)` garbage while `A = 1..255` is **straight alpha**. Keep original `R, G, B` 100% untouched (`RGBChangedWhereKept == 0`), zero `A == 0` pixels (`dirtyA0 = 0`), and mask ONLY opaque non-skill areas (gloved fingers/veil) cleanly.
  - Resample with **premultiplied-alpha Lanczos-3** when upscaling sprites for the `4096` master so transparent borders never pick up dark halos.
