# Cutout, Matting & Cinema Relighting Guide

## 1. Four-Stage High-Precision Cutout Pipeline

1. **Stage 1 — Foreground Extraction**:
   - **macOS (Zero Dependencies)**: Compile and run `scripts/cutout.swift` (`VNGenerateForegroundInstanceMaskRequest`). Note: macOS Vision neural engine requests may require running outside restricted sandboxes.
   - **Linux / Windows (Python Fallback)**:
     ```bash
     pip install rembg pillow numpy scipy
     rembg i -m isnet-anime input.jpg cutout.png      # for anime/illustration
     rembg i -m birefnet-general input.jpg cutout.png # for realistic photos/pets/objects
     ```
2. **Stage 2 — Exterior Flood-Fill Interior Hole Repair**:
   - Inspect `*_mask.png`. Bright highlights inside the subject (e.g. shiny neck, white collar, bright reflection) are occasionally punched out as false black holes.
   - Flood-fill from the 4 image borders on `mask < 128` to find TRUE exterior background; restore unvisited interior pixels to `alpha = 255` while preserving soft anti-aliased exterior borders.
3. **Stage 3 — Localized White-Background Alpha Matting & Color Decontamination**:
   - AI cutouts over white backgrounds often trap solid white pockets between loose hair strands, pet fur, or fine foliage.
   - Apply color-unmixing **STRICTLY inside localized outer-strand zones** (never globally across white garments, white roses, or bright skin!):
     ```text
     hairSignal = max((1 - min(r,g,b)) * 1.18, (max(r,g,b) - min(r,g,b)) * 1.40)
     matteA     = smoothstep(0.055, 0.21, hairSignal)
     C_fg       = clamp01((C_obs - (1 - effA)) / effA)   # removes white halo on dark themes
     ```
   - For outer foliage/floral wreaths with white blossoms, prefer **exterior 4-connected BFS flood-fill** (`minC > 0.970 && sat < 0.025`) rather than blind interior thresholding so white petals stay 100% solid.
4. **Stage 4 — 8-Connected Component Pruning**:
   - Run 8-connected BFS seeded from the subject's solid core across pixels with `alpha >= 18`, keeping a 1–2 px soft anti-aliased rim around visited pixels.
   - Zero out all unvisited pixels to eliminate 100% of floating specks and disconnected artifacts.

---

## 2. Five-Pass Cinema Relighting (Eliminating "Pasted Sticker" Edges)

| Pass | Technique | Key Parameters |
| :--- | :--- | :--- |
| **1. Backdrop Optical DOF** | Subtle Gaussian blur on backdrop inside ring | `sigma = 2.0–2.5 px` + gentle radial inner vignette |
| **2. Translucent Material Bleed** *(optional)* | Blend blurred backdrop through sheer outer veil/wings/feathers | Target bright low-sat outer fabric (`lum > 0.76, sat < 0.16`) outside face oval; `18%–50%` translucency |
| **3. Multi-Radius VFX Light Wrap** | Sample tight (`9 px`) and wide (`28 px`) blurred unclipped backdrop; Screen-blend into subject's outer `1–28 px` edge | Weight strongest on light-facing silhouette normals; melts hard cutout borders instantly |
| **4. Dual-Zone Style-Aware Lighting** | Outer subject matches backdrop color temperature & directional rim light (`nx, ny` from blurred alpha gradient); focal face/center gets a wide-feathered (`~300 px` cubic smoothstep) soft key light | `anime_cool_fair`: gentle cool-ivory `5800K` lift preventing yellow skin;<br/>`natural_photo`: subtle neutral key preserving natural skin tone;<br/>`crisp_3d`: minimal color shift + sharp specular rim |
| **5. Unified Atmospheric Sunbeam** | Screen-blend a soft directional light ray (and optional subtle lens flare) clipped to `union(circle, subject)` | Unifies foreground and background into one shared lens/atmosphere |
