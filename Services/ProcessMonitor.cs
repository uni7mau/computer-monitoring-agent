using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;

namespace BTLService.Networking
{
    internal class ProcessMonitor
    {
        private List<MyProcess> pcs = new List<MyProcess>();

        public static string GetProcessStatus(Process pc)
        {
            try
            {
                if (pc.HasExited)
                    return "Exited";

                // Nếu có UI (WinForms/WPF app) và không phản hồi
                if (!pc.Responding)
                    return "Not Responding";

                // Kiểm tra thread trạng thái
                foreach (ProcessThread thread in pc.Threads)
                {
                    switch (thread.ThreadState)
                    {
                        case ThreadState.Wait:
                            return "Waiting (" + thread.WaitReason + ")";
                        case ThreadState.Running:
                            return "Running";
                        case ThreadState.Transition:
                            return "Transition";
                        case ThreadState.Terminated:
                            return "Terminated";
                        case ThreadState.Ready:
                            return "Ready";
                        case ThreadState.Initialized:
                            return "Initialized";
                        default:
                            return "Unknown";
                    }
                }

                return "Running";
            }
            catch
            {
                //LogHelper.WriteLogInfo("[PM] Unknown pc: " + pc.Id);
                return "Unknown";
            }
        }

        private static DateTimeOffset? SafeGetStartTime(Process pc)
        {
            try
            {
                return pc.StartTime;
            }
            catch
            {
                //LogHelper.WriteLogInfo("[PM] Can not reach: " + pc.Id);
                return null; // process system có thể không cho truy cập
            }
        }

        public List<MyProcess> GetCurrentProcesses()
        {
            var result = new List<MyProcess>();

            var searcher = new ManagementObjectSearcher("SELECT ProcessId, ParentProcessId FROM Win32_Process");

            // Một process có thể có nhiều instance
            // Đây là đoạn logic xử lý process cha con
            var parentMap = new Dictionary<int, int>();

            foreach (var obj in searcher.Get())
            {
                int pid = Convert.ToInt32(obj["ProcessId"]);
                int parentId = Convert.ToInt32(obj["ParentProcessId"]);
                parentMap[pid] = parentId;
            }

            foreach (var pc in Process.GetProcesses())
            {
                // Nếu có trong bảng cha-con thì lấy id cha, không thì là -1
                int parentId = parentMap.ContainsKey(pc.Id) ? parentMap[pc.Id] : -1;

                result.Add(new MyProcess
                {
                    id = pc.Id,
                    name = pc.ProcessName,
                    status = GetProcessStatus(pc),
                    parent_id = parentId,
                    start_time = SafeGetStartTime(pc),
                    end_time = null
                });
            }

            return result;
        }

        public List<(string NewStatus, MyProcess Process)> DetectChanges()
        {
            var changes = new List<(string, MyProcess)>();

            var current = GetCurrentProcesses();

            // 1. new
            foreach (var proc in current)
            {
                if (!pcs.Any(p => p.id == proc.id))
                {
                    changes.Add(("Started", proc));
                }
            }

            // 2. exited
            foreach (var old in pcs)
            {
                bool stillExists = current.Any(p => p.id == old.id);

                // Process cũ không tìm thấy trong list process mới -> status = exited
                if (!stillExists)
                {
                    // Gán thời gian thoát (exit_time) là thời điểm quét HIỆN TẠI
                    old.end_time = DateTimeOffset.UtcNow;

                    changes.Add(("Exited", old));
                }
            }

            // 3. status changed
            foreach (var proc in current)
            {
                var old = pcs.FirstOrDefault(p => p.id == proc.id);
                if (old != null && old.status != proc.status)
                {
                    changes.Add((proc.status, proc));
                }
            }

            // Cập nhật trạng thái cho lần quét tiếp theo
            pcs = current;

            return changes;
        }
    }
}