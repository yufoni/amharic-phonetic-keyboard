#!/usr/bin/env swift
import Cocoa

guard CommandLine.arguments.count >= 2 else {
    fputs("Usage: generate_icon.swift <output_iconset_dir>\n", stderr)
    exit(1)
}

let iconsetURL = URL(fileURLWithPath: CommandLine.arguments[1], isDirectory: true)
try FileManager.default.createDirectory(at: iconsetURL, withIntermediateDirectories: true)

let specs: [(filename: String, pixels: Int)] = [
    ("icon_16x16.png", 16),
    ("icon_16x16@2x.png", 32),
    ("icon_32x32.png", 32),
    ("icon_32x32@2x.png", 64),
    ("icon_128x128.png", 128),
    ("icon_128x128@2x.png", 256),
    ("icon_256x256.png", 256),
    ("icon_256x256@2x.png", 512),
    ("icon_512x512.png", 512),
    ("icon_512x512@2x.png", 1024)
]

for spec in specs {
    let px = spec.pixels
    guard let rep = NSBitmapImageRep(
        bitmapDataPlanes: nil,
        pixelsWide: px,
        pixelsHigh: px,
        bitsPerSample: 8,
        samplesPerPixel: 4,
        hasAlpha: true,
        isPlanar: false,
        colorSpaceName: .deviceRGB,
        bytesPerRow: 0,
        bitsPerPixel: 0
    ) else {
        fatalError("Failed to create bitmap rep for \(px)px")
    }

    NSGraphicsContext.saveGraphicsState()
    guard let ctx = NSGraphicsContext(bitmapImageRep: rep) else {
        fatalError("Failed to create graphics context")
    }
    NSGraphicsContext.current = ctx

    let rect = NSRect(x: 0, y: 0, width: CGFloat(px), height: CGFloat(px))
    let pad = max(1.0, CGFloat(px) * 0.08)
    let badgeRect = rect.insetBy(dx: pad, dy: pad)
    let radius = max(3.0, badgeRect.width * 0.22)

    let path = NSBezierPath(roundedRect: badgeRect, xRadius: radius, yRadius: radius)
    let gradient = NSGradient(
        starting: NSColor(calibratedRed: 0.145, green: 0.388, blue: 0.922, alpha: 1.0),
        ending: NSColor(calibratedRed: 0.114, green: 0.306, blue: 0.847, alpha: 1.0)
    )
    gradient?.draw(in: path, angle: -45)

    let borderColor = NSColor(calibratedRed: 0.576, green: 0.773, blue: 0.992, alpha: 0.85)
    borderColor.setStroke()
    path.lineWidth = max(1.0, CGFloat(px) * 0.025)
    path.stroke()

    let fontSize = CGFloat(px) * 0.52
    let font = NSFont(name: "Kefa", size: fontSize) ?? NSFont.systemFont(ofSize: fontSize, weight: .bold)
    let attrs: [NSAttributedString.Key: Any] = [
        .font: font,
        .foregroundColor: NSColor.white
    ]
    let glyph = NSAttributedString(string: "አ", attributes: attrs)
    let textSize = glyph.size()
    let textRect = NSRect(
        x: (rect.width - textSize.width) / 2.0,
        y: (rect.height - textSize.height) / 2.0 - CGFloat(px) * 0.015,
        width: textSize.width,
        height: textSize.height
    )
    glyph.draw(in: textRect)

    NSGraphicsContext.restoreGraphicsState()

    guard let pngData = rep.representation(using: .png, properties: [:]) else {
        fatalError("Failed to encode PNG for \(spec.filename)")
    }
    try pngData.write(to: iconsetURL.appendingPathComponent(spec.filename))
}

print("Generated iconset at \(iconsetURL.path)")
