// Encode consecutive native Unity PNG captures on macOS. No interpolation or grading.
import AVFoundation
import AppKit
import Foundation

let args = CommandLine.arguments
let directory = URL(fileURLWithPath: args[1])
let prefix = args[2]
let files = try FileManager.default.contentsOfDirectory(at: directory, includingPropertiesForKeys: nil)
    .filter { $0.pathExtension == "png" && $0.lastPathComponent.hasPrefix(prefix) }
    .sorted { $0.lastPathComponent < $1.lastPathComponent }
guard let first = files.first, let inputFrame = NSBitmapImageRep(data:try Data(contentsOf:first)) else { fatalError("Missing capture") }
let width = inputFrame.pixelsWide
let height = inputFrame.pixelsHigh
let output = directory.appendingPathComponent(prefix + ".mp4")
let writer = try AVAssetWriter(outputURL: output, fileType: .mp4)
let input = AVAssetWriterInput(mediaType: .video, outputSettings: [
    AVVideoCodecKey: AVVideoCodecType.h264, AVVideoWidthKey: width, AVVideoHeightKey: height,
    AVVideoCompressionPropertiesKey: [AVVideoAverageBitRateKey: 10500000]])
let pool = AVAssetWriterInputPixelBufferAdaptor(assetWriterInput: input, sourcePixelBufferAttributes: [
    kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32BGRA,
    kCVPixelBufferWidthKey as String: width, kCVPixelBufferHeightKey as String: height])
writer.add(input)
guard writer.startWriting() else { fatalError(writer.error!.localizedDescription) }
writer.startSession(atSourceTime: .zero)
let queue = DispatchQueue(label:"Drywake.frames")
let done = DispatchSemaphore(value: 0)
var index = 0
input.requestMediaDataWhenReady(on: queue) {
    while input.isReadyForMoreMediaData {
        if index >= files.count {
            input.markAsFinished()
            writer.finishWriting { done.signal() }
            return
        }
        autoreleasepool {
            guard let picture = NSBitmapImageRep(data:try! Data(contentsOf:files[index]))?.cgImage else { fatalError("Unreadable frame") }
            var frame: CVPixelBuffer?
            CVPixelBufferPoolCreatePixelBuffer(nil,pool.pixelBufferPool!,&frame)
            guard let pixel = frame else { fatalError("Allocation failure") }
            CVPixelBufferLockBaseAddress(pixel,[])
            let context = CGContext(data: CVPixelBufferGetBaseAddress(pixel),width: width,height: height,bitsPerComponent:8,
                bytesPerRow:CVPixelBufferGetBytesPerRow(pixel),space:CGColorSpaceCreateDeviceRGB(),
                bitmapInfo:CGImageAlphaInfo.premultipliedFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue)!
            context.draw(picture,in:CGRect(x:0,y:0,width:width,height:height))
            CVPixelBufferUnlockBaseAddress(pixel,[])
            guard pool.append(pixel,withPresentationTime: CMTime(value:Int64(index),timescale:30)) else {
                fatalError(writer.error?.localizedDescription ?? "Frame dropped")
            }
            index += 1
        }
    }
}
guard done.wait(timeout:.now()+120) == .success && writer.status == .completed else { fatalError("Movie failed") }
print(output.path,files.count)
