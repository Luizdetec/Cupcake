import AppKit
let path = CommandLine.arguments[1]
let file = URL(fileURLWithPath:path)
let img = NSImage(contentsOf:file)!
let size = img.size
let pixels = NSBitmapImageRep(bitmapDataPlanes:nil, pixelsWide:Int(size.width), pixelsHigh:Int(size.height), bitsPerSample:8, samplesPerPixel:4, hasAlpha:true, isPlanar:false, colorSpaceName:.deviceRGB, bytesPerRow:0, bitsPerPixel:0)!
let ctx = NSGraphicsContext(bitmapImageRep:pixels)!
NSGraphicsContext.current = ctx
ctx.imageInterpolation = .high
img.draw(at:NSPoint.zero, from:.zero, operation:.copy, fraction:1)
try pixels.representation(using:.png, properties:[:])!.write(to:file.deletingPathExtension().appendingPathExtension("png"))
