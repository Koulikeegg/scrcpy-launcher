using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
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
            AdbResult res = new AdbResult();
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(AdbExe, args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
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
