using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace HZHouse
{
    internal static class ChildLog
    {
        public static string LogPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HZHouse", "HZHouse.log"); }
        }

        public static void Write(string msg)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
                File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + msg + "\r\n");
            }
            catch { }
        }
    }

    internal static class SessionInfo
    {
        [DllImport("kernel32.dll")]
        private static extern bool ProcessIdToSessionId(uint pid, out uint sessionId);
        [DllImport("kernel32.dll")]
        private static extern uint WTSGetActiveConsoleSessionId();

        public static uint CurrentSessionId
        {
            get { uint s; try { ProcessIdToSessionId((uint)Process.GetCurrentProcess().Id, out s); return s; } catch { return 0; } }
        }

        public static bool IsChildSession
        {
            get
            {
                try { return CurrentSessionId != WTSGetActiveConsoleSessionId(); } catch { return false; }
            }
        }
    }

    /// <summary>
    /// Mode: HZHouse.exe --browser chrome|edge [original shortcut args...]
    /// Chrome/Edge hand off to an existing browser process/profile. In the child session the
    /// host's Chrome already owns the default profile, so the click appears to do nothing.
    /// In the child session we launch Chromium with a separate profile; in the host session
    /// we run it exactly as the original shortcut did.
    /// </summary>
    internal static class BrowserLauncher
    {
        private static string FindBrowser(string kind)
        {
            List<string> candidates = new List<string>();
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (kind == "edge")
            {
                candidates.Add(Path.Combine(pf86, @"Microsoft\Edge\Application\msedge.exe"));
                candidates.Add(Path.Combine(pf, @"Microsoft\Edge\Application\msedge.exe"));
                candidates.Add(Path.Combine(local, @"Microsoft\Edge\Application\msedge.exe"));
            }
            else
            {
                candidates.Add(Path.Combine(pf, @"Google\Chrome\Application\chrome.exe"));
                candidates.Add(Path.Combine(pf86, @"Google\Chrome\Application\chrome.exe"));
                candidates.Add(Path.Combine(local, @"Google\Chrome\Application\chrome.exe"));
            }
            for (int i = 0; i < candidates.Count; i++) if (File.Exists(candidates[i])) return candidates[i];
            return null;
        }

        private static string Quote(string value)
        {
            if (value == null) return "\"\"";
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        public static int Run(string[] args)
        {
            try
            {
                string kind = args.Length > 1 ? args[1].ToLowerInvariant() : "chrome";
                string exe = FindBrowser(kind);
                if (exe == null)
                {
                    ChildLog.Write("browser launcher: " + kind + " not found");
                    return 2;
                }
                bool child = SessionInfo.IsChildSession;
                StringBuilder arguments = new StringBuilder();
                if (child)
                {
                    string prof = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HZHouse", "BrowserProfiles", kind == "edge" ? "edge" : "chrome");
                    try { Directory.CreateDirectory(prof); } catch { }
                    arguments.Append("--user-data-dir=").Append(Quote(prof)).Append(" --new-window --no-first-run --no-default-browser-check");
                }
                for (int i = 2; i < args.Length; i++)
                {
                    if (string.IsNullOrEmpty(args[i])) continue;
                    arguments.Append(' ').Append(args[i]);
                }
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exe;
                psi.Arguments = arguments.ToString();
                psi.UseShellExecute = false;
                psi.WorkingDirectory = Path.GetDirectoryName(exe);
                Process.Start(psi);
                ChildLog.Write("browser launcher: kind=" + kind + " childSession=" + child + " exe=" + exe + (child ? " profile=" + Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HZHouse", "BrowserProfiles", kind == "edge" ? "edge" : "chrome") : ""));
                return 0;
            }
            catch (Exception ex)
            {
                ChildLog.Write("browser launcher failed: " + ex);
                return 1;
            }
        }
    }

    /// <summary>
    /// Rewrites Chrome/Edge shortcuts (desktop, public desktop, pinned taskbar, Start menu)
    /// to start through HZHouse.exe --browser ... so the child session gets a separate
    /// browser profile. Original values are backed up and can be restored from the settings menu.
    /// </summary>
    internal static class ShortcutCompat
    {
        private const string BackupFile = "browser-shortcuts-backup.tsv";

        private static string BackupPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HZHouse", BackupFile); }
        }

        internal static string B64(string s)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(s ?? string.Empty));
        }

        internal static string UnB64(string s)
        {
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(s)); } catch { return string.Empty; }
        }

        private static List<string> GetShortcutRoots()
        {
            List<string> roots = new List<string>();
            try
            {
                roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
                roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory));
                roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"));
                roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Start Menu\Programs"));
                roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\Start Menu\Programs"));
            }
            catch { }
            return roots;
        }

        private static string KindOf(string target)
        {
            try
            {
                string name = Path.GetFileName(target ?? "").ToLowerInvariant();
                if (name == "chrome.exe") return "chrome";
                if (name == "msedge.exe") return "edge";
            }
            catch { }
            return null;
        }

        private static List<string> GetProtectedRoots()
        {
            List<string> roots = new List<string>();
            try
            {
                roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory));
                roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\Start Menu\Programs"));
            }
            catch { }
            return roots;
        }

        private static bool IsOldCompatTarget(string target)
        {
            try
            {
                return string.Equals(Path.GetFileName(target ?? ""), "HZHouse.exe", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(target, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static string KindFromArgs(string args)
        {
            args = args ?? "";
            if (args.IndexOf("--browser edge", StringComparison.OrdinalIgnoreCase) >= 0) return "edge";
            if (args.IndexOf("--browser chrome", StringComparison.OrdinalIgnoreCase) >= 0) return "chrome";
            return null;
        }

        private static Dictionary<string, string[]> LoadBackup()
        {
            Dictionary<string, string[]> map = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(BackupPath)) return map;
                string[] lines = File.ReadAllLines(BackupPath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string[] p = lines[i].Split('\t');
                    if (p.Length < 5) continue;
                    string path = UnB64(p[0]);
                    if (!string.IsNullOrEmpty(path)) map[path] = new string[] { UnB64(p[1]), UnB64(p[2]), UnB64(p[3]), UnB64(p[4]) };
                }
            }
            catch { }
            return map;
        }

        private static void SaveBackup(Dictionary<string, string[]> map)
        {
            try
            {
                if (map.Count == 0) { if (File.Exists(BackupPath)) File.Delete(BackupPath); return; }
                Directory.CreateDirectory(Path.GetDirectoryName(BackupPath));
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<string, string[]> kv in map)
                {
                    sb.Append(B64(kv.Key)).Append('\t').Append(B64(kv.Value[0])).Append('\t').Append(B64(kv.Value[1])).Append('\t').Append(B64(kv.Value[2])).Append('\t').Append(B64(kv.Value[3])).Append('\n');
                }
                File.WriteAllText(BackupPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex) { ChildLog.Write("save shortcut backup failed: " + ex.Message); }
        }

        public static bool BackupExists
        {
            get { try { return File.Exists(BackupPath); } catch { return false; } }
        }

        /// <summary>True when a browser shortcut under Public Desktop or the all-users Start Menu
        /// still needs to be rewritten (those files need administrator approval).</summary>
        public static bool NeedsElevation()
        {
            try
            {
                object shellObj = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic shell = shellObj;
                List<string> roots = GetProtectedRoots();
                for (int i = 0; i < roots.Count; i++)
                {
                    string root = roots[i];
                    if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
                    foreach (string f in Directory.GetFiles(root, "*.lnk", SearchOption.AllDirectories))
                    {
                        try
                        {
                            dynamic sc = shell.CreateShortcut(f);
                            string target = (string)sc.TargetPath;
                            if (KindOf(target) != null) return true;
                            if (IsOldCompatTarget(target)) return true;
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return false;
        }

        public static string Restore()
        {
            int restored = 0, failed = 0;
            try
            {
                if (!File.Exists(BackupPath)) return "没有需要恢复的浏览器快捷方式备份。";
                object shellObj = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic shell = shellObj;
                Dictionary<string, string[]> backup = LoadBackup();
                foreach (KeyValuePair<string, string[]> kv in backup)
                {
                    string path = kv.Key;
                    if (!File.Exists(path)) continue;
                    try
                    {
                        dynamic sc = shell.CreateShortcut(path);
                        sc.TargetPath = kv.Value[0];
                        sc.Arguments = kv.Value[1];
                        sc.WorkingDirectory = kv.Value[2];
                        sc.IconLocation = kv.Value[3];
                        sc.Save();
                        restored++;
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        ChildLog.Write("shortcut restore failed " + path + ": " + ex.Message);
                    }
                }
                if (failed == 0 && File.Exists(BackupPath)) File.Delete(BackupPath);
                ChildLog.Write("browser shortcuts restored: " + restored + " failed=" + failed);
                if (failed > 0) return "已恢复 " + restored + " 个；另有 " + failed + " 个公共快捷方式需要管理员权限才能恢复，请再以管理员身份恢复一次。";
                return "已恢复 " + restored + " 个浏览器快捷方式。";
            }
            catch (Exception ex)
            {
                ChildLog.Write("restore browser shortcuts failed: " + ex);
                return "恢复浏览器快捷方式失败: " + ex.Message;
            }
        }

        public static string Apply()
        {
            try
            {
                List<string> roots = GetShortcutRoots();
                List<string> links = new List<string>();
                for (int i = 0; i < roots.Count; i++)
                {
                    string root = roots[i];
                    if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
                    try
                    {
                        foreach (string f in Directory.GetFiles(root, "*.lnk", SearchOption.AllDirectories))
                        {
                            if (!links.Contains(f)) links.Add(f);
                        }
                    }
                    catch { }
                }
                object shellObj = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic shell = shellObj;
                Dictionary<string, string[]> backup = LoadBackup();
                int changed = 0, failed = 0;
                for (int i = 0; i < links.Count; i++)
                {
                    string link = links[i];
                    try
                    {
                        dynamic sc = shell.CreateShortcut(link);
                        string target = (string)sc.TargetPath;
                        string args = (string)sc.Arguments ?? "";
                        bool isBrowser = KindOf(target) != null;
                        bool isOld = IsOldCompatTarget(target);
                        if (!isBrowser && !isOld) continue;
                        if (string.Equals(target, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase) && args.IndexOf("--browser", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                        string kind = isBrowser ? KindOf(target) : KindFromArgs(args);
                        if (kind == null) continue;
                        string workDir = (string)sc.WorkingDirectory ?? "";
                        string icon = (string)sc.IconLocation ?? "";
                        if (!backup.ContainsKey(link))
                        {
                            backup[link] = new string[] { isBrowser ? target : "", isBrowser ? args : "", workDir, icon };
                        }
                        string originalArgs = backup[link][1] ?? "";
                        if (isBrowser && string.IsNullOrEmpty(originalArgs)) originalArgs = args;
                        if (string.IsNullOrEmpty(workDir)) workDir = isBrowser ? (Path.GetDirectoryName(target) ?? "") : "";
                        if (string.IsNullOrEmpty(icon)) icon = isBrowser ? (target + ",0") : "";
                        sc.TargetPath = Application.ExecutablePath;
                        sc.Arguments = ("--browser " + kind + " " + originalArgs).Trim();
                        sc.WorkingDirectory = workDir;
                        sc.IconLocation = icon;
                        sc.Save();
                        changed++;
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        ChildLog.Write("shortcut rewrite failed " + link + ": " + ex.Message);
                    }
                }
                if (changed > 0) SaveBackup(backup);
                ChildLog.Write("browser shortcuts rewritten: " + changed + " failed=" + failed);
                string msg = changed > 0 ? ("已为 " + changed + " 个 Chrome/Edge 快捷方式启用子会话兼容启动。") : "没有找到可改写的 Chrome/Edge 快捷方式。";
                if (failed > 0) msg += " 另有 " + failed + " 个公共快捷方式需要管理员权限。";
                return msg;
            }
            catch (Exception ex)
            {
                ChildLog.Write("apply browser shortcuts failed: " + ex);
                return "应用浏览器快捷方式兼容失败: " + ex.Message;
            }
        }
    }

    /// <summary>
    /// Optional compatibility for the UE4 game: writes windowed display settings into
    /// the game's UE4 GameUserSettings.ini (%LOCALAPPDATA%\...\Saved\Config\WindowsNoEditor) with a backup.
    /// </summary>
    internal static class GameCompat
    {
        public static string ConfigPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BNSR", "Saved", "Config", "WindowsNoEditor", "GameUserSettings.ini"); }
        }

        public static string BackupPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HZHouse", "game-backup", "GameUserSettings.ini"); }
        }

        public static string ApplyWindowed(int width, int height)
        {
            try
            {
                if (!File.Exists(ConfigPath)) return "未找到游戏配置文件（请先在主机上至少启动过一次游戏）：" + ConfigPath;
                try
                {
                    Process[] running = Process.GetProcessesByName("BNSR");
                    if (running.Length > 0)
                    {
                        string msg = "检测到游戏正在运行。请先关闭游戏，再应用窗口模式配置。";
                        return msg;
                    }
                }
                catch { }
                if (!File.Exists(BackupPath))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(BackupPath));
                    File.Copy(ConfigPath, BackupPath, true);
                }
                string[] lines = File.ReadAllLines(ConfigPath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    if (key == "FullscreenMode" || key == "LastConfirmedFullscreenMode" || key == "PreferredFullscreenMode") lines[i] = key + "=2";
                    else if (key == "ResolutionSizeX" || key == "LastUserConfirmedResolutionSizeX" || key == "DesiredScreenWidth") lines[i] = key + "=" + width;
                    else if (key == "ResolutionSizeY" || key == "LastUserConfirmedResolutionSizeY" || key == "DesiredScreenHeight") lines[i] = key + "=" + height;
                    else if (key == "WindowPosX" || key == "WindowPosY") lines[i] = key + "=-1";
                }
                File.WriteAllLines(ConfigPath, lines, new UTF8Encoding(false));
                ChildLog.Write("UE4 game config set windowed " + width + "x" + height + " (backup " + BackupPath + ")");
                return "已将游戏画面配置改为窗口模式 " + width + "×" + height + "（原配置已备份）。重新启动游戏后生效。";
            }
            catch (Exception ex)
            {
                ChildLog.Write("GameCompat apply failed: " + ex);
                return "修改游戏画面配置失败: " + ex.Message;
            }
        }

        public static string Restore()
        {
            try
            {
                if (!File.Exists(BackupPath)) return "没有游戏画面配置备份。";
                if (File.Exists(ConfigPath))
                {
                    try
                    {
                        if (Process.GetProcessesByName("BNSR").Length > 0) return "检测到游戏正在运行。请先关闭游戏，再恢复原始画面配置。";
                    }
                    catch { }
                }
                Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
                File.Copy(BackupPath, ConfigPath, true);
                File.Delete(BackupPath);
                ChildLog.Write("UE4 game config restored");
                return "已恢复游戏原始画面配置。重新启动游戏后生效。";
            }
            catch (Exception ex)
            {
                ChildLog.Write("GameCompat restore failed: " + ex);
                return "恢复游戏画面配置失败: " + ex.Message;
            }
        }

        public static bool HasBackup
        {
            get { try { return File.Exists(BackupPath); } catch { return false; } }
        }
    }

    /// <summary>
    /// Sets the "Run as administrator" bit (SLDF_RUNAS_USER, 0x2000 in the Shell Link
    /// header) on shortcuts that launch the game launcher. The launcher normally starts with the
    /// standard token while the game is elevated; the private server's proxy needs both
    /// at the same (elevated) level, otherwise the game starts but cannot reach the
    /// server. Original .lnk bytes are backed up and can be restored.
    /// </summary>
    internal static class GameLauncherCompat
    {
        private const uint RunAsFlag = 0x00002000;

        private static string BackupDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HZHouse", "game-launcher-backup"); }
        }

        private static string ManifestPath
        {
            get { return Path.Combine(BackupDir, "manifest.tsv"); }
        }

        public static bool BackupExists
        {
            get { try { return File.Exists(ManifestPath); } catch { return false; } }
        }

        private static List<string> Roots()
        {
            List<string> roots = new List<string>();
            try
            {
                roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
                roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory));
                roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"));
                roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Start Menu\Programs"));
                roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\Start Menu\Programs"));
            }
            catch { }
            return roots;
        }

        private static bool IsGameTarget(string target)
        {
            try
            {
                string name = Path.GetFileName(target ?? "");
                return name.IndexOf("neoplay", StringComparison.OrdinalIgnoreCase) >= 0
                    || string.Equals(name, "BNSR.exe", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static Dictionary<string, string> LoadManifest()
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(ManifestPath)) return map;
                foreach (string line in File.ReadAllLines(ManifestPath, Encoding.UTF8))
                {
                    string[] p = line.Split('\t');
                    if (p.Length < 2) continue;
                    string path = ShortcutCompat.UnB64(p[0]);
                    if (!string.IsNullOrEmpty(path)) map[path] = p[1];
                }
            }
            catch { }
            return map;
        }

        private static void SaveManifest(Dictionary<string, string> map)
        {
            try
            {
                if (map.Count == 0) { if (File.Exists(ManifestPath)) File.Delete(ManifestPath); return; }
                Directory.CreateDirectory(BackupDir);
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<string, string> kv in map) sb.Append(ShortcutCompat.B64(kv.Key)).Append('\t').Append(kv.Value).Append('\n');
                File.WriteAllText(ManifestPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex) { ChildLog.Write("save game launcher manifest failed: " + ex.Message); }
        }

        public static string Apply()
        {
            try
            {
                Dictionary<string, string> manifest = LoadManifest();
                object shellObj = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic shell = shellObj;
                int changed = 0, already = 0, failed = 0;
                foreach (string root in Roots())
                {
                    if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
                    string[] links;
                    try { links = Directory.GetFiles(root, "*.lnk", SearchOption.AllDirectories); } catch { continue; }
                    foreach (string link in links)
                    {
                        try
                        {
                            dynamic sc = shell.CreateShortcut(link);
                            string target = (string)sc.TargetPath;
                            if (!IsGameTarget(target)) continue;
                            byte[] bytes = File.ReadAllBytes(link);
                            if (bytes.Length < 0x18) continue;
                            if (BitConverter.ToUInt32(bytes, 0) != 0x0000004C) continue;
                            uint flags = BitConverter.ToUInt32(bytes, 0x14);
                            if ((flags & RunAsFlag) != 0) { already++; continue; }
                            if (!manifest.ContainsKey(link))
                            {
                                Directory.CreateDirectory(BackupDir);
                                string backupName = Guid.NewGuid().ToString("N") + ".lnk";
                                File.WriteAllBytes(Path.Combine(BackupDir, backupName), bytes);
                                manifest[link] = backupName;
                            }
                            byte[] updated = (byte[])bytes.Clone();
                            byte[] flagBytes = BitConverter.GetBytes(flags | RunAsFlag);
                            Array.Copy(flagBytes, 0, updated, 0x14, 4);
                            File.WriteAllBytes(link, updated);
                            changed++;
                            ChildLog.Write("game launcher RunAs set: " + link + " target=" + target);
                        }
                        catch (Exception ex)
                        {
                            failed++;
                            ChildLog.Write("game launcher RunAs failed " + link + ": " + ex.Message);
                        }
                    }
                }
                if (changed > 0 || manifest.Count > 0) SaveManifest(manifest);
                ChildLog.Write("game launcher compat: changed=" + changed + " already=" + already + " failed=" + failed);
                if (failed > 0) return "已设置 " + changed + " 个游戏启动器快捷方式为管理员运行；另有 " + failed + " 个因权限/占用未能修改。";
                if (changed > 0) return "已将 " + changed + " 个游戏启动器快捷方式设为“以管理员身份运行”。";
                if (already > 0) return "游戏启动器快捷方式已经是“以管理员身份运行”。";
                return "未找到游戏启动器快捷方式。";
            }
            catch (Exception ex)
            {
                ChildLog.Write("game launcher compat apply failed: " + ex);
                return "设置游戏启动器管理员运行失败: " + ex.Message;
            }
        }

        public static string Restore()
        {
            try
            {
                if (!File.Exists(ManifestPath)) return "没有游戏启动器快捷方式备份。";
                Dictionary<string, string> manifest = LoadManifest();
                int restored = 0, failed = 0;
                foreach (KeyValuePair<string, string> kv in manifest)
                {
                    string backup = Path.Combine(BackupDir, kv.Value);
                    if (!File.Exists(backup)) continue;
                    try
                    {
                        byte[] bytes = File.ReadAllBytes(backup);
                        File.WriteAllBytes(kv.Key, bytes);
                        restored++;
                        ChildLog.Write("game launcher restored: " + kv.Key);
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        ChildLog.Write("game launcher restore failed " + kv.Key + ": " + ex.Message);
                    }
                }
                if (failed == 0)
                {
                    foreach (KeyValuePair<string, string> kv in manifest) { try { File.Delete(Path.Combine(BackupDir, kv.Value)); } catch { } }
                    try { File.Delete(ManifestPath); } catch { }
                }
                return failed == 0 ? ("已恢复 " + restored + " 个游戏启动器快捷方式。") : ("已恢复 " + restored + " 个；" + failed + " 个未能恢复（可能被占用）。");
            }
            catch (Exception ex)
            {
                ChildLog.Write("game launcher compat restore failed: " + ex);
                return "恢复游戏启动器快捷方式失败: " + ex.Message;
            }
        }
    }

    internal sealed class ChildSettings
    {
        public int Width;
        public int Height;
        public bool Fit = true;
        public bool ChromeCompat = true;
        public bool HotkeyEnable = true;
        public bool GameElevate = true;
        public string HotkeyMode = "Alt+Shift+V";
        public string HotkeyShow = "Ctrl+Alt+Shift+H";
        public string HotkeyFull = "Ctrl+Alt+Shift+F";
        public string HotkeyDisconnect = "Ctrl+Alt+Shift+Q";
        public string CloseAction = "ask"; // 关闭主窗口：ask=每次询问 / tray=最小化到托盘 / exit=退出应用
        public string CloseViewerAction = "ask"; // 关闭虚拟桌面窗口：ask=每次询问 / minimize=最小化到通知栏 / disconnect=断开连接
        public int ChildVolume = 50; // 控制中心音量条对应的虚拟桌面音量（0-100，存最近一次设置值）
        public bool MouseBridge = true; // 游戏鼠标桥接（相对位移注入虚拟桌面里的助手）

        public static string FilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HZHouse", "settings.ini"); }
        }

        // 旧版数据目录（%LOCALAPPDATA%\OrbDeskChild）首次迁移到 HZHouse，保留用户的设置/密码/备份
        public static void MigrateLegacyData()
        {
            try
            {
                string oldDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OrbDeskChild");
                string newDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HZHouse");
                if (!Directory.Exists(oldDir)) return;
                if (File.Exists(Path.Combine(newDir, "settings.ini"))) return;
                Directory.CreateDirectory(newDir);
                foreach (string f in Directory.GetFiles(oldDir, "*", SearchOption.AllDirectories))
                {
                    try
                    {
                        string dst = Path.Combine(newDir, f.Substring(oldDir.Length + 1));
                        if (File.Exists(dst)) continue;
                        string dir = Path.GetDirectoryName(dst);
                        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                        File.Copy(f, dst, false);
                    }
                    catch { }
                }
                ChildLog.Write("legacy data migrated from OrbDeskChild to HZHouse");
            }
            catch { }
        }

        public static ChildSettings Load()
        {
            ChildSettings s = new ChildSettings();
            Rectangle scr = Screen.PrimaryScreen.Bounds;
            s.Width = scr.Width;
            s.Height = scr.Height;
            try
            {
                if (!File.Exists(FilePath)) return s;
                string[] lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    if (k == "width") { int w; if (int.TryParse(v, out w) && w >= 640 && w <= 7680) s.Width = w; }
                    else if (k == "height") { int h; if (int.TryParse(v, out h) && h >= 480 && h <= 4320) s.Height = h; }
                    else if (k == "fit") s.Fit = v != "0";
                    else if (k == "chromeCompat") s.ChromeCompat = v != "0";
                    else if (k == "hotkeyEnable") s.HotkeyEnable = v != "0";
                    else if (k == "gameElevate") s.GameElevate = v != "0";
                    else if (k == "hotkeyMode" && v.Length > 0) s.HotkeyMode = v;
                    else if (k == "hotkeyShow" && v.Length > 0) s.HotkeyShow = v;
                    else if (k == "hotkeyFull" && v.Length > 0) s.HotkeyFull = v;
                    else if (k == "hotkeyDisconnect" && v.Length > 0) s.HotkeyDisconnect = v;
                    else if (k == "closeAction" && v.Length > 0) s.CloseAction = v;
                else if (k == "closeViewerAction" && v.Length > 0) s.CloseViewerAction = v;
                else if (k == "childVolume" && v.Length > 0) { int cv; if (int.TryParse(v, out cv)) s.ChildVolume = Math.Max(0, Math.Min(100, cv)); }
                else if (k == "mouseBridge") s.MouseBridge = v != "0";

                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("width=" + Width);
                sb.AppendLine("height=" + Height);
                sb.AppendLine("fit=" + (Fit ? "1" : "0"));
                sb.AppendLine("chromeCompat=" + (ChromeCompat ? "1" : "0"));
                sb.AppendLine("hotkeyEnable=" + (HotkeyEnable ? "1" : "0"));
                sb.AppendLine("gameElevate=" + (GameElevate ? "1" : "0"));
                sb.AppendLine("hotkeyMode=" + (HotkeyMode ?? "Alt+Shift+V"));
                sb.AppendLine("hotkeyShow=" + (HotkeyShow ?? "Ctrl+Alt+Shift+H"));
                sb.AppendLine("hotkeyFull=" + (HotkeyFull ?? "Ctrl+Alt+Shift+F"));
                sb.AppendLine("hotkeyDisconnect=" + (HotkeyDisconnect ?? "Ctrl+Alt+Shift+Q"));
                sb.AppendLine("closeAction=" + (CloseAction ?? "ask"));
            sb.AppendLine("closeViewerAction=" + (CloseViewerAction ?? "ask"));
            sb.AppendLine("childVolume=" + ChildVolume);
            sb.AppendLine("mouseBridge=" + (MouseBridge ? "1" : "0"));
                File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
