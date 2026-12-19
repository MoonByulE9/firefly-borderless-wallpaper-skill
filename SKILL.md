---
name: firefly-borderless-wallpaper
description: >-
  Design and produce custom borderless pop-out ambient-ring wallpapers (1600x1600 RGBA
  transparent PNG) for the NIO Firefly (蔚来萤火虫) 2.5K infotainment screen (2560x1600).
  Supports all subject styles (anime, realistic photography, pets, 3D renders, vehicles,
  objects), flexible circular backdrop cropping (no crop, moderate crop, heavy crop),
  and customizable pop-out directions (top, left, bottom, or combinations).
---

# NIO Firefly Borderless Wallpaper Skill

Create seamless, multi-theme-compatible borderless ambient-ring wallpapers (`1600 × 1600 px`
RGBA transparent PNG) for the NIO Firefly (蔚来萤火虫) infotainment display across any subject
style, framing, and composition preference.

Consult the bundled reference manuals whenever configuring geometry, matting, lighting, or pop-out rules:
- Screen coordinates & 3 ring crop presets: [references/firefly_screen_spec.md](./references/firefly_screen_spec.md)
- 4-stage cutout, VFX Light Wrap & style-aware lighting: [references/lighting_and_matting_guide.md](./references/lighting_and_matting_guide.md)
- Multi-subject styles, pop-out directions & edge termination: [references/popout_patterns.md](./references/popout_patterns.md)

## Quick Start Workflow

### Step 1: Collect Creative & Geometric Preferences
Briefly confirm 3 decisions with the user (provide sensible defaults so they can reply in one sentence):
1. **Subject & Style**: User-provided photo/artwork or AI-generated? What style (`anime`, `realistic_photo`, `pet`, `render_3d`) and framing (complete subject vs bust/cropped portrait)?
2. **Backdrop Scene & Ring Crop Level**:
   - Desired scene/reference (e.g. game CG, cathedral, starry sky, minimalist gradient, street night, nature).
   - Backdrop ring crop preference:
     - `no_crop` (`~1050–1120 px` diameter): full circle inside screen — best for **top pop-out** or badge framing.
     - `moderate_crop` (`~1320–1400 px`, **recommended default**): gentle top (`~120–160 px`) & right (`~90–130 px`) bleed — anchors naturally to the screen bezel like Firefly's native ambient ring.
     - `heavy_crop` (`~1480–1580 px`): near full native `1600 px` ambient ring for sweeping scenic backdrops.
3. **Pop-Out Direction(s)**: Choose **Top**, **Left**, **Bottom**, or a **Combination** (e.g. `Left + Bottom`, `Top + Left`, or `Top + Left + Bottom`).

### Step 2: Asset Preparation & Seamless Outpainting
1. **Backdrop (`1:1` square)**:
   - Must contain **NO characters** and **NO UI text/watermarks**.
   - Verify that after applying `bgZoom` and `bgOffset`, the backdrop covers **100%** of the circular ring (including top/right screen-overhang regions). If shifting the backdrop exposes an empty cap/margin, outpaint seamlessly before compositing.
2. **Subject**:
   - If a cropped bust/portrait has clipped foreground details (e.g. cut-off bouquet, hair, or clothing) that should pop out cleanly, outpaint only those clipped contours on a pure solid `#FFFFFF` background while preserving the original subject's face and core details faithfully. Avoid adding oversized decorative clutter that obscures the subject's original silhouette.

### Step 3: Four-Stage High-Precision Cutout
1. **Stage 1 — Foreground Extraction**:
   - On macOS: compile and run [scripts/cutout.swift](./scripts/cutout.swift) (Apple Vision `VNGenerateForegroundInstanceMaskRequest`).
   - On Linux/Windows: use Python `rembg` (e.g. `isnet-anime` / `birefnet-general`) as documented in [references/lighting_and_matting_guide.md](./references/lighting_and_matting_guide.md).
2. **Stage 2 — Mask Inspection & Interior Hole Repair**:
   - Visually inspect the grayscale mask (`*_mask.png`). Repair any false interior holes (bright clothing/highlights wrongly punched transparent) using exterior-border flood-fill.
3. **Stage 3 — Localized Hair / Fur / Foliage White-Matte Removal**:
   - For loose hair strands, pet fur, or foliage over a white background, apply localized white-background alpha matting & color decontamination `C_fg = (C_obs - (1 - a)) / a` **strictly within the outer loose-strand zone** — never blindly across white flowers, skin, sheer fabric, or white fur cores.
4. **Stage 4 — Connected-Component Speck Pruning**:
   - Run 8-connected BFS from the subject's solid center and erase all disconnected floating specks/artifacts.

### Step 4: Pop-Out Composition & Style-Aware Relighting
Create a working `config.json` from [config.example.json](./config.example.json) and run [scripts/compose_wallpaper.swift](./scripts/compose_wallpaper.swift) (or equivalent Python pipeline):
1. **Visible-Zone Safety**: Keep all critical subject features and pop-out tips strictly inside the Firefly visible zone (`y >= 258`, `x <= 1380`, `r <= 800`).
2. **Cropped-Subject Edge Termination**:
   - Complete subjects (`full_subject`): render 100% solid pop-out directly.
   - Cropped subjects (e.g. bust portraits with cut-off arms): default to `ring_arc_fade_with_beam` — align a short, smooth fade strictly along the backdrop ring arc and veil it with a physically-motivated directional light beam matching the backdrop's real light source so it works cleanly on dark, light, and colored car themes. Alternatively support `outpaint_complete` or `hard_inside_ring` per user preference.
3. **Cinema-Grade Lighting Unification**:
   - Apply subtle optical DOF blur (`~2.0–2.5 px`) to the backdrop.
   - Apply multi-radius **VFX Light Wrap** (`9 px` + `28 px`) and normal-based directional rim lighting matching the backdrop's light angle.
   - Apply **dual-zone lighting** suited to the subject style: scene-matched outer temperature + wide-feathered (`~300 px`, zero visible halo) soft key light on the focal subject (`anime_cool_fair` for anime portraits, `natural_photo` for realistic portraits/pets, `crisp_3d` for hard-surface renders).
   - Add a subtle unified atmospheric light ray spanning both backdrop and subject.

### Step 5: Restrained Multi-Depth Atmosphere Elements (Optional)
When appropriate for the theme, add `6–10` restrained drifting elements (`rose_petals`, `sakura`, `snow`, `fireflies`, `stardust`, or `none`) across 3 optical depth planes (blurred background inside ring, crisp-soft midground breaking outside ring, soft-bokeh foreground on outer periphery). Keep all elements clear of the subject's face and strictly inside the visible red zone.

### Step 6: Mandatory Four-Way Visual Verification
Always generate and visually inspect ALL four verification outputs before presenting the final wallpaper:
1. **Automated Spec Assertion**: Exact `1600 × 1600 px`, `RGBA` (`hasAlpha = true`), lossless PNG.
2. **Reference-Style Screen Crop Diagram**: Full `2560 × 1600` screen bezel with translucent top/right overhang showing exact crop proportions and confirming zero empty backdrop gaps.
3. **Multi-Theme Car Mockups (`2560 × 1600`)**: Inspect on **Dark**, **Light**, AND **Colored (e.g. Firefly Mint Green)** themes to catch white fringes, dark holes, or color-bleeding fades.
4. **1:1 Close-Up Seam Crops**: Inspect top silhouette, loose hair/fur wisps, edge termination seams, and ring top arc at 100% magnification.
