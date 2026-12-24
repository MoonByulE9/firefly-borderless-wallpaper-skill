---
name: firefly-custom-livery
description: >-
  Design, composite, and verify custom 1024x1024 and 2048x2048 3D car wraps (especially anime itasha liveries)
  for the NIO firefly (蔚来萤火虫) infotainment template. Use whenever creating or debugging a Firefly car wrap,
  avoiding real-3D hardware occlusions (black pill light bars, ADAS side cameras, flush handles, shark-fin),
  aligning roof-to-tailgate UV seams, extracting straight-alpha/white-bg game sprites cleanly, or fixing jagged
  UV boundary edges.
---

# NIO firefly (蔚来萤火虫) Custom Livery Skill

Build clean, sharp, 3D-occlusion-free `1024×1024` (and `2048×2048` Hi-Res) custom liveries that pass the Firefly infotainment's strict template recognizer without losing detail or clipping faces/logos behind 3D car hardware.

## Hard Rules (Never Violate)

1. **Preserve the outer `#ECEDF1` gray template background**: Never paint or bleed outside the white UV islands. Far outer background (`> 2 px` at `1024`, `> 4 px` at `2048`) must remain bit-identical (`Modified: 0`, `MaxChannelDiff: 0`) or the infotainment system may reject the decal.
2. **Respect verified 3D hardware occlusions**: Read [UV Coordinates & 3D Occlusion Map](./references/uv-and-3d-occlusions.md) BEFORE placing any character, Q-chibi, emblem, or text. Real-car black pill bars, side cameras, flush handles, wheel-arch flares, rocker sills, and the rear roof shark-fin are NOT visible in the flat 2D template!
3. **Never put white die-cut rims around translucent VFX**: Draw white die-cut rims around opaque characters/Q-chibis ONLY; composite translucent energy effects, feathers, or lens flares afterward in `CompositingMode.SourceOver`.
4. **Never upscale `1024` graphics straight to `2048` or mask with hard thresholds**: Render at `4096×4096` (`4×` supersampling) -> Lanczos-3 downsample + controlled USM BEFORE masking, and apply the Structure-Tensor SDF mask (`FireflyLiveryCore`) so shallow curved borders stay smooth.

## Workflow

### Step 1: Prepare & Cut Out Character / VFX Assets
- Avoid pasting rectangular wallpapers with backgrounds straight onto doors/hoods. Use clean full cutouts (`#FFFFFF` bg or alpha PNG) oriented to the panel's flow; see [Itasha Design Guide](./references/itasha-design-guide.md).
- Run [Extract-SpriteCutout.ps1](./scripts/Extract-SpriteCutout.ps1) to cleanly remove `#FFFFFF` backgrounds (outer BFS flood-fill, preserving white dresses/highlights) or clean straight-alpha game `.webp`/`.png` sprites (`dirtyA0 = 0`, zero RGB mutation).
  - *Note on game `.webp` VFX*: Inspect raw RGBA first. Many Live2D/Spine exports use straight alpha (`A=1..45` for soft glows, `A=0` containing VP8 macroblock garbage) — never boost `A==0` pixels or mirror pixels heuristically.

### Step 2: Lay Out Panels Using Verified 3D-Safe Coordinates
- Load the official template at [firefly_uv_template_1024.jpg](./resources/firefly_uv_template_1024.jpg).
- Check exact rotations & safe zones in [uv-and-3d-occlusions.md](./references/uv-and-3d-occlusions.md):
  - **Hood (`Z2`) & Front Bumper (`Z1`)**: `+90° CW` upright from front. Keep bumper logos/badges inside `X: 36..66, Y: 385..638` (below the black pill grille!).
  - **Roof (`Z3`) + A/C-Pillars + Rear Crown + Hatch**: Draw in ONE continuous global UV pass (`X: 390..824`) so there is zero `10 px` jog at `X=622` and zero white notches at `X=394`. Orient roof centerpiece **`-90° CCW`** (upright from **rear-to-front**, matching infotainment 3D preview) inside `X: 416..604, Y: 462..561` (clear of shark-fin `X: 622..688`).
  - **Left Side (`Z5`) `0°` / Right Side (`Z6`) `180°`**: Keep hero faces clear of `X: 226..274` (ADAS camera), `X: 430..476` & `638..680` (flush handles), `X: 282..288` & `488..496` & `693..700` (shutlines), and `ly > 164` (black rocker sill). Best 100%-clear side text/Q-chibi zones: Rear Door `X: 515..625` and C-Pillar flat zones `(740, 720)` / `(740, 304)`.
  - **Rear Tailgate (`Z8`) `-90° CCW`**: Split cleanly into Upper (`X: 828..862`) and Lower (`X: 889..918`) bands straddling the black pill taillight bar (`X: 864..888`), plus painted Lower Rear Bumper (`X: 935..963`).

### Step 3: Render at 4x Supersampling & Silky SDF Mask
- Reuse [FireflyLiveryCore.cs](./resources/FireflyLiveryCore.cs) (`4096×4096` master -> `Lanczos3Downsample` -> `ApplyUnsharpMask` -> `BuildSilkyCurvedAlphaMasks` -> `ApplySilkyMask1024` / `ApplySilkyMask2048`). See [Rendering & Anti-Aliasing Guide](./references/rendering-and-aa.md).
- Compile & run any custom `.cs` livery via [Build-FireflyLivery.ps1](./scripts/Build-FireflyLivery.ps1).
- Reference complete working implementation: `examples/marian-bridal-itasha/render_livery_v10.cs`.

### Step 4: Mandatory Verification Before Shipping
1. Run pixel-integrity verification:
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Verify-FireflyMask.ps1 `
     -TemplatePath .\resources\firefly_uv_template_1024.jpg `
     -Output1024Path <out_1024.png> `
     -Output2048Path <out_2048.png>
   ```
   Confirm `OuterGrayModified == 0`, `MaxChannelDiff == 0`, and all 25 white islands covered (`>80%` each).
2. Visually inspect:
   - `parts_sheet` (every panel rotated to human-eye upright orientation, checking Roof rear-to-front!).
   - `seam_check` (gaps removed, verifying `X=394`, `X=622`, door shutlines, tailgate-to-bumper).
   - `6×` zoomed curved UV borders on both `1024` and `2048` (wheel arches, hood curves, bumper corners, C-pillars, tailgate).
