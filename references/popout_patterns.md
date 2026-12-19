# Multi-Subject Styles, Pop-Out Directions & Edge Termination Patterns

## 1. Style-Specific Guidelines

| Subject Style | Composition & Matting Notes | Lighting Notes |
| :--- | :--- | :--- |
| **Anime / Illustration** | Preserve crisp ink outlines & eye highlights; protect white ribbons/flowers from hair matting | Dual-zone lighting works best: rich scene-matched outer rim + cool-fair `~5800K` wide softbox on face |
| **Realistic Photography (Human)** | Watch for stray flyaway hair strands; keep skin texture natural (no harsh contrast) | Use `natural_photo` key light (subtle warmth balance, never over-whitened); match real camera bokeh DOF (`2.5–3.5 px`) |
| **Pets (Cats / Dogs)** | Prioritize fur-tip matting & 8-connected speck cleanup; pointed ears & curled tails make iconic pop-outs | Keep eye catchlights crisp; warm/cool rim wrap along outer fur makes pets glow naturally |
| **3D Renders / Figures / Cars / Mecha** | Keep hard-surface edges razor-sharp (minimal edge softening); preserve metallic/paint reflections | Use `crisp_3d` lighting: lower diffuse color wash, emphasize crisp specular rim light matching backdrop color |

---

## 2. Pop-Out Direction Matrix

Because the right side of the `1600 px` ring is clipped by `220 px` (`x > 1380`), valid pop-out directions are **Top**, **Left**, **Bottom**, or **Combinations**:

| Direction(s) | Recommended Ring Crop Preset | Safe Zone Rules |
| :--- | :--- | :--- |
| **Top Only** | `no_crop` (`R ≈ 520–540`, center `(715, 950)`) | Keep pop-out peak strictly `y ≥ 275` (`17 px+` safety margin below `y = 258`) |
| **Left Only** | `moderate_crop` or `heavy_crop` | Huge horizontal room (`1180 px` to screen left); keep tips inside outer `r ≤ 800` |
| **Bottom Only** | `moderate_crop` (`R ≈ 650–685`) | Keep lowest pop-out tip `y ≤ 1575` and `r ≤ 800` |
| **Left + Bottom** *(Classic Portal)* | `moderate_crop` (`R ≈ 685`, center `(810, 795)`) | Ideal balance of native bezel anchoring + dramatic 2-way pop-out |
| **Top + Left** | `no_crop` (`R ≈ 520`, center `(740, 960)`) | Great for pets (ears up + tail left) or leaping characters |
| **Top + Left + Bottom** | `no_crop` (`R ≈ 490–520`, center `(730, 940)`) | Maximum 3D floating medallion impact |

---

## 3. Edge Termination Strategies for Cropped Subjects

Complete standalone subjects (`full_subject`) need no special termination. For **cropped subjects** (e.g. bust portraits with cut-off arms/waist), choose one of 3 proven strategies:

1. **`ring_arc_fade_with_beam` (Recommended Default for Multi-Theme Cars)**:
   - Fade ONLY the cropped edge tightly along the backdrop ring arc (`distToCirc ∈ [R - 18, R + 22]`), while keeping intact focal elements (bouquet, hair, hands) 100% solid.
   - Veil the short fade transition with a physically-motivated directional light beam matching the backdrop's real light source (with subtle dust motes).
   - **Why**: Pure alpha-faded skin looks ghostly/discolored on dark or green Firefly themes; a motivated directional light beam makes the dissolve look optically natural on **every** car theme color.
2. **`outpaint_complete` (100% Solid Organic Silhouette)**:
   - Use AI outpainting on pure `#FFFFFF` to organically finish the cropped edge with matching clothing (e.g. lace chiffon sleeves, collar) or foreground accents.
   - **Pitfall to avoid**: Never add bulky extra flowers/props that merge with and obscure the subject's original silhouette (e.g. ruining a compact handheld bouquet's round shape).
3. **`hard_inside_ring` (Crisp Architectural Frame)**:
   - Clip the cropped arm/body edge strictly behind the front ring stroke (`dist ≤ R`), while placing only complete pop-out elements in front of the ring with a subtle drop shadow onto the ring.
   - **Pitfall to avoid**: On large 2.5K screens, wide bare-skin arms sliced straight by a thin ring line can occasionally feel slightly abrupt compared to `ring_arc_fade_with_beam`.
