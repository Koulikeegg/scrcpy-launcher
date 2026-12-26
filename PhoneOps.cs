using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace ScrcpyLauncher
{
    public class AdbDevice
    {
        public string Serial;
        public string State;
        public bool IsWireless { get { return Serial != null && Serial.Contains(":"); } }
    }

    public class AdbResult
    {
        public string Out = "";
        public string Err = "";
        public int Exit = -1;
        public bool TimedOut;
        public bool Ok;

        public string Text
        {
            get
            {
                string s = "";
                if (!string.IsNullOrEmpty(Out)) s = Out;
                if (!string.IsNullOrEmpty(Err)) s = s.Length > 0 ? s + "\n" + Err : Err;
                return s;
            }
        }
    }

    public class DiscoverResult
    {
        public bool Ok;
        public string Serial = "";
        public string Message = "";
        public int OpenCount;
    }

    public class RemoteFileInfo
    {
        public string Name;
        public long Size;
    }

    public class RemoteListing
    {
        public bool Ok;
        public string Message = "";
        public List<RemoteFileInfo> Files = new List<RemoteFileInfo>();
    }

    public class TransferOutcome
    {
        public bool Ok;
        public bool Canceled;
        public string Message = "";
    }

    public static class PhoneOps
    {
        public static string ScrcpyDir = ResolveScrcpyDir();
        public static string AdbExe = Path.Combine(ScrcpyDir, "adb.exe");
        public static string ScrcpyExe = Path.Combine(ScrcpyDir, "scrcpy.exe");

        static string ResolveScrcpyDir()
        {
            string env = Environment.GetEnvironmentVariable("SCRCPY_DIR");
            if (!string.IsNullOrEmpty(env)) return env.Trim().Trim('"');
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(home, "Tools", "scrcpy");
        }

        public static void UseScrcpyDir(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return;
            string d = dir.Trim().Trim('"');
            if (d.Length == 0) return;
            ScrcpyDir = d;
            AdbExe = Path.Combine(d, "adb.exe");
            ScrcpyExe = Path.Combine(d, "scrcpy.exe");
        }

        public static AdbResult RunAdb(string args, int timeoutMs)
        {
            return RunAdb(args, timeoutMs, false);
        }

        public static AdbResult RunAdb(string args, int timeoutMs, bool utf8)
        {
            AdbResult res = new AdbResult();
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(AdbExe, args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                if (utf8)
                {
                    psi.StandardOutputEncoding = Encoding.UTF8;
                    psi.StandardErrorEncoding = Encoding.UTF8;
                }
                using (Process p = Process.Start(psi))
                {
                    StringBuilder so = new StringBuilder();
                    StringBuilder se = new StringBuilder();
                    Thread t1 = new Thread(delegate () { try { so.Append(p.StandardOutput.ReadToEnd()); } catch { } });
                    Thread t2 = new Thread(delegate () { try { se.Append(p.StandardError.ReadToEnd()); } catch { } });
                    t1.IsBackground = true; t2.IsBackground = true;
                    t1.Start(); t2.Start();
                    if (!p.WaitForExit(timeoutMs))
                    {
                        res.TimedOut = true;
                        try { p.Kill(); } catch { }
                    }
                    t1.Join(800); t2.Join(800);
                    res.Out = so.ToString().Trim();
                    res.Err = se.ToString().Trim();
                    try { res.Exit = p.HasExited ? p.ExitCode : -1; } catch { res.Exit = -1; }
                    res.Ok = res.Exit == 0 && !res.TimedOut;
                }
            }
            catch (Exception ex)
            {
                res.Err = ex.Message;
                res.Exit = -1;
                res.Ok = false;
            }
            return res;
        }

        // Quote one argument for CreateProcess's command line.
        static string WrapArg(string a)
        {
            if (a == null) return "\"\"";
            StringBuilder sb = new StringBuilder();
            sb.Append('"');
            int backslashes = 0;
            foreach (char ch in a)
            {
                if (ch == '\\') { backslashes++; continue; }
                if (ch == '"')
                {
                    sb.Append('\\', backslashes * 2 + 1);
                    sb.Append('"');
                    backslashes = 0;
                    continue;
                }
                if (backslashes > 0) { sb.Append('\\', backslashes); backslashes = 0; }
                sb.Append(ch);
            }
            if (backslashes > 0) sb.Append('\\', backslashes * 2);
            sb.Append('"');
            return sb.ToString();
        }

        // Single-quote one word for the Android device's sh.
        static string ShQuote(string s)
        {
            if (s == null) s = "";
            return "'" + s.Replace("'", "'\\''") + "'";
        }

        static string AdbPrefix(string serial)
        {
            return "-s " + WrapArg(serial) + " ";
        }

        static string CleanAdbText(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string t = s.Replace("\r", "\n");
            while (t.IndexOf("\n\n") >= 0) t = t.Replace("\n\n", "\n");
            return t.Trim();
        }

        static string PickAdbError(string text)
        {
            string t = CleanAdbText(text);
            if (t.Length == 0) return "adb 操作失败";
            string[] lines = t.Split('\n');
            string best = "";
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith("adb:", StringComparison.OrdinalIgnoreCase) ||
                    line.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("失败", StringComparison.Ordinal) >= 0)
                {
                    best = line;
                    break;
                }
                if (best.Length == 0) best = line;
            }
            if (best.Length == 0) best = lines[lines.Length - 1].Trim();
            if (best.Length > 140) best = best.Substring(0, 140) + "…";
            return best;
        }

        public static string FormatSize(long bytes)
        {
            if (bytes < 0) return "";
            if (bytes < 1024) return bytes + " B";
            double v = bytes / 1024.0;
            if (v < 1024) return v.ToString("0.#") + " KB";
            v = v / 1024.0;
            if (v < 1024) return v.ToString("0.#") + " MB";
            v = v / 1024.0;
            return v.ToString("0.##") + " GB";
        }

        public static RemoteListing ListDownload(string serial)
        {
            RemoteListing rr = new RemoteListing();
            if (string.IsNullOrEmpty(serial))
            {
                rr.Message = "没有已连接的设备";
                return rr;
            }
            string cmd = "ls -lA /sdcard/Download 2>/dev/null";
            AdbResult r = RunAdb(AdbPrefix(serial) + "shell " + WrapArg(cmd), 20000, true);
            if (r.TimedOut)
            {
                rr.Message = "读取手机 Download 文件夹超时";
                return rr;
            }
            if (!r.Ok)
            {
                rr.Message = "读取失败：" + PickAdbError(r.Text);
                return rr;
            }
            Regex re = new Regex(@"^([\-dlbcps])\S*\s+\d+\s+\S+\s+\S+\s+(\d+)\s+\S+\s+\S+\s+(.+)$");
            string[] lines = r.Out.Replace("\r", "").Split('\n');
            foreach (string raw in lines)
            {
                string line = raw;
                if (line.Length == 0) continue;
                Match m = re.Match(line);
                if (!m.Success) continue;
                if (m.Groups[1].Value != "-") continue; // files only
                string name = m.Groups[3].Value;
                if (name.Length == 0 || name.StartsWith(".")) continue;
                long size = 0;
                long.TryParse(m.Groups[2].Value, out size);
                RemoteFileInfo f = new RemoteFileInfo();
                f.Name = name;
                f.Size = size;
                rr.Files.Add(f);
            }
            rr.Files.Sort(delegate (RemoteFileInfo a, RemoteFileInfo b)
            {
                return StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
            });
            rr.Ok = true;
            return rr;
        }

        public static long GetRemoteFileSize(string serial, string remotePath)
        {
            if (string.IsNullOrEmpty(serial) || string.IsNullOrEmpty(remotePath)) return -1;
            string cmd = "stat -c %s " + ShQuote(remotePath) + " 2>/dev/null";
            AdbResult r = RunAdb(AdbPrefix(serial) + "shell " + WrapArg(cmd), 6000, true);
            if (!r.Ok) return -1;
            long size;
            if (long.TryParse(r.Out.Trim(), out size)) return size;
            return -1;
        }

        static void RemoveRemoteQuiet(string serial, string remotePath)
        {
            try
            {
                string cmd = "rm -f " + ShQuote(remotePath);
                RunAdb(AdbPrefix(serial) + "shell " + WrapArg(cmd), 8000, true);
            }
            catch { }
        }

        public static TransferOutcome PushFile(string serial, string localPath, string remoteName,
            Action<int> onProgress, Func<bool> isCanceled)
        {
            TransferOutcome res = new TransferOutcome();
            if (string.IsNullOrEmpty(serial)) { res.Message = "没有已连接的设备"; return res; }
            if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath)) { res.Message = "本地文件不存在"; return res; }
            if (string.IsNullOrEmpty(remoteName)) { res.Message = "文件名为空"; return res; }
            long localSize = 0;
            try { localSize = new FileInfo(localPath).Length; } catch { }
            string tag = Guid.NewGuid().ToString("N").Substring(0, 12);
            string tempRemote = "/sdcard/Download/.scrcpy-xfer-" + tag + ".part";
            string finalRemote = "/sdcard/Download/" + remoteName;
            string args = AdbPrefix(serial) + "push " + WrapArg(localPath) + " " + WrapArg(tempRemote);
            Process p = null;
            StringBuilder so = new StringBuilder();
            StringBuilder se = new StringBuilder();
            Thread t1 = null, t2 = null;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(AdbExe, args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;
                p = Process.Start(psi);
                t1 = new Thread(delegate () { try { so.Append(p.StandardOutput.ReadToEnd()); } catch { } });
                t2 = new Thread(delegate () { try { se.Append(p.StandardError.ReadToEnd()); } catch { } });
                t1.IsBackground = true; t2.IsBackground = true;
                t1.Start(); t2.Start();
                if (onProgress != null) onProgress(0);
                bool canceled = false;
                int last = -1;
                while (true)
                {
                    if (p.WaitForExit(220)) break;
                    if (isCanceled != null && isCanceled())
                    {
                        canceled = true;
                        try { p.Kill(); } catch { }
                        break;
                    }
                    if (localSize > 0 && onProgress != null)
                    {
                        long cur = GetRemoteFileSize(serial, tempRemote);
                        if (cur >= 0)
                        {
                            int pct = (int)(cur * 100 / localSize);
                            if (pct > 99) pct = 99;
                            if (pct > last) { last = pct; onProgress(pct); }
                        }
                    }
                }
                try { if (!p.HasExited) p.WaitForExit(1500); } catch { }
                t1.Join(1200); t2.Join(1200);
                string outText = CleanAdbText(so.ToString());
                string errText = CleanAdbText(se.ToString());
                int exit = -1;
                try { exit = p.HasExited ? p.ExitCode : -1; } catch { }
                if (canceled || (isCanceled != null && isCanceled()))
                {
                    RemoveRemoteQuiet(serial, tempRemote);
                    res.Canceled = true;
                    res.Message = "已取消";
                    return res;
                }
                if (exit != 0)
                {
                    RemoveRemoteQuiet(serial, tempRemote);
                    res.Message = PickAdbError(outText.Length > 0 ? outText : errText);
                    return res;
                }
                string mvCmd = "mv -f " + ShQuote(tempRemote) + " " + ShQuote(finalRemote);
                AdbResult mv = RunAdb(AdbPrefix(serial) + "shell " + WrapArg(mvCmd), 15000, true);
                if (!mv.Ok)
                {
                    RemoveRemoteQuiet(serial, tempRemote);
                    res.Message = "手机端保存失败：" + PickAdbError(mv.Text);
                    return res;
                }
                if (onProgress != null) onProgress(100);
                res.Ok = true;
                res.Message = errText.Length > 0 ? errText : "已发送";
                return res;
            }
            catch (Exception ex)
            {
                try { if (p != null && !p.HasExited) p.Kill(); } catch { }
                RemoveRemoteQuiet(serial, tempRemote);
                res.Message = ex.Message;
                return res;
            }
            finally
            {
                try { if (p != null) p.Dispose(); } catch { }
            }
        }

        public static TransferOutcome PullFile(string serial, string remoteName, long remoteSize,
            string localDir, Action<int> onProgress, Func<bool> isCanceled)
        {
            TransferOutcome res = new TransferOutcome();
            if (string.IsNullOrEmpty(serial)) { res.Message = "没有已连接的设备"; return res; }
            if (string.IsNullOrEmpty(remoteName)) { res.Message = "文件名为空"; return res; }
            if (string.IsNullOrEmpty(localDir) || !Directory.Exists(localDir)) { res.Message = "本地文件夹不存在"; return res; }
            string remotePath = "/sdcard/Download/" + remoteName;
            string finalPath = Path.Combine(localDir, remoteName);
            string tag = Guid.NewGuid().ToString("N").Substring(0, 12);
            string tempPath = finalPath + ".scrcpy-part-" + tag + ".tmp";
            string args = AdbPrefix(serial) + "pull " + WrapArg(remotePath) + " " + WrapArg(tempPath);
            Process p = null;
            StringBuilder so = new StringBuilder();
            StringBuilder se = new StringBuilder();
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(AdbExe, args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;
                p = Process.Start(psi);
                Thread t1 = new Thread(delegate () { try { so.Append(p.StandardOutput.ReadToEnd()); } catch { } });
                Thread t2 = new Thread(delegate () { try { se.Append(p.StandardError.ReadToEnd()); } catch { } });
                t1.IsBackground = true; t2.IsBackground = true;
                t1.Start(); t2.Start();
                if (onProgress != null) onProgress(0);
                bool canceled = false;
                int last = -1;
                while (true)
                {
                    if (p.WaitForExit(220)) break;
                    if (isCanceled != null && isCanceled())
                    {
                        canceled = true;
                        try { p.Kill(); } catch { }
                        break;
                    }
                    if (remoteSize > 0 && onProgress != null)
                    {
                        long cur = 0;
                        try { if (File.Exists(tempPath)) cur = new FileInfo(tempPath).Length; } catch { }
                        int pct = (int)(cur * 100 / remoteSize);
                        if (pct > 99) pct = 99;
                        if (pct > last) { last = pct; onProgress(pct); }
                    }
                }
                try { if (!p.HasExited) p.WaitForExit(1500); } catch { }
                t1.Join(1200); t2.Join(1200);
                int exit = -1;
                try { exit = p.HasExited ? p.ExitCode : -1; } catch { }
                if (canceled || (isCanceled != null && isCanceled()))
                {
                    try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
                    res.Canceled = true;
                    res.Message = "已取消";
                    return res;
                }
                if (exit != 0 || !File.Exists(tempPath))
                {
                    try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
                    res.Message = PickAdbError(CleanAdbText(se.ToString() + "\n" + so.ToString()));
                    return res;
                }
                if (File.Exists(finalPath)) File.Replace(tempPath, finalPath, null);
                else File.Move(tempPath, finalPath);
                if (onProgress != null) onProgress(100);
                res.Ok = true;
                res.Message = CleanAdbText(se.ToString());
                if (res.Message.Length == 0) res.Message = "已取回";
                return res;
            }
            catch (Exception ex)
            {
                try { if (p != null && !p.HasExited) p.Kill(); } catch { }
                try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
                res.Message = ex.Message;
                return res;
            }
            finally
            {
                try { if (p != null) p.Dispose(); } catch { }
            }
        }

        public static List<AdbDevice> Devices()
        {
            List<AdbDevice> list = new List<AdbDevice>();
            AdbResult r = RunAdb("devices", 8000);
            string[] lines = r.Text.Replace("\r", "").Split('\n');
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith("List of devices")) continue;
                if (line.StartsWith("*")) continue;
                string[] parts = line.Split(new char[] { '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    AdbDevice d = new AdbDevice();
                    d.Serial = parts[0];
                    d.State = parts[1];
                    list.Add(d);
                }
            }
            return list;
        }

        public static string FirstDeviceSerial()
        {
            List<AdbDevice> devs = Devices();
            foreach (AdbDevice d in devs) if (d.State == "device") return d.Serial;
            return "";
        }

        public static bool IsDevice(string serial)
        {
            if (string.IsNullOrEmpty(serial)) return false;
            foreach (AdbDevice d in Devices())
                if (d.Serial == serial && d.State == "device") return true;
            return false;
        }

        public static string FindUsbSerial()
        {
            foreach (AdbDevice d in Devices())
                if (d.State == "device" && !d.IsWireless) return d.Serial;
            return null;
        }

        public static string ExtractHost(string addr)
        {
            if (string.IsNullOrEmpty(addr)) return null;
            string s = addr.Trim();
            int slash = s.IndexOf("://");
            if (slash >= 0) s = s.Substring(slash + 3);
            int colon = s.IndexOf(':');
            if (colon >= 0) s = s.Substring(0, colon);
            s = s.Trim();
            IPAddress ip;
            if (!IPAddress.TryParse(s, out ip)) return null;
            return s;
        }

        public static string ExtractPort(string addr)
        {
            if (string.IsNullOrEmpty(addr)) return "";
            int colon = addr.LastIndexOf(':');
            if (colon < 0) return "";
            return addr.Substring(colon + 1).Trim();
        }

        public static string NormalizeAddress(string addr)
        {
            if (string.IsNullOrEmpty(addr)) return "";
            string s = addr.Trim();
            int slash = s.IndexOf("://");
            if (slash >= 0) s = s.Substring(slash + 3);
            s = s.Replace(" ", "");
            return s;
        }

        public static AdbResult Connect(string addr, int waitMsPerTry)
        {
            return Connect(addr, waitMsPerTry, 5000);
        }

        public static AdbResult Connect(string addr, int waitMsPerTry, int connectTimeoutMs)
        {
            AdbResult last = new AdbResult();
            for (int attempt = 0; attempt < 2; attempt++)
            {
                AdbResult r = RunAdb("connect " + addr, connectTimeoutMs);
                last.Out = r.Out; last.Err = r.Err; last.Exit = r.Exit; last.TimedOut = r.TimedOut;
                string low = (r.Text + " " + r.Err).ToLowerInvariant();
                bool negative = r.TimedOut || low.Contains("failed") || low.Contains("refused") ||
                                low.Contains("cannot") || low.Contains("unable") || low.Contains("timed out") ||
                                low.Contains("拒绝") || low.Contains("失败") || low.Contains("10061");
                if (!negative)
                {
                    int waited = 0;
                    while (true)
                    {
                        string state = "";
                        foreach (AdbDevice d in Devices())
                            if (d.Serial == addr) { state = d.State; break; }
                        if (state == "device") { last.Ok = true; return last; }
                        if (waited >= waitMsPerTry) break;
                        Thread.Sleep(300);
                        waited += 300;
                    }
                }
                // stale/offline entry: drop it and try a clean reconnect once
                try { RunAdb("disconnect " + addr, 3000); } catch { }
                if (r.TimedOut) break;
                Thread.Sleep(200);
            }
            last.Ok = false;
            return last;
        }

        public static async Task<List<int>> ScanOpenPortsAsync(string host, int startPort, int endPort, int timeoutMs, int workers)
        {
            object gate = new object();
            int next = startPort;
            List<int> open = new List<int>();
            List<Task> tasks = new List<Task>();
            for (int w = 0; w < workers; w++)
            {
                tasks.Add(Task.Run(async () =>
                {
                    while (true)
                    {
                        int port;
                        lock (gate)
                        {
                            if (next > endPort) break;
                            port = next;
                            next++;
                        }
                        TcpClient client = new TcpClient();
                        try
                        {
                            Task ct = client.ConnectAsync(host, port);
                            Task done = await Task.WhenAny(ct, Task.Delay(timeoutMs)).ConfigureAwait(false);
                            if (done == ct)
                            {
                                await ct.ConfigureAwait(false);
                                if (client.Connected) { lock (open) open.Add(port); }
                            }
                        }
                        catch { }
                        finally { try { client.Close(); } catch { } }
                    }
                }));
            }
            await Task.WhenAll(tasks).ConfigureAwait(false);
            open.Sort();
            return open;
        }

        public static async Task<DiscoverResult> DiscoverAsync(string host, int startPort, int endPort)
        {
            DiscoverResult dr = new DiscoverResult();
            List<int> open = await ScanOpenPortsAsync(host, startPort, endPort, 220, 420).ConfigureAwait(false);
            dr.OpenCount = open.Count;
            foreach (int port in open)
            {
                string addr = host + ":" + port;
                AdbResult r = await Task.Run(() => Connect(addr, 1200, 3000)).ConfigureAwait(false);
                if (r.Ok)
                {
                    dr.Ok = true;
                    dr.Serial = addr;
                    dr.Message = "找到无线调试端口 " + port;
                    return dr;
                }
                try { RunAdb("disconnect " + addr, 3000); } catch { }
            }
            if (open.Count == 0) dr.Message = "没有发现监听端口";
            else dr.Message = "发现 " + open.Count + " 个端口，但没有可用的无线调试端口";
            return dr;
        }
    }
}
