// Encode consecutive native Unity PNGs on macOS. No resampling, interpolation or grading.
import AVFoundation
import Foundation
import ImageIO

func fail(_ message: String) -> Never {
    FileHandle.standardError.write(Data(("drywake-film: " + message + "\n").utf8))
    exit(1)
}

// Preserve exact frame times for sampled footage (e.g. 25 / 2 or 15000 / 1001 fps).
func framePeriod(_ rate: String) -> CMTime? {
    let terms = rate.split(separator: "/", omittingEmptySubsequences: false)
    if terms.count == 2, let n = Int32(terms[0]), let d = Int32(terms[1]), n > 0, d > 0 {
        return CMTime(value: Int64(d), timescale: n)
    }
    let decimal = rate.split(separator: ".", omittingEmptySubsequences: false)
    guard decimal.count <= 2, let n = Int32(decimal.joined()), n > 0 else { return nil }
    let places = decimal.count == 2 ? decimal[1].count : 0
    guard places <= 6 else { return nil }
    return CMTime(value: Int64(pow(10.0, Double(places))), timescale: n)
}

let args = CommandLine.arguments
guard (3...4).contains(args.count), !args[2].isEmpty, !args[2].contains("/") else {
    fail("Use swift tools/drywake-film.swift <directory> <prefix> [fps] with e.g. 30, 12.5 or 15000/1001.")
}
let directory = URL(fileURLWithPath: args[1])
let prefix = args[2]
let timing = directory.appendingPathComponent(prefix + ".fps")
let recorded = try? String(contentsOf: timing, encoding: .utf8).trimmingCharacters(in: .whitespacesAndNewlines)
guard let step = framePeriod(args.count == 4 ? args[3] : recorded ?? "30") else {
    fail("Invalid frame rate.")
}
if let recorded, framePeriod(recorded) != step {
    fail("Playback rate differs from the recorded capture rate.")
}
let output = directory.appendingPathComponent(prefix + ".mp4")
let fs = FileManager.default
guard !fs.fileExists(atPath: output.path) else { fail("Refusing to replace " + output.path) }

guard let entries = try? fs.contentsOfDirectory(at: directory, includingPropertiesForKeys: nil) else {
    fail("Cannot read " + directory.path)
}
let files = entries
    .filter { $0.pathExtension == "png" && $0.lastPathComponent.hasPrefix(prefix) }
    .sorted { $0.lastPathComponent.compare($1.lastPathComponent, options: .numeric) == .orderedAscending }
var previous: Int?
for file in files {
    let suffix = file.deletingPathExtension().lastPathComponent.dropFirst(prefix.count)
    guard let number = Int(suffix), number >= 0, previous == nil || previous == number - 1 else {
        fail("Expected consecutive numbered frames at " + file.lastPathComponent)
    }
    previous = number
}
guard let first = files.first,
      let source = CGImageSourceCreateWithURL(first as CFURL, nil),
      let metadata = CGImageSourceCopyPropertiesAtIndex(source, 0, nil) as? [CFString: Any],
      let width = metadata[kCGImagePropertyPixelWidth] as? Int,
      let height = metadata[kCGImagePropertyPixelHeight] as? Int else {
    fail("Missing or unreadable first capture")
}

// Each job owns one destination until the serial writer takes it. Waiting in capture
// order bounds decoded memory even if an early PNG is slow or the encoder stalls.
final class Frame {
    private let ready = DispatchGroup()
    private var pixel: CVPixelBuffer?

    init(_ file: URL, pool: CVPixelBufferPool, width: Int, height: Int) {
        DispatchQueue.global(qos: .userInitiated).async(group: ready) {
            self.pixel = autoreleasepool {
                // ImageIO may report complete after drawing a truncated PNG. Require its IEND chunk.
                guard let data = try? Data(contentsOf: file, options: .mappedIfSafe),
                      data.suffix(12).elementsEqual([0,0,0,0, 73,69,78,68, 174,66,96,130]),
                      let source = CGImageSourceCreateWithData(data as CFData, nil),
                      let image = CGImageSourceCreateImageAtIndex(source, 0, nil),
                      image.width == width, image.height == height else { return nil }
                var buffer: CVPixelBuffer?
                guard CVPixelBufferPoolCreatePixelBuffer(nil, pool, &buffer) == kCVReturnSuccess,
                      let pixel = buffer, CVPixelBufferLockBaseAddress(pixel, []) == kCVReturnSuccess else { return nil }
                defer { CVPixelBufferUnlockBaseAddress(pixel, []) }
                guard let context = CGContext(data: CVPixelBufferGetBaseAddress(pixel), width: width, height: height,
                    bitsPerComponent: 8, bytesPerRow: CVPixelBufferGetBytesPerRow(pixel),
                    space: CGColorSpaceCreateDeviceRGB(),
                    bitmapInfo: CGImageAlphaInfo.premultipliedFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue)
                    else { return nil }
                context.draw(image, in: CGRect(x: 0, y: 0, width: width, height: height))
                return CGImageSourceGetStatusAtIndex(source, 0) == .statusComplete ? pixel : nil
            }
        }
    }

    func take() -> CVPixelBuffer? {
        ready.wait()
        return pixel
    }
}

// The review builder reuses existing movies. Publish only a finished file.
let pending = directory.appendingPathComponent(".film-" + UUID().uuidString + ".mp4")
let writer = try AVAssetWriter(outputURL: pending, fileType: .mp4)
let input = AVAssetWriterInput(mediaType: .video, outputSettings: [
    AVVideoCodecKey: AVVideoCodecType.h264, AVVideoWidthKey: width, AVVideoHeightKey: height,
    AVVideoCompressionPropertiesKey: [AVVideoAverageBitRateKey: 10500000]])
// The default 600 Hz movie clock rounds some fractional rates.
if 600 % step.timescale != 0 {
    writer.movieTimeScale = step.timescale
    input.mediaTimeScale = step.timescale
}
let adaptor = AVAssetWriterInputPixelBufferAdaptor(assetWriterInput: input, sourcePixelBufferAttributes: [
    kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32BGRA,
    kCVPixelBufferWidthKey as String: width, kCVPixelBufferHeightKey as String: height])
writer.add(input)
func abortMovie(_ message: String) -> Never {
    if writer.status == .writing { writer.cancelWriting() }
    try? fs.removeItem(at: pending)
    fail(message)
}
guard writer.startWriting() else { abortMovie(writer.error?.localizedDescription ?? "Cannot start encoder") }
writer.startSession(atSourceTime: .zero)
guard let pool = adaptor.pixelBufferPool else { abortMovie("No encoder buffer pool") }

let done = DispatchSemaphore(value: 0)
let depth = min(4, files.count)
var frames = files.prefix(depth).map { Frame($0, pool: pool, width: width, height: height) }
var index = 0
input.requestMediaDataWhenReady(on: DispatchQueue(label: "Drywake.frames")) {
    while index < files.count && input.isReadyForMoreMediaData {
        let slot = index % depth
        guard let pixel = frames[slot].take() else {
            abortMovie("Unreadable frame, changed dimensions or allocation failure at " + files[index].lastPathComponent)
        }
        guard adaptor.append(pixel, withPresentationTime: CMTimeMultiply(step, multiplier: Int32(index))) else {
            abortMovie(writer.error?.localizedDescription ?? "Frame dropped")
        }
        if index + depth < files.count {
            frames[slot] = Frame(files[index + depth], pool: pool, width: width, height: height)
        }
        index += 1
        if index == files.count {
            writer.endSession(atSourceTime: CMTimeMultiply(step, multiplier: Int32(index)))
            input.markAsFinished()
            writer.finishWriting { done.signal() }
            return
        }
    }
}
guard done.wait(timeout: .now() + 120) == .success, writer.status == .completed else {
    abortMovie(writer.error?.localizedDescription ?? "Movie failed or timed out")
}
do { try fs.moveItem(at: pending, to: output) }
catch { abortMovie(error.localizedDescription) }
print(output.path, files.count)
