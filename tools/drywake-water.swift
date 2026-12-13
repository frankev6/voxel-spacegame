// Join a private lake film with its synchronous water synth. macOS 15+.
import AVFoundation
import Foundation

let args = CommandLine.arguments
guard args.count == 3 else { fatalError("Use swift tools/drywake-water.swift <full film directory> <output.mp4>") }
let folder = URL(fileURLWithPath: args[1])
let target = URL(fileURLWithPath: args[2])
guard !FileManager.default.fileExists(atPath: target.path) else { fatalError("Use a new output file") }
let movie = AVURLAsset(url: folder.appendingPathComponent("lake.mp4"))
let stem = AVURLAsset(url: folder.appendingPathComponent("water.wav"))
let composition = AVMutableComposition()
let duration = try await movie.load(.duration)
let length = try await stem.load(.duration)
guard duration.seconds > 0, abs(duration.seconds - length.seconds) < 0.001 else {
    fatalError("Water track and film have different lengths")
}
for (asset, type) in [(movie, AVMediaType.video), (stem, AVMediaType.audio)] {
    guard let track = try await asset.loadTracks(withMediaType: type).first,
          let dest = composition.addMutableTrack(withMediaType: type,
              preferredTrackID: kCMPersistentTrackID_Invalid) else { fatalError("Missing source track") }
    try dest.insertTimeRange(CMTimeRange(start: .zero, duration: duration), of: track, at: .zero)
}

guard let export = AVAssetExportSession(asset: composition, presetName: AVAssetExportPresetHighestQuality) else {
    fatalError("Unable to create export session")
}
try await export.export(to: target, as: .mp4)
let result = AVURLAsset(url: target)
for type in [AVMediaType.video, AVMediaType.audio] {
    guard let track = try await result.loadTracks(withMediaType: type).first else { fatalError("Missing exported track") }
    let span = try await track.load(.timeRange)
    guard abs(span.start.seconds) < 0.01, abs(span.duration.seconds - duration.seconds) < 0.03 else {
        fatalError("Exported track out of sync")
    }
    print(type.rawValue, span.duration.seconds, "s")
}
print("Saved", target.path)
