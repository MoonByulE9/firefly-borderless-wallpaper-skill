import Foundation
import CoreGraphics
import ImageIO
import UniformTypeIdentifiers

// ============================================================================
// Universal NIO Firefly (蔚来萤火虫) Borderless Wallpaper Compositor
// Reads a JSON config file (see config.example.json) and produces:
//   1. <outputDir>/<outputName>        (1600x1600 RGBA transparent PNG)
//   2. <outputDir>/demo_spec_diagram.png (2560x1600 reference crop diagram)
//   3. <outputDir>/check_red_zone.png    (tutorial-style red visible zone)
//   4. <outputDir>/preview_dark.png      (Dark car theme mockup)
//   5. <outputDir>/preview_mint.png      (Firefly Mint Green theme mockup)
//   6. <outputDir>/preview_light.png     (Light car theme mockup)
//
// Usage: compose_wallpaper <config.json>
// ============================================================================

struct AssetsCfg: Codable {
    let subjectCutout: String
    let background: String
    let outputDir: String
    let outputName: String
}

struct RingCropCfg: Codable {
    let preset: String?          // "no_crop" | "moderate_crop" | "heavy_crop"
    let circleCenterX: Double?
    let circleCenterY: Double?
    let circleRadius: Double?
    let bgZoom: Double?
    let bgOffsetX: Double?
    let bgOffsetY: Double?
}

struct SubjectCfg: Codable {
    let size: Double
    let centerX: Double
    let topY: Double
    let popoutDirections: [String]?
    let edgeTermination: String? // "full_subject" | "hard_inside_ring"
    let pruneFloatingSpecks: Bool?
}

struct RingStyleCfg: Codable {
    let enabled: Bool?
    let colorRGB: [Double]?
    let lineWidth: Double?
    let outerGlowAlpha: Double?
}

struct KeyLightCfg: Codable {
    let enabled: Bool?
    let mode: String?            // "anime_cool_fair" | "natural_photo" | "crisp_3d"
    let centerOffsetYRatio: Double?
    let radius: Double?
    let strength: Double?
}

struct LightingCfg: Codable {
    let bgDofRadius: Double?
    let lightWrapStrength: Double?
    let envWarmth: Double?       // -1.0 (cool) .. 0.0 (neutral) .. +1.0 (warm golden)
    let lightDirectionDeg: Double?
    let subjectKeyLight: KeyLightCfg?
    let unifiedSunbeamAlpha: Double?
}

struct AtmosphereCfg: Codable {
    let particleType: String?    // "none" | "rose_petals" | "sakura" | "snow" | "fireflies" | "stardust"
    let count: Int?
}

struct WallpaperConfig: Codable {
    let style: String?           // "anime" | "realistic_photo" | "pet" | "render_3d"
    let assets: AssetsCfg
    let ringCrop: RingCropCfg
    let subject: SubjectCfg
    let ringStyle: RingStyleCfg?
    let lighting: LightingCfg?
    let atmosphere: AtmosphereCfg?
}

guard CommandLine.arguments.count >= 2 else {
    fputs("Usage: compose_wallpaper <config.json>\n", stderr)
    exit(1)
}

let configURL = URL(fileURLWithPath: CommandLine.arguments[1])
let configDir = configURL.deletingLastPathComponent()
let cfgData = try Data(contentsOf: configURL)
let cfg = try JSONDecoder().decode(WallpaperConfig.self, from: cfgData)

func resolvePath(_ path: String) -> URL {
    if path.hasPrefix("/") { return URL(fileURLWithPath: path) }
    return configDir.appendingPathComponent(path)
}

let cs = CGColorSpace(name: CGColorSpace.sRGB)!

func loadCGImage(_ url: URL) -> CGImage {
    guard let src = CGImageSourceCreateWithURL(url as CFURL, nil),
          let img = CGImageSourceCreateImageAtIndex(src, 0, nil) else {
        fatalError("Failed to load image: \(url.path)")
    }
    return img
}

func savePNG(_ image: CGImage, to url: URL) {
    try? FileManager.default.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
    guard let dest = CGImageDestinationCreateWithURL(url as CFURL, UTType.png.identifier as CFString, 1, nil) else {
        fatalError("Failed to create PNG destination: \(url.path)")
    }
    CGImageDestinationAddImage(dest, image, nil)
    guard CGImageDestinationFinalize(dest) else {
        fatalError("Failed to write PNG: \(url.path)")
    }
}

func extractRGBA(_ img: CGImage) -> [UInt8] {
    let w = img.width, h = img.height
    var bytes = [UInt8](repeating: 0, count: w * h * 4)
    let c = CGContext(data: &bytes, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    c.draw(img, in: CGRect(x: 0, y: 0, width: w, height: h))
    return bytes
}

func cgImageFromRGBA(_ bytes: inout [UInt8], width: Int, height: Int) -> CGImage {
    let c = CGContext(data: &bytes, width: width, height: height, bitsPerComponent: 8, bytesPerRow: width * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    return c.makeImage()!
}

// Pure-Swift fast 3-pass separable box blur (accurate Gaussian approximation, zero Metal/sandbox issues)
func boxBlurPass(_ src: [Float], _ dst: inout [Float], w: Int, h: Int, r: Int, horizontal: Bool, clampEdge: Bool) {
    let inv = 1.0 / Float(2 * r + 1)
    if horizontal {
        for y in 0..<h {
            let rowOff = y * w * 4
            var a0: Float = 0, a1: Float = 0, a2: Float = 0, a3: Float = 0
            for k in -r...r {
                let sx = clampEdge ? max(0, min(w - 1, k)) : k
                if sx >= 0 && sx < w {
                    let i = rowOff + sx * 4
                    a0 += src[i]; a1 += src[i + 1]; a2 += src[i + 2]; a3 += src[i + 3]
                }
            }
            for x in 0..<w {
                let o = rowOff + x * 4
                dst[o] = a0 * inv; dst[o + 1] = a1 * inv; dst[o + 2] = a2 * inv; dst[o + 3] = a3 * inv
                let rx = clampEdge ? max(0, min(w - 1, x - r)) : (x - r)
                let ax = clampEdge ? max(0, min(w - 1, x + r + 1)) : (x + r + 1)
                if rx >= 0 && rx < w { let i = rowOff + rx * 4; a0 -= src[i]; a1 -= src[i + 1]; a2 -= src[i + 2]; a3 -= src[i + 3] }
                if ax >= 0 && ax < w { let i = rowOff + ax * 4; a0 += src[i]; a1 += src[i + 1]; a2 += src[i + 2]; a3 += src[i + 3] }
            }
        }
    } else {
        for x in 0..<w {
            var a0: Float = 0, a1: Float = 0, a2: Float = 0, a3: Float = 0
            for k in -r...r {
                let sy = clampEdge ? max(0, min(h - 1, k)) : k
                if sy >= 0 && sy < h {
                    let i = (sy * w + x) * 4
                    a0 += src[i]; a1 += src[i + 1]; a2 += src[i + 2]; a3 += src[i + 3]
                }
            }
            for y in 0..<h {
                let o = (y * w + x) * 4
                dst[o] = a0 * inv; dst[o + 1] = a1 * inv; dst[o + 2] = a2 * inv; dst[o + 3] = a3 * inv
                let ry = clampEdge ? max(0, min(h - 1, y - r)) : (y - r)
                let ay = clampEdge ? max(0, min(h - 1, y + r + 1)) : (y + r + 1)
                if ry >= 0 && ry < h { let i = (ry * w + x) * 4; a0 -= src[i]; a1 -= src[i + 1]; a2 -= src[i + 2]; a3 -= src[i + 3] }
                if ay >= 0 && ay < h { let i = (ay * w + x) * 4; a0 += src[i]; a1 += src[i + 1]; a2 += src[i + 2]; a3 += src[i + 3] }
            }
        }
    }
}

func gaussianBlur(_ img: CGImage, radius: Double, clampEdge: Bool) -> CGImage {
    if radius < 0.3 { return img }
    let w = img.width, h = img.height
    let bytes = extractRGBA(img)
    let r = max(1, Int(round(radius * 0.95)))
    var a = [Float](repeating: 0, count: w * h * 4)
    var b = [Float](repeating: 0, count: w * h * 4)
    for i in 0..<bytes.count { a[i] = Float(bytes[i]) }
    for _ in 0..<3 {
        boxBlurPass(a, &b, w: w, h: h, r: r, horizontal: true, clampEdge: clampEdge)
        boxBlurPass(b, &a, w: w, h: h, r: r, horizontal: false, clampEdge: clampEdge)
    }
    var out = [UInt8](repeating: 0, count: bytes.count)
    for i in 0..<bytes.count { out[i] = UInt8(max(0, min(255, Int(a[i] + 0.5)))) }
    return cgImageFromRGBA(&out, width: w, height: h)
}

@inline(__always) func clamp01(_ v: Double) -> Double { return v < 0.0 ? 0.0 : (v > 1.0 ? 1.0 : v) }
@inline(__always) func smoothstep(_ e0: Double, _ e1: Double, _ x: Double) -> Double {
    let t = clamp01((x - e0) / (e1 - e0))
    return t * t * (3.0 - 2.0 * t)
}

// 8-Connected Component Speck Pruning
func pruneSpecks(_ img: CGImage) -> CGImage {
    let w = img.width, h = img.height
    var bytes = extractRGBA(img)
    var visited = [Bool](repeating: false, count: w * h)
    var q = [Int]()
    q.reserveCapacity(w * h / 2)

    // Find largest opaque seed near center
    var seedIdx = (h / 2) * w + (w / 2)
    if bytes[seedIdx * 4 + 3] < 20 {
        outer: for rad in stride(from: 8, to: min(w, h) / 2, by: 8) {
            for dy in [-rad, 0, rad] {
                for dx in [-rad, 0, rad] {
                    let sx = max(0, min(w - 1, w / 2 + dx))
                    let sy = max(0, min(h - 1, h / 2 + dy))
                    let idx = sy * w + sx
                    if bytes[idx * 4 + 3] >= 128 { seedIdx = idx; break outer }
                }
            }
        }
    }
    visited[seedIdx] = true
    q.append(seedIdx)
    var head = 0
    while head < q.count {
        let cur = q[head]; head += 1
        let cx = cur % w; let cy = cur / w
        for dy in -1...1 {
            let ny = cy + dy; if ny < 0 || ny >= h { continue }
            for dx in -1...1 {
                if dx == 0 && dy == 0 { continue }
                let nx = cx + dx; if nx < 0 || nx >= w { continue }
                let nIdx = ny * w + nx
                if !visited[nIdx] && bytes[nIdx * 4 + 3] >= 18 {
                    visited[nIdx] = true; q.append(nIdx)
                }
            }
        }
    }
    var keep = visited
    for y in 1..<(h - 1) {
        for x in 1..<(w - 1) {
            let i = y * w + x
            if !visited[i] && bytes[i * 4 + 3] > 0 {
                if visited[i - 1] || visited[i + 1] || visited[i - w] || visited[i + w] { keep[i] = true }
            }
        }
    }
    for i in 0..<(w * h) {
        if !keep[i] && bytes[i * 4 + 3] > 0 {
            bytes[i * 4] = 0; bytes[i * 4 + 1] = 0; bytes[i * 4 + 2] = 0; bytes[i * 4 + 3] = 0
        }
    }
    return cgImageFromRGBA(&bytes, width: w, height: h)
}

// ============================================================================
// Resolve Ring Crop Preset & Geometry
// ============================================================================
let W = 1600, H = 1600
let wf = CGFloat(W), hf = CGFloat(H)

let preset = cfg.ringCrop.preset ?? "moderate_crop"
let defaultCX: Double
let defaultCY: Double
let defaultR: Double
switch preset {
case "no_crop":
    defaultCX = 715; defaultCY = 920; defaultR = 535
case "heavy_crop":
    defaultCX = 800; defaultCY = 800; defaultR = 765
default: // "moderate_crop"
    defaultCX = 810; defaultCY = 795; defaultR = 685
}

let cx = CGFloat(cfg.ringCrop.circleCenterX ?? defaultCX)
let cy_top = CGFloat(cfg.ringCrop.circleCenterY ?? defaultCY)
let cy_cg = hf - cy_top
let R = CGFloat(cfg.ringCrop.circleRadius ?? defaultR)
let bgZoom = CGFloat(cfg.ringCrop.bgZoom ?? 1.12)
let bgOffsetX = CGFloat(cfg.ringCrop.bgOffsetX ?? 0)
let bgOffsetY = CGFloat(cfg.ringCrop.bgOffsetY ?? 0)

// Check backdrop coverage slack and warn if any gap would appear!
let bgDrawSize = (R * 2) * bgZoom
let topSlack = (bgDrawSize / 2 - R) - bgOffsetY
let botSlack = (bgDrawSize / 2 - R) + bgOffsetY
if topSlack < 0 || botSlack < 0 {
    fputs("WARNING: Backdrop does not fully cover the circle (topSlack=\(Int(topSlack)), bottomSlack=\(Int(botSlack))). Increase bgZoom or outpaint backdrop!\n", stderr)
}

let rawSubj = loadCGImage(resolvePath(cfg.assets.subjectCutout))
let subjCG = (cfg.subject.pruneFloatingSpecks ?? true) ? pruneSpecks(rawSubj) : rawSubj
let bgRawCG = loadCGImage(resolvePath(cfg.assets.background))
let bgDOF = gaussianBlur(bgRawCG, radius: cfg.lighting?.bgDofRadius ?? 2.2, clampEdge: true)

func renderBackdrop(source: CGImage, clipCircle: Bool) -> CGImage {
    let c = CGContext(data: nil, width: W, height: H, bitsPerComponent: 8, bytesPerRow: W * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    c.interpolationQuality = .high
    c.clear(CGRect(x: 0, y: 0, width: W, height: H))
    let circleRect = CGRect(x: cx - R, y: cy_cg - R, width: R * 2, height: R * 2)
    if clipCircle { c.addEllipse(in: circleRect); c.clip() }
    let bgRect = CGRect(x: cx - bgDrawSize / 2 + bgOffsetX, y: cy_cg - bgDrawSize / 2 - bgOffsetY, width: bgDrawSize, height: bgDrawSize)
    c.draw(source, in: bgRect)

    // Subtle inner rim vignette
    let vigColors = [
        CGColor(colorSpace: cs, components: [0.05, 0.04, 0.06, 0.0])!,
        CGColor(colorSpace: cs, components: [0.05, 0.04, 0.06, 0.0])!,
        CGColor(colorSpace: cs, components: [0.05, 0.04, 0.06, 0.22])!
    ] as CFArray
    c.drawRadialGradient(CGGradient(colorsSpace: cs, colors: vigColors, locations: [0.0, 0.80, 1.0])!, startCenter: CGPoint(x: cx, y: cy_cg), startRadius: 0, endCenter: CGPoint(x: cx, y: cy_cg), endRadius: R, options: [])
    return c.makeImage()!
}

let bgClippedCG = renderBackdrop(source: bgDOF, clipCircle: true)
let bgFullCG = renderBackdrop(source: bgDOF, clipCircle: false)
let bgWrapTightCG = gaussianBlur(bgFullCG, radius: 9.0, clampEdge: true)
let bgWrapWideCG = gaussianBlur(bgFullCG, radius: 28.0, clampEdge: true)

// Position subject preserving aspect ratio
let aspect = CGFloat(subjCG.width) / CGFloat(max(1, subjCG.height))
let drawH = CGFloat(cfg.subject.size)
let drawW = drawH * aspect
let drawX = CGFloat(cfg.subject.centerX) - drawW / 2
let drawTopY = CGFloat(cfg.subject.topY)
let drawRect = CGRect(x: drawX, y: hf - drawTopY - drawH, width: drawW, height: drawH)

let posCtx = CGContext(data: nil, width: W, height: H, bitsPerComponent: 8, bytesPerRow: W * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
posCtx.interpolationQuality = .high
posCtx.clear(CGRect(x: 0, y: 0, width: W, height: H))
posCtx.draw(subjCG, in: drawRect)
let subjPosCG = posCtx.makeImage()!

let blurTightCG = gaussianBlur(subjPosCG, radius: 4.5, clampEdge: false)
let blurMedCG = gaussianBlur(subjPosCG, radius: 14.0, clampEdge: false)

let subjBytes = extractRGBA(subjPosCG)
let tightBytes = extractRGBA(blurTightCG)
let medBytes = extractRGBA(blurMedCG)
let bgTightBytes = extractRGBA(bgWrapTightCG)
let bgWideBytes = extractRGBA(bgWrapWideCG)

// Style-aware Cinema Relighting & Multi-Radius VFX Light Wrap
let wrapStrength = cfg.lighting?.lightWrapStrength ?? 1.0
let envWarmth = cfg.lighting?.envWarmth ?? 0.5
let lightRad = (cfg.lighting?.lightDirectionDeg ?? 36.0) * .pi / 180.0
let lightDirX = sin(lightRad)
let lightDirY = -cos(lightRad)

let keyCfg = cfg.lighting?.subjectKeyLight
let keyEnabled = keyCfg?.enabled ?? true
let keyMode = keyCfg?.mode ?? (cfg.style == "realistic_photo" ? "natural_photo" : (cfg.style == "render_3d" ? "crisp_3d" : "anime_cool_fair"))
let keyRadius = keyCfg?.radius ?? 300.0
let keyStrength = keyCfg?.strength ?? 1.0
let keyCX = cfg.subject.centerX
let keyCY = cfg.subject.topY + cfg.subject.size * (keyCfg?.centerOffsetYRatio ?? 0.43)

let circCX = Double(cx), circCY = Double(cy_top), circR = Double(R)
let hardInsideRing = (cfg.subject.edgeTermination == "hard_inside_ring")

var relitBytes = [UInt8](repeating: 0, count: W * H * 4)

for y in 0..<H {
    let yd = Double(y)
    for x in 0..<W {
        let xd = Double(x)
        let idx = (y * W + x) * 4
        let rawA = Double(subjBytes[idx + 3]) / 255.0
        if rawA < 0.002 { continue }

        var r = clamp01(Double(subjBytes[idx + 0]) / 255.0 / rawA)
        var g = clamp01(Double(subjBytes[idx + 1]) / 255.0 / rawA)
        var b = clamp01(Double(subjBytes[idx + 2]) / 255.0 / rawA)

        let aTight = Double(tightBytes[idx + 3]) / 255.0
        let aMed = Double(medBytes[idx + 3]) / 255.0
        let distToCirc = hypot(xd - circCX, yd - circCY)
        let inChapel = 1.0 - smoothstep(circR - 24.0, circR + 28.0, distToCirc)

        var alpha = rawA
        if hardInsideRing {
            alpha *= (1.0 - smoothstep(circR - 2.0, circR + 1.0, distToCirc))
            if alpha < 0.002 { continue }
        }

        let lum = 0.299 * r + 0.587 * g + 0.114 * b

        // Dual-Zone Key Light Falloff
        let keyDist = hypot((xd - keyCX) / keyRadius, (yd - keyCY) / (keyRadius * 1.15))
        let softbox = keyEnabled ? (1.0 - smoothstep(0.25, 1.35, keyDist)) * keyStrength : 0.0

        // Scene Environmental Temperature Grading (stronger near outer edges, eased at focal subject)
        let envFactor = (1.0 - softbox * 0.80) * abs(envWarmth)
        if envWarmth >= 0 {
            r = clamp01(r + 0.036 * envFactor)
            g = clamp01(g + 0.010 * envFactor)
            b = clamp01(b - 0.052 * envFactor)
        } else {
            r = clamp01(r - 0.035 * envFactor)
            g = clamp01(g + 0.005 * envFactor)
            b = clamp01(b + 0.045 * envFactor)
        }

        // Style-Aware Focal Key Light
        if softbox > 0.005 {
            let skinLit = smoothstep(0.32, 0.84, lum)
            let fill = softbox * (0.45 + 0.55 * skinLit)
            switch keyMode {
            case "anime_cool_fair":
                r = clamp01(r + 0.012 * fill)
                g = clamp01(g + 0.020 * fill)
                b = clamp01(b + 0.040 * fill)
            case "natural_photo":
                r = clamp01(r + 0.015 * fill)
                g = clamp01(g + 0.016 * fill)
                b = clamp01(b + 0.018 * fill)
            default: // "crisp_3d"
                r = clamp01(r + 0.010 * fill)
                g = clamp01(g + 0.010 * fill)
                b = clamp01(b + 0.012 * fill)
            }
        }

        // Directional Normal-Based Rim Light & Multi-Radius VFX Light Wrap
        let xm = max(0, x - 2), xp = min(W - 1, x + 2)
        let ym = max(0, y - 2), yp = min(H - 1, y + 2)
        let gx = (Double(tightBytes[(y * W + xm) * 4 + 3]) - Double(tightBytes[(y * W + xp) * 4 + 3])) / 255.0
        let gy = (Double(tightBytes[(ym * W + x) * 4 + 3]) - Double(tightBytes[(yp * W + x) * 4 + 3])) / 255.0
        let gLen = hypot(gx, gy)
        let nx = gLen > 0.001 ? gx / gLen : 0.0
        let ny = gLen > 0.001 ? gy / gLen : 0.0
        let rimDir = clamp01(max(0.0, nx * lightDirX + ny * lightDirY) * 1.1 + max(0.0, abs(nx) * 0.5))

        let edgeTight = clamp01((1.0 - aTight) * 1.85)
        let edgeMed = clamp01((1.0 - aMed) * 1.65)

        if inChapel > 0.005 && wrapStrength > 0.01 {
            let bgRT = Double(bgTightBytes[idx + 0]) / 255.0
            let bgGT = Double(bgTightBytes[idx + 1]) / 255.0
            let bgBT = Double(bgTightBytes[idx + 2]) / 255.0
            let bgRW = Double(bgWideBytes[idx + 0]) / 255.0
            let bgGW = Double(bgWideBytes[idx + 1]) / 255.0
            let bgBW = Double(bgWideBytes[idx + 2]) / 255.0

            let matchW = clamp01(edgeTight * inChapel * 0.38 * wrapStrength)
            r = r * (1.0 - matchW) + (r * 0.45 + bgRT * 0.55) * matchW
            g = g * (1.0 - matchW) + (g * 0.45 + bgGT * 0.55) * matchW
            b = b * (1.0 - matchW) + (b * 0.45 + bgBT * 0.55) * matchW

            let wrapAmt = clamp01((edgeTight * 0.55 + edgeMed * 0.45) * inChapel * (0.28 + 0.25 * rimDir) * wrapStrength)
            let gR = clamp01(bgRT * 0.55 + bgRW * 0.45) * 1.12
            let gG = clamp01(bgGT * 0.55 + bgGW * 0.45) * 1.05
            let gB = clamp01(bgBT * 0.55 + bgBW * 0.45) * 0.95
            r = 1.0 - (1.0 - r) * (1.0 - gR * wrapAmt)
            g = 1.0 - (1.0 - g) * (1.0 - gG * wrapAmt)
            b = 1.0 - (1.0 - b) * (1.0 - gB * wrapAmt)
        }

        relitBytes[idx + 0] = UInt8(max(0, min(255, Int(round(clamp01(r) * alpha * 255.0)))))
        relitBytes[idx + 1] = UInt8(max(0, min(255, Int(round(clamp01(g) * alpha * 255.0)))))
        relitBytes[idx + 2] = UInt8(max(0, min(255, Int(round(clamp01(b) * alpha * 255.0)))))
        relitBytes[idx + 3] = UInt8(max(0, min(255, Int(round(clamp01(alpha) * 255.0)))))
    }
}

let relitCG = cgImageFromRGBA(&relitBytes, width: W, height: H)

// ============================================================================
// Composite Final 1600x1600 RGBA Transparent PNG
// ============================================================================
let ctx = CGContext(data: nil, width: W, height: H, bitsPerComponent: 8, bytesPerRow: W * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
ctx.interpolationQuality = .high
ctx.clear(CGRect(x: 0, y: 0, width: W, height: H))

let circleRect = CGRect(x: cx - R, y: cy_cg - R, width: R * 2, height: R * 2)
let ringRGB = cfg.ringStyle?.colorRGB ?? [0.98, 0.85, 0.56]
let rR = CGFloat(ringRGB[0]), rG = CGFloat(ringRGB[1]), rB = CGFloat(ringRGB[2])
let glowAlpha = CGFloat(cfg.ringStyle?.outerGlowAlpha ?? 0.34)

// Outer Ring Ambient Halo
if glowAlpha > 0.01 {
    ctx.saveGState()
    let glowColors = [
        CGColor(colorSpace: cs, components: [rR, rG, rB, glowAlpha])!,
        CGColor(colorSpace: cs, components: [rR, rG, rB, glowAlpha * 0.38])!,
        CGColor(colorSpace: cs, components: [rR, rG, rB, 0.0])!
    ] as CFArray
    ctx.drawRadialGradient(CGGradient(colorsSpace: cs, colors: glowColors, locations: [0.0, 0.5, 1.0])!, startCenter: CGPoint(x: cx, y: cy_cg), startRadius: R - 6, endCenter: CGPoint(x: cx, y: cy_cg), endRadius: R + 46, options: [])
    ctx.restoreGState()
}

// Backdrop Circle
ctx.draw(bgClippedCG, in: CGRect(x: 0, y: 0, width: W, height: H))

// Decorative Ring Border (behind subject so subject breaks cleanly over it!)
if cfg.ringStyle?.enabled ?? true {
    let lw = CGFloat(cfg.ringStyle?.lineWidth ?? 6.0)
    ctx.saveGState()
    ctx.setStrokeColor(CGColor(colorSpace: cs, components: [rR, rG, rB, 0.94])!)
    ctx.setLineWidth(lw); ctx.strokeEllipse(in: circleRect)
    ctx.setStrokeColor(CGColor(colorSpace: cs, components: [min(1, rR + 0.1), min(1, rG + 0.12), min(1, rB + 0.2), 0.85])!)
    ctx.setLineWidth(lw * 0.32); ctx.strokeEllipse(in: circleRect)
    let rIn = R - 12
    ctx.setStrokeColor(CGColor(colorSpace: cs, components: [rR, rG, rB, 0.46])!)
    ctx.setLineWidth(1.5); ctx.strokeEllipse(in: CGRect(x: cx - rIn, y: cy_cg - rIn, width: rIn * 2, height: rIn * 2))
    ctx.restoreGState()
}

// Inside-circle soft shadow behind subject
ctx.saveGState()
ctx.addEllipse(in: circleRect); ctx.clip()
ctx.setShadow(offset: CGSize(width: -4, height: -10), blur: 26, color: CGColor(colorSpace: cs, components: [0.12, 0.08, 0.06, 0.30])!)
ctx.draw(relitCG, in: CGRect(x: 0, y: 0, width: W, height: H))
ctx.restoreGState()

// Subject Pop-Out Layer
ctx.draw(relitCG, in: CGRect(x: 0, y: 0, width: W, height: H))

// Unified Atmospheric Sunbeam
let beamAlpha = CGFloat(cfg.lighting?.unifiedSunbeamAlpha ?? 0.14)
if beamAlpha > 0.005 {
    let maskCtx = CGContext(data: nil, width: W, height: H, bitsPerComponent: 8, bytesPerRow: W * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    maskCtx.clear(CGRect(x: 0, y: 0, width: W, height: H))
    maskCtx.setFillColor(red: 1, green: 1, blue: 1, alpha: 1)
    maskCtx.fillEllipse(in: circleRect)
    maskCtx.draw(relitCG, in: CGRect(x: 0, y: 0, width: W, height: H))
    ctx.saveGState()
    ctx.clip(to: CGRect(x: 0, y: 0, width: W, height: H), mask: maskCtx.makeImage()!)
    ctx.setBlendMode(.screen)
    let rayColors = [
        CGColor(colorSpace: cs, components: [rR, rG, rB, 0.0])!,
        CGColor(colorSpace: cs, components: [1.0, 0.96, 0.84, beamAlpha])!,
        CGColor(colorSpace: cs, components: [rR, rG, rB, 0.0])!
    ] as CFArray
    ctx.drawLinearGradient(CGGradient(colorsSpace: cs, colors: rayColors, locations: [0.0, 0.5, 1.0])!, start: CGPoint(x: 560, y: hf - 240), end: CGPoint(x: 1280, y: hf - 900), options: [])
    ctx.restoreGState()
}

// Restrained Multi-Depth Atmosphere Particles (if enabled)
let pType = cfg.atmosphere?.particleType ?? "none"
let pCount = min(12, max(0, cfg.atmosphere?.count ?? 8))
if pType != "none" && pCount > 0 {
    let anchors: [(CGFloat, CGFloat, CGFloat)] = [
        (1240, 560, 14), (210, 720, 13), (1285, 920, 16), (1120, 1450, 11),
        (185, 960, 15), (1180, 440, 10), (340, 540, 9), (1270, 1180, 12),
        (290, 1280, 10), (960, 1500, 11), (1050, 390, 9), (260, 610, 10)
    ]
    for i in 0..<min(pCount, anchors.count) {
        let (px, py, pr) = anchors[i]
        let y = hf - py
        ctx.saveGState()
        let c: CFArray
        switch pType {
        case "sakura":
            c = [CGColor(colorSpace: cs, components: [1.0, 0.90, 0.94, 0.85])!, CGColor(colorSpace: cs, components: [0.98, 0.74, 0.84, 0.50])!, CGColor(colorSpace: cs, components: [0.98, 0.74, 0.84, 0.0])!] as CFArray
        case "fireflies":
            c = [CGColor(colorSpace: cs, components: [1.0, 0.99, 0.78, 0.90])!, CGColor(colorSpace: cs, components: [0.85, 0.98, 0.45, 0.45])!, CGColor(colorSpace: cs, components: [0.70, 0.95, 0.35, 0.0])!] as CFArray
        case "snow", "stardust":
            c = [CGColor(colorSpace: cs, components: [1.0, 1.0, 1.0, 0.88])!, CGColor(colorSpace: cs, components: [0.88, 0.94, 1.0, 0.38])!, CGColor(colorSpace: cs, components: [0.85, 0.92, 1.0, 0.0])!] as CFArray
        default: // "rose_petals"
            c = [CGColor(colorSpace: cs, components: [1.0, 0.97, 0.95, 0.86])!, CGColor(colorSpace: cs, components: [0.98, 0.86, 0.88, 0.50])!, CGColor(colorSpace: cs, components: [0.95, 0.80, 0.84, 0.0])!] as CFArray
        }
        ctx.drawRadialGradient(CGGradient(colorsSpace: cs, colors: c, locations: [0.0, 0.45, 1.0])!, startCenter: CGPoint(x: px, y: y), startRadius: 0, endCenter: CGPoint(x: px, y: y), endRadius: pr, options: [])
        ctx.restoreGState()
    }
}

// Clip strictly to outer 1600px Firefly ambient ring
let rawFinal = ctx.makeImage()!
let maskedCtx = CGContext(data: nil, width: W, height: H, bitsPerComponent: 8, bytesPerRow: W * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
maskedCtx.clear(CGRect(x: 0, y: 0, width: W, height: H))
maskedCtx.addEllipse(in: CGRect(x: 0, y: 0, width: W, height: H))
maskedCtx.clip()
maskedCtx.draw(rawFinal, in: CGRect(x: 0, y: 0, width: W, height: H))

let finalImg = maskedCtx.makeImage()!
let outDir = resolvePath(cfg.assets.outputDir)
let finalURL = outDir.appendingPathComponent(cfg.assets.outputName)
savePNG(finalImg, to: finalURL)

// Automated Spec Assertions
let hasAlpha = (finalImg.alphaInfo == .premultipliedLast || finalImg.alphaInfo == .last || finalImg.alphaInfo == .premultipliedFirst || finalImg.alphaInfo == .first)
assert(finalImg.width == 1600 && finalImg.height == 1600, "Output must be 1600x1600!")
assert(hasAlpha, "Output must preserve alpha transparency!")

// ============================================================================
// Verification Outputs: Red-Zone Check + Spec Diagram + 3-Theme Car Mockups
// ============================================================================
let rzCtx = CGContext(data: nil, width: W, height: H, bitsPerComponent: 8, bytesPerRow: W * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
for ty in 0..<(H / 32) {
    for tx in 0..<(W / 32) {
        let l = (tx + ty) % 2 == 0
        rzCtx.setFillColor(red: l ? 0.94 : 0.84, green: l ? 0.94 : 0.84, blue: l ? 0.94 : 0.84, alpha: 1.0)
        rzCtx.fill(CGRect(x: tx * 32, y: ty * 32, width: 32, height: 32))
    }
}
rzCtx.saveGState()
rzCtx.addEllipse(in: CGRect(x: 0, y: 0, width: W, height: H)); rzCtx.clip()
rzCtx.setFillColor(red: 0.94, green: 0.42, blue: 0.42, alpha: 0.46)
rzCtx.fill(CGRect(x: 0, y: 0, width: 1380, height: 1600 - 258))
rzCtx.restoreGState()
rzCtx.draw(finalImg, in: CGRect(x: 0, y: 0, width: W, height: H))
rzCtx.setStrokeColor(red: 0.90, green: 0.12, blue: 0.18, alpha: 0.88)
rzCtx.setLineWidth(3.0); rzCtx.setLineDash(phase: 0, lengths: [14, 10])
rzCtx.move(to: CGPoint(x: 0, y: 1600 - 258)); rzCtx.addLine(to: CGPoint(x: 1600, y: 1600 - 258))
rzCtx.move(to: CGPoint(x: 1380, y: 0)); rzCtx.addLine(to: CGPoint(x: 1380, y: 1600))
rzCtx.strokePath()
savePNG(rzCtx.makeImage()!, to: outDir.appendingPathComponent("check_red_zone.png"))

// Reference-style Spec Diagram (2560x1600 bezel + translucent overhang)
let padL: CGFloat = 180, padR: CGFloat = 340, padT: CGFloat = 340, padB: CGFloat = 180
let dw = Int(padL + 2560 + padR), dh = Int(padT + 1600 + padB)
let sc: CGFloat = 0.5
let dCtx = CGContext(data: nil, width: Int(CGFloat(dw) * sc), height: Int(CGFloat(dh) * sc), bitsPerComponent: 8, bytesPerRow: Int(CGFloat(dw) * sc) * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
dCtx.interpolationQuality = .high; dCtx.scaleBy(x: sc, y: sc)
dCtx.setFillColor(red: 0.945, green: 0.949, blue: 0.957, alpha: 1.0)
dCtx.fill(CGRect(x: 0, y: 0, width: dw, height: dh))
let screenRect = CGRect(x: padL, y: padB, width: 2560, height: 1600)
let screenPath = CGPath(roundedRect: screenRect, cornerWidth: 34, cornerHeight: 34, transform: nil)
let ringRect = CGRect(x: padL + 1180, y: padB + 258, width: 1600, height: 1600)
dCtx.saveGState(); dCtx.setFillColor(red: 1, green: 1, blue: 1, alpha: 1); dCtx.addPath(screenPath); dCtx.fillPath(); dCtx.restoreGState()
dCtx.saveGState(); dCtx.setAlpha(0.32); dCtx.draw(finalImg, in: ringRect); dCtx.restoreGState()
dCtx.saveGState(); dCtx.setStrokeColor(red: 0.56, green: 0.52, blue: 0.88, alpha: 0.55); dCtx.setLineWidth(4); dCtx.setLineDash(phase: 0, lengths: [16, 12]); dCtx.strokeEllipse(in: ringRect); dCtx.restoreGState()
dCtx.saveGState(); dCtx.addPath(screenPath); dCtx.clip()
dCtx.setFillColor(red: 0.96, green: 0.96, blue: 0.95, alpha: 1); dCtx.fill(screenRect)
dCtx.draw(finalImg, in: ringRect)
dCtx.restoreGState()
dCtx.setStrokeColor(red: 0.16, green: 0.18, blue: 0.28, alpha: 0.35); dCtx.setLineWidth(4); dCtx.addPath(screenPath); dCtx.strokePath()
savePNG(dCtx.makeImage()!, to: outDir.appendingPathComponent("demo_spec_diagram.png"))

// 3-Theme Car Mockups (Dark / Mint Green / Light)
for (name, bg, isDark) in [
    ("preview_dark.png",  (0.09, 0.08, 0.13), true),
    ("preview_mint.png",  (0.87, 0.93, 0.86), false),
    ("preview_light.png", (0.96, 0.94, 0.93), false)
] {
    let mCtx = CGContext(data: nil, width: 2560, height: 1600, bitsPerComponent: 8, bytesPerRow: 2560 * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    mCtx.interpolationQuality = .high
    mCtx.setFillColor(red: bg.0, green: bg.1, blue: bg.2, alpha: 1.0)
    mCtx.fill(CGRect(x: 0, y: 0, width: 2560, height: 1600))
    mCtx.saveGState()
    let rr = CGRect(x: 1180, y: 258, width: 1600, height: 1600)
    mCtx.addEllipse(in: rr); mCtx.clip()
    mCtx.draw(finalImg, in: rr)
    mCtx.restoreGState()
    mCtx.setFillColor(red: 1, green: 1, blue: 1, alpha: isDark ? 0.055 : 0.52)
    mCtx.addPath(CGPath(roundedRect: CGRect(x: 96, y: 310, width: 780, height: 1080), cornerWidth: 42, cornerHeight: 42, transform: nil))
    mCtx.fillPath()
    mCtx.addPath(CGPath(roundedRect: CGRect(x: 420, y: 46, width: 1720, height: 116), cornerWidth: 58, cornerHeight: 58, transform: nil))
    mCtx.fillPath()
    savePNG(mCtx.makeImage()!, to: outDir.appendingPathComponent(name))
}

let attrs = try! FileManager.default.attributesOfItem(atPath: finalURL.path)
print("VERIFY OK: \(finalURL.path) (\(finalImg.width)x\(finalImg.height), RGBA, \((attrs[.size] as? Int ?? 0) / 1024)KB)")
