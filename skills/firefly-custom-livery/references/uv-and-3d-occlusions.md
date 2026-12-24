# NIO firefly UV Map & Real-3D Hardware Occlusion Reference

Measured directly from the official `1024×1024` Firefly template (`resources/firefly_uv_template_1024.jpg`) and verified frame-by-frame against real in-car infotainment 3D renders.

## Coordinate System & Panel Rotations

- Canvas: **`1024 × 1024 px`**, Front points **`-X` (Left)**, Rear points **`+X` (Right)**.
- Symmetry centerline: **`Y = 511.5`** (`Y < 511.5` = Car's Right / Passenger side; `Y > 511.5` = Car's Left / Driver side).
- Template background: light cool gray **`#ECEDF1`** (`BGR: 241, 237, 236`), `25` white UV islands (`min(R,G,B) >= 248`: `356,191 px`, `~34.2%–34.8%`; far gray `>2 px`: `660,382 px`).

| Panel | UV Bounds (`X0..X1, Y0..Y1`) | Upright Rotation Rule |
|---|---|---|
| **Z1 Front Bumper** | `13..149, 314..709` | `+90° CW` (top points `+X` windshield) |
| **Z2 Hood** | `137..292, 370..653` | `+90° CW` (top points `+X` windshield) |
| **Z3 Roof** | `394..622, 401..622` | **`-90° CCW` for infotainment rear-to-front view** (top points `-X` front, reads `+Y -> -Y`); `+90° CW` only if designing specifically for front-standing view |
| **Z4 A/C-Pillars & Crown** | `252..794, 249..774` | Drawn in ONE global UV pass with Roof |
| **Z5 Left Side (Driver)** | `151..794, 650..836` | **`0°` upright** (beltline `Y~692` up, skirt `Y~814` down, front left) |
| **Z6 Right Side (Passenger)** | `151..794, 187..374` | **`180°` rotated** (beltline `Y~331` down, skirt `Y~210` up, front left) |
| **Z7 Side Mirrors (×4)** | `428..505, 334..395` & `629..690` | Too small for faces; stripes/small badges only |
| **Z8 Rear Tailgate** | `824..919, 357..666` | **`-90° CCW`** (top points `-X` glass, reads `+Y -> -Y`) |
| **Z9 Rear Bumper** | `934..990, 312..711` | **`-90° CCW`** (continuous below Tailgate across `X: 920..933` gap) |
| **Tiny Detached Trim (×8)** | `Y: 11..61` & `962..1012` | Clean stripes / small stars only (no faces/text) |

---

## Real-3D Hardware Forbidden Zones (Invisible on 2D White Template!)

### 1. Front Bumper (`Z1`, helper `404×290`, `+90° CW`: `X = 290 - v`, `Y = 309.5 + u`)
- **FORBIDDEN — Center Black Pill Grille & Logo**: `X: 70..106` (`v: 184..220`), `Y: 410..614` (`u: 100..304`).
- **FORBIDDEN — Triple Headlights**: `X: 66..114` (`v: 176..224`), `Y: 368..436` (`u: 58..126`) & `Y: 588..656` (`u: 278..346`).
- **FORBIDDEN — Lower Black Chin Lip**: `X: 18..36` (`v: 254..272`), `Y: 336..688`.
- **SAFE LOWER FRONT BUMPER BAND (`30 × 253 px`)**: **`X: 36..66` (`v: 224..254`), `Y: 385..638` (`u: 75..328`)**. Ideal for center badge (`u=202, v=241`) and small logo (`u: 276..320`).

### 2. Hood (`Z2`)
- **SAFE TAPERED BOX**: **`X: 150..274` (`v: 16..140`), `Y: 386..636` (`u: 76..326`)** (tapers at front tip `X=150` to `Y: 410..612`). Keep text `>= 14 px` inside `Y=644` curve.

### 3. Roof + Rear Crown + Shark-Fin (`Z3` / `Z4`)
- **FORBIDDEN — Black Shark-Fin Antenna**: **`X: 622..688, Y: 492..532`** (center `X=656, Y=511.5`).
- **SAFE ROOF CENTERPIECE BOX (`188 × 99 px`)**: **`X: 416..604, Y: 462..561`**.
- **UNIFIED SEAMLESS ROOF BAND Y-COORDINATES (`X: 390..824`)** — prevents `X=622` 10px steps and `X=394` 19px white notches:
  - Right Wing (`Y < 511.5`): main band `Y: 360..436`, accent `Y: 436..448`, gold `Y: 450..453`, hairline `Y: 457..458`.
  - Center White Channel: **`Y: 458..565` (`107 px`)**.
  - Left Wing (`Y > 511.5`): hairline `Y: 565..566`, gold `Y: 570..573`, accent `Y: 575..587`, main band `Y: 587..664`.

### 4. Left & Right Sides (`Z5`: `X=145+lx, Y=650+ly` | `Z6`: `X=805-lx, Y=374-ly`)
- **FORBIDDEN — Front Fender ADAS Side-Camera Pods**: **`X: 226..274, ly: 50..80`** (Left `lx: 81..129`, Right `lx: 531..579`).
- **FORBIDDEN — Front Door Flush Handles**: **`X: 430..476, ly: 60..80`** (Left `lx: 285..331`, Right `lx: 329..375`).
- **FORBIDDEN — Rear Door Flush Handles**: **`X: 638..680, ly: 60..80`** (Left `lx: 493..535`, Right `lx: 125..167`).
- **FORBIDDEN — Side Mirror Overhang**: `X: 290..340, ly: 42..70`.
- **FORBIDDEN — Door Shutline Gray Gaps**: `X: 282..288` (Fender/Front), `X: 488..496` (B-pillar), `X: 693..700` (Rear/C-pillar). Keep faces/text off `X: 488..496`!
- **FORBIDDEN — Black Rocker Sill**: **`ly > 164`** (`Left Y > 814`, `Right Y < 210`). Keep characters/text inside `ly: 48..162`.
- **FORBIDDEN — Wheel Arches**: Front bites `ly > 82` (`X < 180`), `ly > 96` (`X: 180..220`) to `(X=250, ly=117)`. Rear bites `X > 653` at `ly=124`, `X > 634` at `ly=144`, `X > 625` at `ly=164`.
- **SAFE SIDE ZONES**:
  - **Rear Door 100%-Clear Safe Box (`110 × 112 px`)**: **`X: 515..625`** (`Left Y: 700..812` / `Right Y: 212..324`).
  - **C-Pillar Flat Safe Zones (best for Q-chibi / circular badges)**: Left **`(X=740, Y=720)`**, Right **`(X=740, Y=304)`**, `dia <= 40 px`.

### 5. Rear Tailgate (`Z8`) & Rear Bumper (`Z9`, helper `404×166`, `-90° CCW`: `X = 816 + v`, `Y = 713.5 - u`)
- **FORBIDDEN — Black Pill Taillight Bar**: **`X: 864..888` (`v: 48..72`), `Y: 416..608` (`u: 105..298`)**.
- **FORBIDDEN — Triple Red Taillight Rings**: **`X: 856..896` (`v: 40..80`), `Y: 357..433` (`u: 280..356`) & `Y: 591..667` (`u: 47..123`)**.
- **FORBIDDEN — Gray Shutline Gap**: **`X: 920..933` (`v: 104..117`)**.
- **3 VERIFIED SAFE REAR BANDS**:
  1. **Upper Tailgate (`34 × 168 px`)**: **`X: 828..862` (`v: 12..46`), `Y: 428..596` (`u: 118..286`)** — ideal for level script + small Q-chibi (`h <= 31 px`).
  2. **Lower Tailgate (`29 × 168 px`)**: **`X: 889..918` (`v: 73..102`), `Y: 428..596` (`u: 118..286`)** — ideal for brand/character wordmarks.
  3. **Painted Lower Rear Bumper (`28 × 244 px`)**: **`X: 935..963` (`v: 119..147`), `Y: 390..634` (`u: 80..324`)** — fully visible above the matte black diffuser!
