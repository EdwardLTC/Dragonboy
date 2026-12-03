import Foundation

/// Lightweight snapshot of a game process's resource usage.
struct ResourceUsage: Equatable {
    /// CPU usage percentage (0–100+)
    var cpuPercent: Double = 0

    /// Resident memory in bytes
    var memoryBytes: UInt64 = 0

    var lastUpdated: Date = Date()

    /// Human-readable memory string (e.g. "128 MB")
    var memoryString: String {
        formatBytes(memoryBytes)
    }

    /// Human-readable CPU string (e.g. "12.5 %")
    var cpuString: String {
        String(format: "%.1f %%", cpuPercent)
    }

    private func formatBytes(_ bytes: UInt64) -> String {
        let formatter = ByteCountFormatter()
        formatter.countStyle = .memory
        return formatter.string(fromByteCount: Int64(bytes))
    }
}

extension ResourceUsage {
    static let empty = ResourceUsage()
}
