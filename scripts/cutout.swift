import Foundation
import Vision
import CoreImage
import CoreGraphics
import ImageIO
import UniformTypeIdentifiers

// ============================================================================
// Universal macOS Vision Foreground Cutout CLI (Zero External Dependencies)
// Usage: cutout <input_image> <output_rgba_png> <output_mask_png> [--fill-holes]
// ============================================================================

guard CommandLine.arguments.count >= 4 else {
    fputs("Usage: cutout <input_image> <output_rgba_png> <output_mask_png> [--fill-holes]\n", stderr)
    exit(1)
}

let inputURL = URL(fileURLWithPath: CommandLine.arguments[1])
let outputURL = URL(fileURLWithPath: CommandLine.arguments[2])
let maskURL = URL(fileURLWithPath: CommandLine.arguments[3])
let fillHoles = CommandLine.arguments.contains("--fill-holes")

guard let ciImage = CIImage(contentsOf: inputURL) else {
    fputs("Failed to load input image: \(inputURL.path)\n", stderr)
    exit(1)
}

let handler = VNImageRequestHandler(ciImage: ciImage, options: [:])
let request = VNGenerateForegroundInstanceMaskRequest()

do {
    try handler.perform([request])
} catch {
    fputs("Vision request failed: \(error)\n", stderr)
    exit(1)
}

guard let result = request.results?.first else {
    fputs("No foreground instances detected.\n", stderr)
    exit(1)
}

func savePNG(_ image: CGImage, to url: URL) {
    guard let dest = CGImageDestinationCreateWithURL(url as CFURL, UTType.png.identifier as CFString, 1, nil) else {
        fputs("Failed to create PNG destination: \(url.path)\n", stderr)
        exit(1)
    }
    CGImageDestinationAddImage(dest, image, nil)
    guard CGImageDestinationFinalize(dest) else {
        fputs("Failed to write PNG: \(url.path)\n", stderr)
        exit(1)
    }
}

do {
    let maskPixelBuffer = try result.generateScaledMaskForImage(forInstances: result.allInstances, from: handler)
    let maskCI = CIImage(cvPixelBuffer: maskPixelBuffer)
    let cs = CGColorSpace(name: CGColorSpace.sRGB)!
    let ciCtx = CIContext(options: [.workingColorSpace: cs, .outputColorSpace: cs])

    guard let rawCG = ciCtx.createCGImage(ciImage, from: ciImage.extent),
          let maskCG = ciCtx.createCGImage(maskCI, from: maskCI.extent) else {
        fputs("Failed to render CGImages.\n", stderr)
        exit(1)
    }

    let w = rawCG.width
    let h = rawCG.height
    var rawBytes = [UInt8](repeating: 0, count: w * h * 4)
    let rawCtx = CGContext(data: &rawBytes, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    rawCtx.draw(rawCG, in: CGRect(x: 0, y: 0, width: w, height: h))

    var maskBytes = [UInt8](repeating: 0, count: w * h * 4)
    let maskCtx = CGContext(data: &maskBytes, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    maskCtx.draw(maskCG, in: CGRect(x: 0, y: 0, width: w, height: h))

    var finalAlpha = [UInt8](repeating: 0, count: w * h)
    if fillHoles {
        // Exterior border BFS to identify true background and repair false interior holes
        var isExt = [Bool](repeating: false, count: w * h)
        var q = [Int]()
        q.reserveCapacity(w * h / 4)
        func push(_ x: Int, _ y: Int) {
            let idx = y * w + x
            if !isExt[idx] && maskBytes[idx * 4] < 128 {
                isExt[idx] = true
                q.append(idx)
            }
        }
        for x in 0..<w { push(x, 0); push(x, h - 1) }
        for y in 0..<h { push(0, y); push(w - 1, y) }
        var head = 0
        while head < q.count {
            let cur = q[head]; head += 1
            let cx = cur % w; let cy = cur / w
            if cx > 0 { push(cx - 1, cy) }
            if cx + 1 < w { push(cx + 1, cy) }
            if cy > 0 { push(cx, cy - 1) }
            if cy + 1 < h { push(cx, cy + 1) }
        }
        for y in 0..<h {
            for x in 0..<w {
                let idx = y * w + x
                if isExt[idx] {
                    finalAlpha[idx] = 0
                } else {
                    var nearExt = false
                    for dy in -2...2 where y + dy >= 0 && y + dy < h {
                        for dx in -2...2 where x + dx >= 0 && x + dx < w {
                            if isExt[(y + dy) * w + (x + dx)] { nearExt = true; break }
                        }
                        if nearExt { break }
                    }
                    finalAlpha[idx] = nearExt ? maskBytes[idx * 4] : 255
                }
            }
        }
    } else {
        for i in 0..<(w * h) { finalAlpha[i] = maskBytes[i * 4] }
    }

    var outBytes = [UInt8](repeating: 0, count: w * h * 4)
    for i in 0..<(w * h) {
        let a = finalAlpha[i]
        let af = Double(a) / 255.0
        outBytes[i * 4 + 0] = UInt8(min(255, max(0, Int(round(Double(rawBytes[i * 4 + 0]) * af)))))
        outBytes[i * 4 + 1] = UInt8(min(255, max(0, Int(round(Double(rawBytes[i * 4 + 1]) * af)))))
        outBytes[i * 4 + 2] = UInt8(min(255, max(0, Int(round(Double(rawBytes[i * 4 + 2]) * af)))))
        outBytes[i * 4 + 3] = a
    }

    let outCtx = CGContext(data: &outBytes, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    savePNG(outCtx.makeImage()!, to: outputURL)
    savePNG(maskCG, to: maskURL)
    print("SUCCESS: Cutout saved to \(outputURL.path) (\(w)x\(h), fillHoles=\(fillHoles))")
    print("SUCCESS: Mask saved to \(maskURL.path)")
} catch {
    fputs("Failed to generate cutout: \(error)\n", stderr)
    exit(1)
}
