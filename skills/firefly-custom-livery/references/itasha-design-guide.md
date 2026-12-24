# Firefly Itasha Design Guide (Lessons Learned v1 -> v10)

Real design mistakes caught across 10 iterations + real-world NIKKE car-wrap studies:

## 1. Never Paste Rectangular Reference Photos Onto Panels
- Cropping rectangular portraits and feathering them onto a beige/ivory base looks like glued stickers and causes harsh 3D seam mismatches when one door uses a dark wallpaper and adjacent panels are bright white.
- **Fix**: Keep the body **crisp Pearl White (`#FCFDFE`–`#F4F8FD`)**, generate or cut out **clean full-silhouette characters** posed dynamically for each panel (Hood semi-profile leaning, Left/Right wide reclining/combat/full-body poses that fill the low `119–150 px` door height naturally), and layer them OVER vector geometry.

## 2. Use Pro Itasha Graphic Structure (Inspired by Real-World NIKKE Wraps)
- **Asymmetric Hood Split**: Character cutout on one half (`~48%`), diagonal color shards + skewed multi-stroke giant block lettering (`MARIAN`) + white-stroked script overlay (`Last Affection`) slicing continuously down onto the Front Bumper on the other half.
- **Double-Layer Typography**:
  - Bottom giant skewed (`-0.22..-0.26` shear) `Impact` letters with bold dark outline + white die-cut middle stroke + diagonal satin sheen clipped inside.
  - Top swooping `Monotype Corsiva` script with thick white vinyl outline + indigo shadow crossing over.
  - On the **Roof**, ditch stiff geometric sans-serif (`Bahnschrift`) for a **wide-tracked luxury serif** (`Palatino Linotype`, `M A R I A N`) paired with a delicate diamond divider above `Last Affection`.
- **Clean Patterns (Kill Scribbly Blobs!)**:
  - Never draw stacked concentric ellipse rings as "line-art roses" — at 1024px they read as tangled yarn scribbles.
  - Instead, clip wide crisp prism grids (`38 px`), translucent diagonal satin speed-sheen slashes, isolated 4-point sparkles, and single clean teardrop petals inside colored bands.

## 3. Respect Grounded Gravity & Die-Cut Rim Boundaries
- Full-body side poses should plant heels/skirts cleanly along the lower door rocker (`ly <= 162`) rather than floating awkwardly in mid-air.
- Apply the `2.2–2.6 px` **white vinyl die-cut rim** ONLY to opaque characters and circular Q-chibis (`DrawCharacterWithWhiteRim`), NEVER to translucent energy/VFX sprites (`official_skill_v9`), which must be composited afterward via `CompositingMode.SourceOver`.

## 4. Design Roof & Rear for Infotainment Viewing Angles
- The Firefly 3D car preview frequently rotates over the **rear** looking **forward** (`527.mp4`). Always orient Roof typography **`-90° CCW`** (rear-to-front upright) unless a user explicitly requests front-standing orientation.
- Keep Rear Tailgate text strictly **horizontal (`0°`)** inside the narrow `29–34 px` Upper/Lower bands — tilting `-8°` causes letters to clip into the black pill taillight bar!
