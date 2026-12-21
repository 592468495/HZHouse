using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace HZHouse
{
    /// <summary>
    /// 游戏鼠标桥接：解决“虚拟桌面里的游戏视角到左右边界就停住”。
    /// 原理（与 RdpMouseBridge 相同）：主机端用 Raw Input 读取物理鼠标的原始相对位移，
    /// 通过本机 UDP 发给虚拟桌面（子会话）里的桥接助手；助手用 SendInput(MOVE) 注入相对位移，
    /// 游戏从相对输入里就能持续转视角，不再受“RDP 只发绝对位置、光标顶到桌面边缘”的限制。
    /// </summary>
    internal static class MouseBridgeSetup
    {
        public const int DeltaPort = 50947;
        public const int Magic = 0x524D4232;      // "RMB2" 主机 -> 助手：位移包 / ping
        public const int PongMagic = 0x524D4233;   // 助手 -> 主机：pong
        public const string TaskName = "HZHouseMouseBridge";
        public static string DataDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HZHouse"); }
        }
        public static string FlagPath { get { return Path.Combine(DataDir, "mouse-bridge.flag"); } }
        public static string TargetPath { get { return Path.Combine(DataDir, "mouse-bridge-target.txt"); } }

        public const string RunKeyName = "HZHouseMouseBridge";

        // 用户级开机启动项（HKCU Run，不需要管理员）：虚拟桌面子会话登录时 explorer 会启动它
        public static bool EnsureAutostart(string exe)
        {
            string want = "\"" + exe + "\" --mouse-bridge";
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", true))
                {
                    if (k == null) return false;
                    object cur = k.GetValue(RunKeyName);
                    if (cur != null && string.Equals(cur.ToString(), want, StringComparison.OrdinalIgnoreCase)) return false;
                    k.SetValue(RunKeyName, want, RegistryValueKind.String);
                    return true;
                }
            }
            catch (Exception ex) { ChildLog.Write("mouse bridge autostart failed: " + ex.Message); return false; }
        }

        public static bool RemoveAutostart()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", true))
                {
                    if (k == null) return false;
                    if (k.GetValue(RunKeyName) == null) return false;
                    k.DeleteValue(RunKeyName, false);
                    return true;
                }
            }
            catch (Exception ex) { ChildLog.Write("mouse bridge autostart remove failed: " + ex.Message); return false; }
        }

        public static bool IsInstalled(string exe)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", false))
                {
                    if (k == null) return false;
                    object cur = k.GetValue(RunKeyName);
                    string want = "\"" + exe + "\" --mouse-bridge";
                    return cur != null && string.Equals(cur.ToString(), want, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { return false; }
        }

        public static void RemoveLegacyTask()
        {
            try { RunSchtasks("/Delete /TN \"" + TaskName + "\" /F"); } catch { }
            try { RunSchtasks("/Delete /TN \"OrbDeskMouseBridge\" /F"); } catch { }
        }

        // 兼容旧版自启项名（OrbDeskMouseBridge）：清掉它，避免下次子会话登录又拉起旧路径
        public static void RemoveLegacyAutostart()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", true))
                {
                    if (k == null) return;
                    if (k.GetValue("OrbDeskMouseBridge") != null) k.DeleteValue("OrbDeskMouseBridge", false);
                }
            }
            catch { }
        }

        public static int CurrentSessionId
        {
            get { try { return Process.GetCurrentProcess().SessionId; } catch { return -1; } }
        }

        private static string RunSchtasks(string args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    string so = p.StandardOutput.ReadToEnd();
                    string se = p.StandardError.ReadToEnd();
                    p.WaitForExit(15000);
                    string r = (so + " " + se).Trim();
                    ChildLog.Write("schtasks " + args + " => exit=" + (p.HasExited ? p.ExitCode.ToString() : "timeout") + " " + r);
                    return r;
                }
            }
            catch (Exception ex)
            {
                ChildLog.Write("schtasks failed: " + ex.Message);
                return ex.Message;
            }
        }

        private static void RunTaskInSession(int sid)
        {
            try
            {
                object svc = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
                if (svc == null) { ChildLog.Write("mouse bridge RunEx: Schedule.Service unavailable"); return; }
                Type st = svc.GetType();
                st.InvokeMember("Connect", BindingFlags.InvokeMethod, null, svc, null);
                object folder = st.InvokeMember("GetFolder", BindingFlags.InvokeMethod, null, svc, new object[] { "\\" });
                object task = folder.GetType().InvokeMember("GetTask", BindingFlags.InvokeMethod, null, folder, new object[] { TaskName });
                object started = null;
                try
                {
                    started = task.GetType().InvokeMember("RunEx", BindingFlags.InvokeMethod, null, task, new object[] { "", 0, sid });
                }
                catch
                {
                    started = task.GetType().InvokeMember("RunEx", BindingFlags.InvokeMethod, null, task, new object[] { "", 0, sid, null });
                }
                ChildLog.Write("mouse bridge RunEx ok session=" + sid);
            }
            catch (Exception ex)
            {
                ChildLog.Write("mouse bridge RunEx failed session=" + sid + ": " + ex.Message);
            }
        }

        // --install-mouse-bridge / --uninstall-mouse-bridge：由本程序以管理员身份（UAC）启动
        public static int Setup(string action)
        {
            try
            {
                if (action == "install")
                {
                    string exe = Process.GetCurrentProcess().MainModule.FileName;
                    EnsureAutostart(exe);
                    RemoveLegacyTask();
                    ChildLog.Write("mouse bridge install: autostart ensured exe=" + exe);
                    return 0;
                }
                if (action == "legacy-unused")
                {
                    string exe = Process.GetCurrentProcess().MainModule.FileName;
                    int hint = 0;
                    try
                    {
                        if (File.Exists(TargetPath))
                        {
                            string[] lines = File.ReadAllLines(TargetPath, Encoding.UTF8);
                            if (lines.Length > 0 && lines[0].Trim().Length > 0) exe = lines[0].Trim();
                            if (lines.Length > 1) int.TryParse(lines[1].Trim(), out hint);
                        }
                    }
                    catch { }
                    string tr = "\"" + exe + "\" --mouse-bridge";
                    string args = "/Create /TN \"" + TaskName + "\" /TR \"" + tr.Replace("\"", "\\\"") + "\" /SC ONLOGON /RL HIGHEST /IT /F";
                    RunSchtasks(args);
                    // 自检：任务是否真的创建成功
                    bool ok = false;
                    try
                    {
                        string q = RunSchtasks("/Query /TN \"" + TaskName + "\"");
                        ok = q.IndexOf("HZHouseMouseBridge", StringComparison.OrdinalIgnoreCase) >= 0 && File.Exists("C:\\Windows\\System32\\schtasks.exe");
                    }
                    catch { }
                    try { Directory.CreateDirectory(DataDir); File.WriteAllText(FlagPath, exe, new UTF8Encoding(false)); } catch { ChildLog.Write("mouse bridge: write flag failed"); }
                    // 找到当前正在运行的虚拟桌面（子会话）并立刻在里面启动助手；找不到就等它登录（最多 ~15 秒）
                    int sid = 0;
                    try
                    {
                        uint c;
                        for (int i = 0; i < 30; i++)
                        {
                            try { if (Native.WTSGetChildSessionId(out c) && c != 0 && c != 0xFFFFFFFFu && (int)c != CurrentSessionId && (int)c != 0) { sid = (int)c; break; } }
                            catch { }
                            Thread.Sleep(500);
                            if (i == 0) { /* 第一次没找到就继续等，连接中的子会话马上就会出现 */ }
                        }
                    }
                    catch { }
                    if (sid == 0 && hint != 0 && hint != CurrentSessionId) sid = hint;
                    if (sid != 0) RunTaskInSession(sid);
                    ChildLog.Write("mouse bridge installed exe=" + exe + " session=" + sid + " ok=" + ok);
                    return 0;
                }
                if (action == "uninstall")
                {
                    RemoveAutostart();
                    RemoveLegacyTask();
                    try { File.Delete(FlagPath); } catch { }
                    try { File.Delete(TargetPath); } catch { }
                    ChildLog.Write("mouse bridge uninstalled");
                    return 0;
                }
            }
            catch (Exception ex)
            {
                ChildLog.Write("mouse bridge setup failed: " + ex.Message);
                return 1;
            }
            return 0;
        }
    }

    // 主机端（本程序）：Raw Input 采集 + UDP 发送
    internal sealed class MouseBridgeHost : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RAWINPUTDEVICE { public ushort UsagePage; public ushort Usage; public uint Flags; public IntPtr Target; }
        [StructLayout(LayoutKind.Sequential)]
        private struct RAWINPUTHEADER { public uint Type; public uint Size; public IntPtr Device; public IntPtr WParam; }
        [StructLayout(LayoutKind.Sequential)]
        private struct RAWMOUSE { public ushort Flags; public ushort Pad; public uint Buttons; public uint RawButtons; public int LastX; public int LastY; public uint ExtraInfo; }
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] devices, uint numDevices, uint size);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetRawInputData(IntPtr hRawInput, uint command, IntPtr data, ref uint size, uint headerSize);
        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint period);
        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint period);
        private const uint RID_INPUT = 0x10000003;
        private const uint RIDEV_INPUTSINK = 0x00000100;
        private const ushort HID_USAGE_PAGE_GENERIC = 0x01;
        private const ushort HID_USAGE_GENERIC_MOUSE = 0x02;
        private const ushort MOUSE_MOVE_ABSOLUTE = 0x01;

        public Func<bool> ShouldForward;
        public Action<string> OnStatus; // 仅状态变化时回调（日志）
        private IntPtr _hwnd;
        private IntPtr _buf;
        private int _bufSize;
        private int _accX, _accY;
        private volatile bool _disposed;
        private UdpClient _udp;
        private Thread _thread;
        private int _tick;
        private string _lastStatus = "";
        private long _sentPackets;
        private long _sentDeltas;

        public long SentPackets { get { return Interlocked.Read(ref _sentPackets); } }
        public long SentDeltas { get { return Interlocked.Read(ref _sentDeltas); } }

        public void Attach(IntPtr hwnd)
        {
            _hwnd = hwnd;
            if (hwnd == IntPtr.Zero) return;
            try
            {
                RAWINPUTDEVICE[] devs = new RAWINPUTDEVICE[1];
                devs[0].UsagePage = HID_USAGE_PAGE_GENERIC;
                devs[0].Usage = HID_USAGE_GENERIC_MOUSE;
                devs[0].Flags = RIDEV_INPUTSINK;
                devs[0].Target = hwnd;
                bool ok = RegisterRawInputDevices(devs, 1, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE)));
                if (!ok) Status("mouse bridge: raw input register failed err=" + Marshal.GetLastWin32Error());
            }
            catch (Exception ex) { Status("mouse bridge: raw input register exception " + ex.Message); }
            Start();
        }

        private void Start()
        {
            if (_thread != null) return;
            _udp = new UdpClient();
            try { _udp.Connect(new IPEndPoint(IPAddress.Loopback, MouseBridgeSetup.DeltaPort)); } catch { }
            _thread = new Thread(Loop);
            _thread.IsBackground = true;
            _thread.Name = "mouse-bridge-send";
            _thread.Start();
        }

        private void Status(string s)
        {
            if (s == _lastStatus) return;
            _lastStatus = s;
            try { if (OnStatus != null) OnStatus(s); else ChildLog.Write(s); } catch { }
        }

        // 由 ChildForm.WndProc 在 WM_INPUT 时调用
        public void OnRawInput(IntPtr lParam)
        {
            if (_disposed || _hwnd == IntPtr.Zero) return;
            try
            {
                uint hdr = (uint)Marshal.SizeOf(typeof(RAWINPUTHEADER));
                uint size = 0;
                GetRawInputData(lParam, RID_INPUT, IntPtr.Zero, ref size, hdr);
                if (size == 0 || size > 256) return;
                if (_buf == IntPtr.Zero || _bufSize < (int)size)
                {
                    if (_buf != IntPtr.Zero) Marshal.FreeHGlobal(_buf);
                    _bufSize = Math.Max((int)size, 128);
                    _buf = Marshal.AllocHGlobal(_bufSize);
                }
                uint read = GetRawInputData(lParam, RID_INPUT, _buf, ref size, hdr);
                if (read != size) return;
                RAWINPUTHEADER header = (RAWINPUTHEADER)Marshal.PtrToStructure(_buf, typeof(RAWINPUTHEADER));
                if (header.Type != 0) return; // RIM_TYPEMOUSE
                RAWMOUSE mo = (RAWMOUSE)Marshal.PtrToStructure(IntPtr.Add(_buf, (int)hdr), typeof(RAWMOUSE));
                if ((mo.Flags & MOUSE_MOVE_ABSOLUTE) != 0) return; // 触摸/数位板/绝对设备忽略
                int dx = mo.LastX, dy = mo.LastY;
                if (dx == 0 && dy == 0) return;
                if (ShouldForward == null || !ShouldForward()) return;
                Interlocked.Add(ref _accX, dx);
                Interlocked.Add(ref _accY, dy);
            }
            catch { }
        }

        private void Loop()
        {
            try { timeBeginPeriod(1); } catch { }
            try
            {
                while (!_disposed)
                {
                    int dx = Interlocked.Exchange(ref _accX, 0);
                    int dy = Interlocked.Exchange(ref _accY, 0);
                    if (dx != 0 || dy != 0) SendDelta(dx, dy);
                    if (_tick++ % 400 == 0) SendPing(); // 约 2 秒一次
                    DrainReplies();
                    Thread.Sleep(5);
                }
            }
            catch { }
            try { timeEndPeriod(1); } catch { }
        }

        private void SendDelta(int dx, int dy)
        {
            try
            {
                if (_udp == null) return;
                byte[] p = new byte[12];
                Buffer.BlockCopy(BitConverter.GetBytes(MouseBridgeSetup.Magic), 0, p, 0, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(dx), 0, p, 4, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(dy), 0, p, 8, 4);
                _udp.Send(p, p.Length);
                Interlocked.Increment(ref _sentPackets);
                Interlocked.Add(ref _sentDeltas, 1);
                if (_lastStatus.IndexOf("alive", StringComparison.Ordinal) < 0) { /* pong 未到前不刷状态 */ }
            }
            catch (Exception ex)
            {
                Status("mouse bridge: send failed (" + ex.Message + ")");
            }
        }

        private void SendPing()
        {
            try
            {
                if (_udp == null) return;
                byte[] p = new byte[12];
                Buffer.BlockCopy(BitConverter.GetBytes(MouseBridgeSetup.Magic), 0, p, 0, 4);
                _udp.Send(p, p.Length);
            }
            catch { }
        }

        private void DrainReplies()
        {
            try
            {
                if (_udp == null) return;
                int guard = 0;
                while (_udp.Available > 0 && guard++ < 8)
                {
                    IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                    byte[] r = _udp.Receive(ref ep);
                    if (r == null || r.Length < 16) continue;
                    if (BitConverter.ToInt32(r, 0) != MouseBridgeSetup.PongMagic) continue;
                    int pid = BitConverter.ToInt32(r, 4);
                    int sid = BitConverter.ToInt32(r, 8);
                    int elev = BitConverter.ToInt32(r, 12);
                    Status("mouse bridge: helper alive pid=" + pid + " session=" + sid + " elevated=" + (elev != 0));
                }
            }
            catch { }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { if (_udp != null) _udp.Close(); } catch { }
            try { if (_buf != IntPtr.Zero) { Marshal.FreeHGlobal(_buf); _buf = IntPtr.Zero; } } catch { }
        }
    }

    // 子会话（虚拟桌面）里的桥接助手：接收主机发来的相对位移并用 SendInput 注入当前会话
    internal static class MouseBridgeHelper
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT { public int Dx; public int Dy; public uint MouseData; public uint Flags; public uint Time; public IntPtr ExtraInfo; }
        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT { public uint Type; public MOUSEINPUT Mouse; }
        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint n, INPUT[] inputs, int size);
        [DllImport("kernel32.dll")]
        private static extern uint WTSGetActiveConsoleSessionId();
        private const uint INPUT_MOUSE = 0;
        private const uint MOUSEEVENTF_MOVE = 0x0001;

        public static int Run()
        {
            try
            {
                int sid = Process.GetCurrentProcess().SessionId;
                if ((uint)sid == WTSGetActiveConsoleSessionId())
                {
                    // 只在 RDP 子会话（虚拟桌面）里工作；在主机控制台会话里启动的直接退出
                    ChildLog.Write("mouse bridge helper: console session " + sid + ", exit");
                    return 0;
                }
                bool elevated = false;
                try { elevated = new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator); } catch { }
                if (!elevated)
                {
                    // 游戏以管理员运行时，注入相对位移需要同等权限：用 runas 重新以管理员启动自己
                    try
                    {
                        ProcessStartInfo psi = new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "--mouse-bridge");
                        psi.UseShellExecute = true;
                        psi.Verb = "runas";
                        psi.WindowStyle = ProcessWindowStyle.Hidden;
                        Process.Start(psi);
                        ChildLog.Write("mouse bridge helper: requested elevation (session=" + sid + ")");
                    }
                    catch (Exception ex) { ChildLog.Write("mouse bridge helper: elevation canceled/failed: " + ex.Message); }
                    return 0;
                }
                bool created;
                Mutex mtx = new Mutex(true, "Local\\HZHouseMouseBridge_" + sid, out created);
                if (!created) { ChildLog.Write("mouse bridge helper: already running in session " + sid); return 0; }
                UdpClient udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, MouseBridgeSetup.DeltaPort));
                ChildLog.Write("mouse bridge helper started pid=" + Process.GetCurrentProcess().Id + " session=" + sid);
                byte[] buf = new byte[64];
                EndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                INPUT[] input = new INPUT[1];
                while (true)
                {
                    int n;
                    try { n = udp.Client.ReceiveFrom(buf, ref remote); }
                    catch { Thread.Sleep(30); continue; }
                    if (n < 12) continue;
                    if (BitConverter.ToInt32(buf, 0) != MouseBridgeSetup.Magic) continue;
                    int dx = BitConverter.ToInt32(buf, 4);
                    int dy = BitConverter.ToInt32(buf, 8);
                    if (dx == 0 && dy == 0)
                    {
                        try
                        {
                            byte[] pong = new byte[16];
                            Buffer.BlockCopy(BitConverter.GetBytes(MouseBridgeSetup.PongMagic), 0, pong, 0, 4);
                            Buffer.BlockCopy(BitConverter.GetBytes(Process.GetCurrentProcess().Id), 0, pong, 4, 4);
                            Buffer.BlockCopy(BitConverter.GetBytes(sid), 0, pong, 8, 4);
                            Buffer.BlockCopy(BitConverter.GetBytes(1), 0, pong, 12, 4);
                            udp.Send(pong, pong.Length, (IPEndPoint)remote);
                        }
                        catch { }
                        continue;
                    }
                    input[0] = new INPUT();
                    input[0].Type = INPUT_MOUSE;
                    input[0].Mouse.Dx = dx;
                    input[0].Mouse.Dy = dy;
                    input[0].Mouse.Flags = MOUSEEVENTF_MOVE;
                    input[0].Mouse.ExtraInfo = IntPtr.Zero;
                    try { SendInput(1, input, Marshal.SizeOf(typeof(INPUT))); } catch { }
                }
            }
            catch (Exception ex)
            {
                ChildLog.Write("mouse bridge helper failed: " + ex.Message);
                return 1;
            }
        }
    }
}
