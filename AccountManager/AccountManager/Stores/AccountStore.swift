import Foundation
import Combine

final class AccountStore: ObservableObject {
    @Published private(set) var accounts: [Account] = []
    @Published var launching: Set<UUID> = []
    
    /// Runtime-only resource usage for active game processes (not persisted).
    @Published private(set) var resourceUsageMap: [UUID: ResourceUsage] = [:]

    private let fileURL: URL
    private var socketObserver: NSObjectProtocol?
    private var connectObserver: NSObjectProtocol?
    private var disconnectObserver: NSObjectProtocol?
    private var resourceUsageObserver: NSObjectProtocol?

    init() {
        let fm = FileManager.default
        if let appSupport = try? fm.url(for: .applicationSupportDirectory, in: .userDomainMask, appropriateFor: nil, create: true) {
            let dir = appSupport.appendingPathComponent(Bundle.main.bundleIdentifier ?? "AccountManager")
            try? fm.createDirectory(at: dir, withIntermediateDirectories: true)
            self.fileURL = dir.appendingPathComponent("accounts.json")
        } else {
            let dir = fm.urls(for: .documentDirectory, in: .userDomainMask).first!
            self.fileURL = dir.appendingPathComponent("accounts.json")
        }

        ProcessManager.shared.store = self

        load()
        observeSocketMessages()
        observeSocketConnection()
        observeResourceUsage()
    }

    deinit {
        if let obs = socketObserver { NotificationCenter.default.removeObserver(obs) }
        if let obs = connectObserver { NotificationCenter.default.removeObserver(obs) }
        if let obs = disconnectObserver { NotificationCenter.default.removeObserver(obs) }
        if let obs = resourceUsageObserver { NotificationCenter.default.removeObserver(obs) }
    }

    // MARK: - Socket connection observation

    private func observeSocketConnection() {
        connectObserver = NotificationCenter.default.addObserver(
            forName: .socketClientConnected, object: nil, queue: nil
        ) { [weak self] note in
            guard let self = self,
                  let accountID = note.userInfo?["accountID"] as? UUID else { return }
            DispatchQueue.main.async {
                if let idx = self.accounts.firstIndex(where: { $0.id == accountID }) {
                    self.accounts[idx].connectionStatus = .connected
                }
                self.launching.remove(accountID)
            }
        }

        disconnectObserver = NotificationCenter.default.addObserver(
            forName: .socketClientDisconnected, object: nil, queue: nil
        ) { [weak self] note in
            guard let self = self,
                  let accountID = note.userInfo?["accountID"] as? UUID else { return }
            DispatchQueue.main.async {
                if let idx = self.accounts.firstIndex(where: { $0.id == accountID }) {
                    self.accounts[idx].connectionStatus = .disconnected
                }
                self.launching.remove(accountID)
            }
        }
    }

    // MARK: - Resource usage observation

    private func observeResourceUsage() {
        resourceUsageObserver = NotificationCenter.default.addObserver(
            forName: .resourceUsageUpdated, object: nil, queue: nil
        ) { [weak self] note in
            guard let self = self,
                  let info = note.userInfo,
                  let accountID = info["accountID"] as? UUID,
                  let resourceUsage = info["resourceUsage"] as? ResourceUsage else { return }

            DispatchQueue.main.async {
                self.resourceUsageMap[accountID] = resourceUsage
            }
        }
    }

    // MARK: - Socket message observation

    private func observeSocketMessages() {
        socketObserver = NotificationCenter.default.addObserver(
            forName: .socketMessageReceived, object: nil, queue: nil
        ) { [weak self] note in
            guard let self = self,
                  let info = note.userInfo,
                  let accountID = info["accountID"] as? UUID,
                  let event = info["event"] as? String,
                  event == "updateInfo",
                  let args = info["args"] as? [Any],
                  let dict = args.first as? [String: Any] else { return }

            let charInfo = CharacterInfo.from(dict)
            self.updateCharacterInfo(accountID: accountID, info: charInfo)
        }
    }

    private var lastCharInfoSave: Date = .distantPast

    func updateCharacterInfo(accountID: UUID, info: CharacterInfo) {
        DispatchQueue.main.async {
            if let idx = self.accounts.firstIndex(where: { $0.id == accountID }) {
                self.accounts[idx].characterInfo = info
                if !info.status.isEmpty {
                    self.accounts[idx].connectionStatus = .gameStatus(info.status)
                }
                let now = Date()
                if now.timeIntervalSince(self.lastCharInfoSave) >= 30 {
                    self.lastCharInfoSave = now
                    self.save()
                }
            }
        }
    }
    
    func load() {
        let fm = FileManager.default
        var loadedAccounts: [Account] = []

        if fm.fileExists(atPath: fileURL.path) {
            do {
                let data = try Data(contentsOf: fileURL)
                let decoder = JSONDecoder()
                decoder.dateDecodingStrategy = .iso8601
                loadedAccounts = try decoder.decode([Account].self, from: data)
            } catch {
                print("Failed to load accounts: \(error)")
            }
        }

        if Thread.isMainThread {
            self.accounts = loadedAccounts
        } else {
            DispatchQueue.main.sync {
                self.accounts = loadedAccounts
            }
        }

    }

    func save() {
        let snapshot: [Account]
        if Thread.isMainThread {
            snapshot = accounts
        } else {
            var s: [Account] = []
            DispatchQueue.main.sync { s = accounts }
            snapshot = s
        }

        DispatchQueue.global(qos: .utility).async {
            do {
                let encoder = JSONEncoder()
                encoder.outputFormatting = [.prettyPrinted]
                encoder.dateEncodingStrategy = .iso8601
                let data = try encoder.encode(snapshot)
                try data.write(to: self.fileURL, options: [.atomic])
            } catch {
                print("Failed to save accounts: \(error)")
            }
        }
    }

    func addAccount(_ account: Account) throws {
        var exists = false
        if Thread.isMainThread {
            exists = accounts.contains(where: { $0.uniqueKey == account.uniqueKey })
        } else {
            DispatchQueue.main.sync { exists = accounts.contains(where: { $0.uniqueKey == account.uniqueKey }) }
        }

        if exists {
            throw NSError(domain: "AccountStore", code: 1, userInfo: [NSLocalizedDescriptionKey: "An account with this username and server already exists."])
        }

        let performAdd = {
            self.accounts.append(account)
            self.save()
        }

        if Thread.isMainThread {
            performAdd()
        } else {
            DispatchQueue.main.sync { performAdd() }
        }
    }

    func updateAccount(_ account: Account) throws {
        let work = {
            guard let idx = self.accounts.firstIndex(where: { $0.id == account.id }) else { return }
            var updated = account
            updated.updatedAt = Date()
            self.accounts[idx] = updated
            self.save()
        }

        if Thread.isMainThread {
            work()
        } else {
            DispatchQueue.main.sync { work() }
        }
    }

    func removeAccount(_ account: Account) throws {
        let work = {
            self.accounts.removeAll { $0.id == account.id }
            self.save()
        }

        if Thread.isMainThread {
            work()
        } else {
            DispatchQueue.main.sync { work() }
        }
    }
    
    func markStopped(accountID: UUID) {
        DispatchQueue.main.async {
            if let idx = self.accounts.firstIndex(where: { $0.id == accountID }) {
                self.accounts[idx].connectionStatus = .disconnected
                self.save()
            }
            self.resourceUsageMap.removeValue(forKey: accountID)
            self.launching.remove(accountID)
        }
    }
}
