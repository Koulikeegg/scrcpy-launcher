using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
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
        public bool IsDir;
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

    public class PcNetInfo
    {
        public bool Ok;
        public string Adapter = "";
        public string Ip = "";
        public int Prefix = -1;
        public string Mask = "";
        public string Subnet = "";
    }

    public class PhoneNetInfo
    {
        public bool Ok;
        public string Serial = "";
        public string Source = "";
        public string Ip = "";
        public int Prefix = -1;
        public string Mask = "";
        public string Subnet = "";
    }

    public class NetworkDiagnosis
    {
        public string Kind = "unknown";
        public string TargetIp = "";
        public string ShortHint = "";
        public string Title = "网络自检";
        public string Report = "";
        public PcNetInfo Pc;
        public PhoneNetInfo Phone;
        public bool PingOk;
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

        public const string DownloadRoot = "/sdcard/Download";

        public static string JoinRemotePath(string dir, string name)
        {
            string d = (dir ?? "").Trim();
            while (d.Length > 1 && d.EndsWith("/")) d = d.Substring(0, d.Length - 1);
            string n = name ?? "";
            if (d.Length == 0) return n;
            return d + "/" + n;
        }

        public static RemoteListing ListDownload(string serial)
        {
            return ListDirectory(serial, DownloadRoot);
        }

        public static RemoteListing ListDirectory(string serial, string remoteDir)
        {
            RemoteListing rr = new RemoteListing();
            if (string.IsNullOrEmpty(serial))
            {
                rr.Message = "没有已连接的设备";
                return rr;
            }
            string dir = string.IsNullOrEmpty(remoteDir) ? DownloadRoot : remoteDir;
            if (!dir.StartsWith("/")) dir = "/" + dir;
            string cmd = "ls -lA " + ShQuote(dir) + " 2>/dev/null";
            AdbResult r = RunAdb(AdbPrefix(serial) + "shell " + WrapArg(cmd), 20000, true);
            if (r.TimedOut)
            {
                rr.Message = "读取手机文件夹超时";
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
                string kind = m.Groups[1].Value;
                if (kind != "-" && kind != "d") continue;
                string name = m.Groups[3].Value;
                if (name.Length == 0 || name.StartsWith(".")) continue;
                long size = 0;
                long.TryParse(m.Groups[2].Value, out size);
                RemoteFileInfo f = new RemoteFileInfo();
                f.Name = name;
                f.Size = size;
                f.IsDir = kind == "d";
                rr.Files.Add(f);
            }
            rr.Files.Sort(delegate (RemoteFileInfo a, RemoteFileInfo b)
            {
                if (a.IsDir != b.IsDir) return a.IsDir ? -1 : 1;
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
            return PullFileFrom(serial, JoinRemotePath(DownloadRoot, remoteName), remoteName, remoteSize, localDir, onProgress, isCanceled);
        }

        public static TransferOutcome PullFileFrom(string serial, string remotePath, string localName, long remoteSize,
            string localDir, Action<int> onProgress, Func<bool> isCanceled)
        {
            TransferOutcome res = new TransferOutcome();
            if (string.IsNullOrEmpty(serial)) { res.Message = "没有已连接的设备"; return res; }
            if (string.IsNullOrEmpty(remotePath)) { res.Message = "远程路径为空"; return res; }
            if (string.IsNullOrEmpty(localName)) { res.Message = "文件名为空"; return res; }
            if (string.IsNullOrEmpty(localDir) || !Directory.Exists(localDir)) { res.Message = "本地文件夹不存在"; return res; }
            string finalPath = Path.Combine(localDir, localName);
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

        static long MeasureLocalDirectory(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return 0;
            long total = 0;
            try
            {
                foreach (string f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                {
                    try { total += new FileInfo(f).Length; } catch { }
                }
            }
            catch { }
            return total;
        }

        static void DeleteLocalDirectoryQuiet(string dir)
        {
            try { if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) Directory.Delete(dir, true); }
            catch { }
        }

        static void CopyDirectoryRecursive(string src, string dst)
        {
            Directory.CreateDirectory(dst);
            foreach (string file in Directory.GetFiles(src))
            {
                string target = Path.Combine(dst, Path.GetFileName(file));
                File.Copy(file, target, true);
            }
            foreach (string sub in Directory.GetDirectories(src))
                CopyDirectoryRecursive(sub, Path.Combine(dst, Path.GetFileName(sub)));
        }

        static void MeasureRemoteTree(string serial, string remoteDir, Func<bool> isCanceled, int depth,
            string relPrefix, List<string> relDirs, ref long total, ref int files, ref int dirs, ref string error)
        {
            if (isCanceled != null && isCanceled()) return;
            if (depth > 32) { if (error.Length == 0) error = "文件夹层级过深"; return; }
            RemoteListing l = ListDirectory(serial, remoteDir);
            if (!l.Ok) { if (error.Length == 0) error = l.Message; return; }
            foreach (RemoteFileInfo f in l.Files)
            {
                if (isCanceled != null && isCanceled()) return;
                if (f.IsDir)
                {
                    dirs++;
                    string rel = relPrefix.Length == 0 ? f.Name : relPrefix + "/" + f.Name;
                    if (relDirs != null) relDirs.Add(rel);
                    MeasureRemoteTree(serial, JoinRemotePath(remoteDir, f.Name), isCanceled, depth + 1, rel, relDirs, ref total, ref files, ref dirs, ref error);
                    if (error.Length > 0) return;
                }
                else
                {
                    files++;
                    total += f.Size;
                }
            }
        }

        public static TransferOutcome PullFolder(string serial, string remotePath, string folderName, long totalHint,
            string localDir, Action<int> onProgress, Func<bool> isCanceled)
        {
            TransferOutcome res = new TransferOutcome();
            if (string.IsNullOrEmpty(serial)) { res.Message = "没有已连接的设备"; return res; }
            if (string.IsNullOrEmpty(remotePath)) { res.Message = "远程路径为空"; return res; }
            if (string.IsNullOrEmpty(folderName)) { res.Message = "文件夹名为空"; return res; }
            if (string.IsNullOrEmpty(localDir) || !Directory.Exists(localDir)) { res.Message = "本地文件夹不存在"; return res; }
            string finalPath = Path.Combine(localDir, folderName);
            string tag = Guid.NewGuid().ToString("N").Substring(0, 12);
            string tempRoot = Path.Combine(localDir, ".scrcpy-pull-" + tag + ".tmp");
            Process p = null;
            StringBuilder so = new StringBuilder();
            StringBuilder se = new StringBuilder();
            try
            {
                if (onProgress != null) onProgress(0);
                long total = 0;
                int fileCount = 0, dirCount = 0;
                string treeError = "";
                List<string> relDirs = new List<string>();
                MeasureRemoteTree(serial, remotePath, isCanceled, 0, "", relDirs, ref total, ref fileCount, ref dirCount, ref treeError);
                if (isCanceled != null && isCanceled())
                {
                    res.Canceled = true;
                    res.Message = "已取消";
                    return res;
                }
                if (treeError.Length > 0) { res.Message = treeError; return res; }
                if (total <= 0 && totalHint > 0) total = totalHint;
                string args = AdbPrefix(serial) + "pull -a " + WrapArg(remotePath) + " " + WrapArg(tempRoot);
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
                    if (total > 0 && onProgress != null)
                    {
                        long cur = MeasureLocalDirectory(tempRoot);
                        int pct = (int)(cur * 100 / total);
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
                    DeleteLocalDirectoryQuiet(tempRoot);
                    res.Canceled = true;
                    res.Message = "已取消";
                    return res;
                }
                if (exit != 0 || !Directory.Exists(tempRoot))
                {
                    DeleteLocalDirectoryQuiet(tempRoot);
                    res.Message = PickAdbError(CleanAdbText(se.ToString() + "\n" + so.ToString()));
                    return res;
                }
                // adb pull copies files but may skip empty subdirectories; recreate them locally.
                foreach (string rel in relDirs)
                {
                    string localRel = rel.Replace('/', Path.DirectorySeparatorChar);
                    Directory.CreateDirectory(Path.Combine(tempRoot, localRel));
                }
                if (File.Exists(finalPath))
                {
                    DeleteLocalDirectoryQuiet(tempRoot);
                    res.Message = "目标位置已有同名文件：" + folderName;
                    return res;
                }
                if (Directory.Exists(finalPath))
                {
                    // Existing folder: merge contents, overwriting same-name files and keeping extra files.
                    CopyDirectoryRecursive(tempRoot, finalPath);
                    DeleteLocalDirectoryQuiet(tempRoot);
                }
                else
                {
                    Directory.Move(tempRoot, finalPath);
                }
                if (onProgress != null) onProgress(100);
                res.Ok = true;
                res.Message = "已取回文件夹（" + fileCount + " 个文件）";
                return res;
            }
            catch (Exception ex)
            {
                try { if (p != null && !p.HasExited) p.Kill(); } catch { }
                DeleteLocalDirectoryQuiet(tempRoot);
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

        // ---------------- network self-check ----------------

        static string MaskFromPrefix(int prefix)
        {
            if (prefix <= 0) return "0.0.0.0";
            if (prefix >= 32) return "255.255.255.255";
            uint mask = 0xFFFFFFFFu << (32 - prefix);
            byte[] b = new byte[] { (byte)(mask >> 24), (byte)(mask >> 16), (byte)(mask >> 8), (byte)mask };
            return new IPAddress(b).ToString();
        }

        static int PrefixFromMask(IPAddress mask)
        {
            if (mask == null) return -1;
            byte[] b = mask.GetAddressBytes();
            if (b.Length != 4) return -1;
            int bits = 0;
            foreach (byte v in b)
            {
                int x = v;
                while (x != 0)
                {
                    bits += (x & 1);
                    x >>= 1;
                }
            }
            return bits;
        }

        static uint IpToUInt(byte[] b)
        {
            return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | (uint)b[3];
        }

        static bool SameSubnet(string ipA, int prefix, string ipB)
        {
            IPAddress a, b;
            if (!IPAddress.TryParse(ipA, out a) || !IPAddress.TryParse(ipB, out b)) return false;
            byte[] ab = a.GetAddressBytes(), bb = b.GetAddressBytes();
            if (ab.Length != 4 || bb.Length != 4) return false;
            uint mask = prefix <= 0 ? 0u : (prefix >= 32 ? 0xFFFFFFFFu : (0xFFFFFFFFu << (32 - prefix)));
            return (IpToUInt(ab) & mask) == (IpToUInt(bb) & mask);
        }

        static string SubnetOf(string ip, int prefix)
        {
            IPAddress a;
            if (!IPAddress.TryParse(ip, out a)) return "";
            byte[] ab = a.GetAddressBytes();
            if (ab.Length != 4) return "";
            uint mask = prefix <= 0 ? 0u : (prefix >= 32 ? 0xFFFFFFFFu : (0xFFFFFFFFu << (32 - prefix)));
            uint net = IpToUInt(ab) & mask;
            byte[] nb = new byte[] { (byte)(net >> 24), (byte)(net >> 16), (byte)(net >> 8), (byte)net };
            return new IPAddress(nb).ToString() + "/" + prefix;
        }

        public static PcNetInfo GetPcNetInfo()
        {
            PcNetInfo best = new PcNetInfo();
            int bestScore = -1;
            NetworkInterface[] nics;
            try { nics = NetworkInterface.GetAllNetworkInterfaces(); }
            catch { return best; }
            foreach (NetworkInterface ni in nics)
            {
                try
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    IPInterfaceProperties props = ni.GetIPProperties();
                    bool hasGateway = false;
                    foreach (GatewayIPAddressInformation g in props.GatewayAddresses)
                        if (g.Address != null && g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any))
                            hasGateway = true;
                    int score = 0;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) score += 10;
                    if (hasGateway) score += 3;
                    foreach (UnicastIPAddressInformation ua in props.UnicastAddresses)
                    {
                        if (ua.Address == null || ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        string ip = ua.Address.ToString();
                        if (ip.StartsWith("127.") || ip.StartsWith("169.254.")) continue;
                        int prefix = 24;
                        try
                        {
                            IPAddress mask = ua.IPv4Mask;
                            int p = PrefixFromMask(mask);
                            if (p > 0 && p <= 32) prefix = p;
                        }
                        catch { }
                        if (score > bestScore)
                        {
                            bestScore = score;
                            best.Ok = true;
                            best.Adapter = ni.Name;
                            best.Ip = ip;
                            best.Prefix = prefix;
                            best.Mask = MaskFromPrefix(prefix);
                            best.Subnet = SubnetOf(ip, prefix);
                        }
                    }
                }
                catch { }
            }
            return best;
        }

        public static PhoneNetInfo GetPhoneWlanInfo(string serial)
        {
            PhoneNetInfo ph = new PhoneNetInfo();
            ph.Serial = serial ?? "";
            if (string.IsNullOrEmpty(serial)) return ph;
            ph.Source = "usb-adb";
            AdbResult r = RunAdb(AdbPrefix(serial) + "shell " + WrapArg("ip -4 addr show wlan0"), 6000, true);
            string text = r.Out ?? "";
            Match m = Regex.Match(text, @"inet\s+([0-9.]+)/([0-9]{1,2})");
            if (!m.Success && r.Ok)
            {
                AdbResult r2 = RunAdb(AdbPrefix(serial) + "shell " + WrapArg("ip -4 addr"), 6000, true);
                string text2 = r2.Out ?? "";
                foreach (string block in Regex.Split(text2, @"(?=^[0-9]+:\s)", RegexOptions.Multiline))
                {
                    if (block.IndexOf("wlan0", StringComparison.Ordinal) < 0) continue;
                    m = Regex.Match(block, @"inet\s+([0-9.]+)/([0-9]{1,2})");
                    if (m.Success) break;
                }
            }
            if (!m.Success) return ph;
            int prefix;
            if (!int.TryParse(m.Groups[2].Value, out prefix) || prefix <= 0 || prefix > 32) return ph;
            string ip = m.Groups[1].Value;
            IPAddress tmp;
            if (!IPAddress.TryParse(ip, out tmp)) return ph;
            ph.Ok = true;
            ph.Ip = ip;
            ph.Prefix = prefix;
            ph.Mask = MaskFromPrefix(prefix);
            ph.Subnet = SubnetOf(ip, prefix);
            return ph;
        }

        static bool PingHost(string ip, int timeoutMs)
        {
            try
            {
                using (Ping p = new Ping())
                {
                    PingReply reply = p.Send(ip, timeoutMs);
                    return reply != null && reply.Status == IPStatus.Success;
                }
            }
            catch { return false; }
        }

        public static NetworkDiagnosis DiagnoseWifiNetwork(string address)
        {
            NetworkDiagnosis d = new NetworkDiagnosis();
            string addr = NormalizeAddress(address);
            string host = ExtractHost(addr);
            d.TargetIp = host ?? "";
            d.Pc = GetPcNetInfo();
            d.Phone = new PhoneNetInfo();
            if (string.IsNullOrEmpty(host) || d.Pc == null || !d.Pc.Ok)
            {
                d.Kind = "no_pc_info";
                d.Title = "没读到电脑当前的 Wi-Fi 地址";
                d.ShortHint = "无线连接失败 · 没读到电脑 Wi-Fi 地址";
                d.Report = "没有读到电脑当前活动的 IPv4 地址/掩码，无法自动对比网段。\n\n处理建议：确认电脑已连接 Wi-Fi 后重试；着急用的话直接插 USB 直连。";
                return d;
            }
            string usbSerial = null;
            try { usbSerial = FindUsbSerial(); } catch { usbSerial = null; }
            bool usbSeen = !string.IsNullOrEmpty(usbSerial);
            PhoneNetInfo ph = usbSeen ? GetPhoneWlanInfo(usbSerial) : null;
            bool phoneKnown = ph != null && ph.Ok;
            if (phoneKnown) d.Phone = ph;
            else if (usbSeen) { d.Phone.Serial = usbSerial; d.Phone.Source = "usb-adb"; }
            else { d.Phone.Source = "target"; d.Phone.Ip = host; }
            d.PingOk = PingHost(host, 1200);
            bool cross = false, same = false;
            if (phoneKnown)
            {
                cross = !string.Equals(d.Pc.Subnet, ph.Subnet, StringComparison.Ordinal);
                same = !cross;
            }
            else if (!usbSeen)
            {
                same = SameSubnet(d.Pc.Ip, d.Pc.Prefix, host);
                cross = !same;
            }
            bool ipChanged = phoneKnown && !string.Equals(ph.Ip, host, StringComparison.Ordinal);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("电脑（" + (string.IsNullOrEmpty(d.Pc.Adapter) ? "活动网卡" : d.Pc.Adapter) + "）：" + d.Pc.Ip + "/" + d.Pc.Prefix);
            sb.AppendLine("掩码 " + d.Pc.Mask + " · 网段 " + d.Pc.Subnet);
            if (phoneKnown)
            {
                sb.AppendLine("手机（USB ADB 读取）：" + ph.Ip + "/" + ph.Prefix);
                sb.AppendLine("掩码 " + ph.Mask + " · 网段 " + ph.Subnet);
                if (ipChanged) sb.AppendLine("地址栏填写的是 " + host + "，和手机当前 Wi-Fi IP 不一致。");
            }
            else if (usbSeen)
            {
                sb.AppendLine("手机（USB ADB 读取）：没有读到 wlan0 的 IPv4 地址");
            }
            else
            {
                sb.AppendLine("手机：按地址栏目标 " + host + " 对比（未检测到 USB ADB，读不到手机掩码）");
            }
            sb.AppendLine("连通性：从电脑 ping " + host + (d.PingOk ? " 通" : " 不通"));
            sb.AppendLine();

            if (usbSeen && !phoneKnown)
            {
                d.Kind = "phone_wifi_off";
                d.Title = "手机当前没有可用的 Wi-Fi 地址";
                d.ShortHint = "手机未连 Wi-Fi 或没拿到 IP · 建议热点/USB";
                sb.Append("判断：手机没有连上 Wi-Fi，或没有拿到 IPv4 地址。\n\n");
                sb.Append("处理建议：先让手机连上 Wi-Fi；如果仍连不上，开手机热点让电脑连接，或直接用 USB 直连。");
            }
            else if (ipChanged)
            {
                d.Kind = "ip_changed";
                if (cross)
                {
                    d.Title = "手机 IP 已变化，且当前和电脑跨子网";
                    d.ShortHint = "手机 IP 已变：" + ph.Ip + " · 仍跨子网，建议热点/USB";
                    sb.Append("判断：地址栏填的是旧 IP；手机当前新 IP 和电脑仍不在同一网段。\n\n");
                    sb.Append("处理建议：把地址更新为手机当前的 IP:端口；如果新地址仍跨子网，请开手机热点让电脑连接，或直接用 USB 直连。");
                }
                else
                {
                    d.Title = "手机 IP 已变化";
                    d.ShortHint = "手机 IP 已变：" + ph.Ip + " · 请更新地址后重试";
                    sb.Append("判断：地址栏填的是旧 IP，手机当前 Wi-Fi IP 已经变化。\n\n");
                    sb.Append("处理建议：把地址改成手机当前的 IP:端口后重试；端口变了也可以点「探测」重新扫描。");
                }
            }
            else if (cross)
            {
                d.Kind = "cross_subnet";
                d.Title = "跨子网：电脑和手机不在同一网段";
                d.ShortHint = "跨子网/AP 隔离 · 建议开热点或 USB 直连";
                sb.Append("判断：两边不在同一子网（或目标地址不在电脑所在网段），所以无线调试连不上；这不是启动器或端口的问题。\n\n");
                sb.Append("处理建议：开手机热点让电脑连接后重试；或者直接用 USB 直连。");
            }
            else if (!d.PingOk)
            {
                d.Kind = "same_subnet_unreachable";
                d.Title = "同一网段，但 ping 不通";
                d.ShortHint = "同网段但 ping 不通 · 可能是 AP 隔离 · 建议热点/USB";
                sb.Append("判断：两边在同一网段，但电脑 ping 不通目标地址；可能是 AP/客户端隔离、手机离线或休眠。\n\n");
                sb.Append("处理建议：开手机热点让电脑连接后重试；或者直接用 USB 直连。");
            }
            else
            {
                d.Kind = "network_ok";
                d.Title = "网络能通，问题在无线调试端口或授权";
                d.ShortHint = "网络能通 · 请检查无线调试端口或手机授权弹窗";
                sb.Append("判断：电脑能 ping 通目标地址，网络本身没有问题。\n\n");
                sb.Append("处理建议：在手机「无线调试」页面确认开关和当前端口；可点「探测」重新扫描，或重新打开无线调试后再试。");
            }
            d.Report = sb.ToString().Trim();
            return d;
        }
    }
}
