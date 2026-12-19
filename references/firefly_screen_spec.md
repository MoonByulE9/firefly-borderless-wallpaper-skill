# NIO Firefly (蔚来萤火虫) Screen & Ambient-Ring Geometry Spec

## 1. Hard Display & Canvas Constants

| Parameter | Exact Value | Notes |
| :--- | :--- | :--- |
| **Infotainment Screen** | `2560 × 1600 px` (2.5K, 16:10) | Origin `(0, 0)` at top-left |
| **Ambient Ring Canvas** | `1600 × 1600 px` RGBA PNG | Lossless PNG with Alpha transparency (`hasAlpha = true`) |
| **Ring Top-Left on Screen** | `(1180, -258)` | `x = 2560 + 220 - 1600 = 1180` |
| **Ring Center on Screen** | `(1980, 542)` | Bottom of ring reaches `y = 1342` (`258 px` above screen bottom) |
| **Top Screen Clip** | `258 px` (`y < 258` invisible) | Measured from top of `1600 × 1600` canvas |
| **Right Screen Clip** | `220 px` (`x > 1380` invisible) | Measured from right of `1600 × 1600` canvas |
| **Visible Safe Zone** | `(x - 800)² + (y - 800)² ≤ 800²` AND `y ≥ 258` AND `x ≤ 1380` | Visual center of visible zone is roughly `(700, 930)` |

---

## 2. Three Circular Backdrop Crop Presets

The user can freely choose how much of the circular backdrop bleeds off the top and right edges of the screen:

### Preset A: `no_crop` (Full Floating Medallion — 不裁切)
- **Circle**: Center `(715, 920)`, Radius `535 px` (Diameter `1070 px`)
- **Screen Clip**: Top `0 px` (`top = 385 > 258`), Right `0 px` (`right = 1250 < 1380`)
- **Best For**: Badge/medallion look, **Top Pop-Out** (`127 px` clear headroom above the circle before `y = 258`), or **Top + Left + Bottom** 3-way pop-out.

### Preset B: `moderate_crop` (Immersive Edge-Bleeding Portal — 适度裁切 · Recommended Default)
- **Circle**: Center `(810, 795)`, Radius `685 px` (Diameter `1370 px`)
- **Screen Clip**: Top `~148 px` (`top = 110`), Right `~115 px` (`right = 1495`)
- **Visible Margins**: Left `125 px`, Bottom `120 px` inside the outer `1600 px` ring
- **Best For**: Eliminates the "floating sticker" look by anchoring naturally to the top-right screen bezel like Firefly's native ambient ring, while preserving generous room for **Left + Bottom** pop-out.

### Preset C: `heavy_crop` (Near Full Native Ring — 大幅裁切)
- **Circle**: Center `(800, 800)`, Radius `765 px` (Diameter `1530 px`)
- **Screen Clip**: Top `~223 px` (`top = 35`), Right `~185 px` (`right = 1565`)
- **Best For**: Sweeping scenic/architectural backdrops where maximum screen presence is desired, paired with subtle left or bottom pop-out.

---

## 3. Mandatory Backdrop Coverage Check

Whenever `bgOffsetY` or `bgOffsetX` is adjusted (e.g. shifting a scene downward so key upper architecture sits below `y = 258`), verify:

```text
bgDrawSize = (circleRadius * 2) * bgZoom
topSlack    = (bgDrawSize / 2 - circleRadius) - bgOffsetY >= 0
bottomSlack = (bgDrawSize / 2 - circleRadius) + bgOffsetY >= 0
leftSlack   = (bgDrawSize / 2 - circleRadius) - bgOffsetX >= 0
rightSlack  = (bgDrawSize / 2 - circleRadius) + bgOffsetX >= 0
```

If any slack is negative, an empty horizontal/vertical gap will appear inside the circle rim. Either increase `bgZoom` or seamlessly **outpaint** the backdrop image on that side before compositing.
