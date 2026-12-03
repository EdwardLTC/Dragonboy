import Foundation
import ServiceManagement

/// Reads CPU and memory usage for a given PID via `taskinfo` (libproc).
final class ResourceMonitor {
    static let shared = ResourceMonitor()

    /// Poll interval in seconds
    private let interval: TimeInterval = 2.0

    /// Active timers keyed by account ID
    private var timers: [UUID: Timer] = [:]

    /// Last CPU times used to calculate delta-based CPU %
    private var lastCPUTimes: [UUID: (userTime: UInt64, systemTime: UInt64, totalTime: UInt64)] = [:]

    private init() {}

    // MARK: - Public API

    /// Start monitoring resource usage for an account's game process.
    func startMonitoring(accountID: UUID, pid: Int32) {
        stopMonitoring(accountID: accountID)

        let timer = Timer.scheduledTimer(withTimeInterval: interval, repeats: true) { [weak self] _ in
            self?.poll(accountID: accountID, pid: pid)
        }
        timers[accountID] = timer
    }

    /// Stop monitoring for an account.
    func stopMonitoring(accountID: UUID) {
        timers[accountID]?.invalidate()
        timers.removeValue(forKey: accountID)
        lastCPUTimes.removeValue(forKey: accountID)
    }

    /// Stop monitoring for all accounts.
    func stopAll() {
        for (_, timer) in timers {
            timer.invalidate()
        }
        timers.removeAll()
        lastCPUTimes.removeAll()
    }

    // MARK: - Polling

    private func poll(accountID: UUID, pid: Int32) {
        guard let usage = getResourceUsage(for: pid) else {
            return
        }

        // Calculate CPU percentage based on delta
        let cpuPercent = calculateCPUPercent(accountID: accountID, usage: usage)

        let resourceUsage = ResourceUsage(
            cpuPercent: cpuPercent,
            memoryBytes: usage.memoryBytes,
            lastUpdated: Date()
        )

        // Notify AccountStore via notification
        NotificationCenter.default.post(
            name: .resourceUsageUpdated,
            object: nil,
            userInfo: [
                "accountID": accountID,
                "resourceUsage": resourceUsage
            ]
        )
    }

    // MARK: - CPU Calculation

    private func calculateCPUPercent(accountID: UUID, usage: ProcessResourceUsage) -> Double {
        let currentTime = usage.totalTime
        let lastInfo = lastCPUTimes[accountID]

        if let last = lastInfo {
            let timeDelta = Double(currentTime - last.totalTime)
            let cpuDelta = Double((usage.userTime - last.userTime) + (usage.systemTime - last.systemTime))

            if timeDelta > 0 {
                // Get number of CPU cores
                let coreCount = ProcessInfo.processInfo.activeProcessorCount
                let cpuPercent = (cpuDelta / timeDelta) * 100.0 * Double(coreCount)
                lastCPUTimes[accountID] = (usage.userTime, usage.systemTime, currentTime)
                return min(cpuPercent, 100.0 * Double(coreCount))
            }
        }

        // First poll – store baseline
        lastCPUTimes[accountID] = (usage.userTime, usage.systemTime, currentTime)
        return 0
    }

    // MARK: - System Calls

    private func getResourceUsage(for pid: Int32) -> ProcessResourceUsage? {
        var info = proc_taskinfo()
        let size = MemoryLayout<proc_taskinfo>.size

        let result = withUnsafeMutablePointer(to: &info) { ptr in
            ptr.withMemoryRebound(to: Int8.self, capacity: size) { ptr in
                proc_pidinfo(pid, PROC_PIDTASKINFO, 0, ptr, UInt64(size))
            }
        }

        guard result == size else { return nil }

        return ProcessResourceUsage(
            userTime: info.pti_total_user,
            systemTime: info.pti_total_system,
            totalTime: info.pti_virtual_size > 0 ? UInt64(info.pti_virtual_size) : 0,
            memoryBytes: UInt64(info.pti_resident_size)
        )
    }
}

// MARK: - Notifications

extension Notification.Name {
    static let resourceUsageUpdated = Notification.Name("resourceUsageUpdated")
}

// MARK: - Internal Types

private struct ProcessResourceUsage {
    var userTime: UInt64
    var systemTime: UInt64
    var totalTime: UInt64
    var memoryBytes: UInt64
}

// MARK: - libproc bindings

import Darwin

struct proc_taskinfo {
    var pti_virtual_size: UInt64 = 0
    var pti_resident_size: UInt64 = 0
    var pti_total_user: UInt64 = 0
    var pti_total_system: UInt64 = 0
    var pti_threads_user: UInt64 = 0
    var pti_threads_system: UInt64 = 0
    var pti_policy: Int32 = 0
    var pti_faults: Int32 = 0
    var pti_pageins: Int32 = 0
    var pti_cow_faults: Int32 = 0
    var pti_messages_sent: Int32 = 0
    var pti_messages_received: Int32 = 0
    var pti_syscalls_mach: Int32 = 0
    var pti_syscalls_unix: Int32 = 0
    var pti_contextvoluntary: Int32 = 0
    var pti_contextinvoluntary: Int32 = 0
    var pti_cpu_usage: Int32 = 0
    var pti_policy1: Int32 = 0
    var pti_faults1: Int32 = 0
    var pti_policy2: Int32 = 0
    var pti_policy3: Int32 = 0
}

let PROC_PIDTASKINFO: Int32 = 12

@_silgen_name("proc_pidinfo")
func proc_pidinfo(
    _ pid: Int32,
    _ ptype: Int32,
    _ pidptr: UInt64,
    _ buffer: UnsafeMutablePointer<Int8>,
    _ buffersize: UInt64
) -> Int32
