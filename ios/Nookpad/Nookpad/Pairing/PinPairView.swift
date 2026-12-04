import Network
import NookpadKit
import SwiftUI

/// The Nookpad computers announced on this network (Bonjour, `_nookpad._tcp`), with the TXT record each carries:
/// name, certificate fingerprint, port and addresses, everything a pairing link has apart from the code.
@MainActor
final class NookpadBrowser: ObservableObject {
    struct Found: Identifiable, Equatable {
        let id: String
        let name: String
        let txt: [String: String]
    }

    @Published private(set) var computers: [Found] = []
    @Published private(set) var failed: String?
    private var browser: NWBrowser?

    func start() {
        guard browser == nil else { return }
        let parameters = NWParameters()
        parameters.includePeerToPeer = false
        let browser = NWBrowser(for: .bonjourWithTXTRecord(type: "_nookpad._tcp", domain: nil), using: parameters)
        browser.browseResultsChangedHandler = { [weak self] results, _ in
            let found: [Found] = results.compactMap { result in
                guard case let .service(name, _, _, _) = result.endpoint,
                      case let .bonjour(record) = result.metadata else { return nil }
                let txt = record.dictionary
                guard txt["fp"] != nil else { return nil }
                return Found(id: (txt["fp"] ?? name) + name, name: txt["pc"] ?? name, txt: txt)
            }
            // one row per computer, even when it is announced on two interfaces (Wi-Fi and Tailscale)
            var seen = Set<String>()
            let unique = found.filter { seen.insert($0.txt["fp"] ?? $0.id).inserted }.sorted { $0.name < $1.name }
            Task { @MainActor in self?.computers = unique }
        }
        browser.stateUpdateHandler = { [weak self] state in
            if case let .failed(error) = state {
                Task { @MainActor in self?.failed = "Could not look for computers on this network (\(error.localizedDescription)). Allow Local Network for Nookpad in Settings." }
            }
        }
        browser.start(queue: .main)
        self.browser = browser
    }

    func stop() {
        browser?.cancel()
        browser = nil
    }
}

/// Pair with a PIN: pick the computer found on the network, type the 6-digit PIN its Nookpad page shows.
struct PinPairView: View {
    let onPick: (PairLink) -> Void
    let onCancel: () -> Void

    @StateObject private var browser = NookpadBrowser()
    @State private var chosen: NookpadBrowser.Found?
    @State private var pin = ""
    @State private var message: String?
    @FocusState private var pinFocused: Bool

    var body: some View {
        CompatNavigation {
            Form {
                if let chosen {
                    Section {
                        TextField("6-digit PIN", text: $pin)
                            .keyboardType(.numberPad)
                            .textContentType(.oneTimeCode)
                            .font(.system(size: 34, weight: .bold, design: .monospaced))
                            .multilineTextAlignment(.center)
                            .focused($pinFocused)
                            .onChange(of: pin) { value in pin = String(value.filter(\.isNumber).prefix(6)) }
                    } header: {
                        Text("PIN shown on \(chosen.name)")
                    } footer: {
                        Text("On the computer's Nookpad page, choose “Pair dengan PIN”. The PIN works once, for 2 minutes.")
                    }
                    if let message { Section { Text(message).foregroundStyle(.orange) } }
                    Section {
                        Button("Continue") { submit(chosen) }
                            .disabled(!PairLink.isPin(pin))
                        Button("Choose another computer") { self.chosen = nil; pin = ""; message = nil }
                    }
                } else {
                    Section {
                        if browser.computers.isEmpty {
                            HStack(spacing: 12) {
                                ProgressView()
                                Text("Looking for Nookpad on this Wi-Fi…").foregroundStyle(.secondary)
                            }
                        }
                        ForEach(browser.computers) { computer in
                            Button {
                                chosen = computer
                                pinFocused = true
                            } label: {
                                Label(computer.name, systemImage: "desktopcomputer")
                            }
                        }
                    } header: {
                        Text("Computers on this network")
                    } footer: {
                        Text(browser.failed ?? "The Nookpad agent must be running on the computer, and this iPhone on the same Wi-Fi (or Tailscale).")
                    }
                }
            }
            .navigationTitle("Pair with PIN")
            .navigationBarTitleDisplayMode(.inline)
            .toolbar {
                ToolbarItem(placement: .cancellationAction) { Button("Cancel") { onCancel() } }
            }
        }
        .onAppear { browser.start() }
        .onDisappear { browser.stop() }
    }

    private func submit(_ computer: NookpadBrowser.Found) {
        guard let link = PairLink(discoveredTXT: computer.txt, pin: pin) else {
            message = "This computer's announcement could not be used. Make sure the Nookpad agent is up to date, or pair with the QR code."
            return
        }
        onPick(link)
    }
}
