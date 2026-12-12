import AppKit
import WebKit

// A local window for the offline build. No server, analytics or persistent browser state.
@MainActor
final class LocalDrive: NSObject, NSApplicationDelegate, WKNavigationDelegate {
    private var window: NSWindow!
    private var web: WKWebView!
    private let verify = CommandLine.arguments.contains("--verify")

    func applicationDidFinishLaunching(_ notification: Notification) {
        guard let path = Bundle.main.url(forResource: "index", withExtension: "html") else {
            fatalError("Missing bundled Saltwind build")
        }
        let rect = NSRect(x: 0, y: 0, width: 1250, height: 735)
        let config = WKWebViewConfiguration()
        config.websiteDataStore = .nonPersistent()
        web = WKWebView(frame: rect, configuration: config)
        web.navigationDelegate = self
        window = NSWindow(contentRect: rect, styleMask: [.titled, .closable, .miniaturizable, .resizable],
                          backing: .buffered, defer: false)
        window.contentView = web
        window.title = "Drywake   /   Saltwind"
        window.minSize = NSSize(width: 780, height: 515)
        window.center()
        window.collectionBehavior.insert(.fullScreenPrimary)
        let menu = NSMenu()
        let file = NSMenu()
        file.addItem(withTitle: "Quit Drywake", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
        menu.addItem(withTitle: "Drywake", action: nil, keyEquivalent: "").submenu = file
        let view = NSMenu(title: "View")
        let fullScreen = view.addItem(withTitle: "Toggle Full Screen", action: #selector(NSWindow.toggleFullScreen(_:)), keyEquivalent: "f")
        fullScreen.keyEquivalentModifierMask = [.command, .control]
        menu.addItem(withTitle: "View", action: nil, keyEquivalent: "").submenu = view
        NSApp.mainMenu = menu
        if verify {
            window.orderFrontRegardless()
        } else {
            NSApp.setActivationPolicy(.regular)
            NSApp.activate()
            window.makeKeyAndOrderFront(nil)
            window.makeFirstResponder(web)
        }
        web.loadFileURL(path, allowingReadAccessTo: path)
    }

    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool { true }

    func webView(_ webView: WKWebView, didFinish navigation: WKNavigation!) {
        guard verify else { return }
        DispatchQueue.main.asyncAfter(deadline: .now() + 3) { [self] in
            web.evaluateJavaScript("document.body.innerText") { text, error in
                guard let text = text as? String, text.contains("Drive") else {
                    print(text ?? error?.localizedDescription ?? "No status")
                    exit(1)
                }
                print(text)
            }
            let options = WKSnapshotConfiguration()
            options.snapshotWidth = 1250
            web.takeSnapshot(with: options) { image, error in
                guard let tiff = image?.tiffRepresentation, let rep = NSBitmapImageRep(data:tiff),
                      let data = rep.representation(using:.png,properties:[:]) else {
                    print(error?.localizedDescription ?? "Could not read WKWebView")
                    exit(1)
                }
                do {
                    try data.write(to: URL(fileURLWithPath: CommandLine.arguments.last!))
                    exit(0)
                } catch { print(error);exit(1) }
            }
        }
    }
}

@main
struct Drywake {
    @MainActor static func main() {
        let application = NSApplication.shared
        let delegate = LocalDrive()
        application.delegate = delegate
        withExtendedLifetime(delegate) { application.run() }
    }
}
