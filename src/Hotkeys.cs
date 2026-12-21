using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace HZHouse
{
    // 一个全局快捷键：修饰键位与 RegisterHotKey 的 fsModifiers 一致（Alt=1, Ctrl=2, Shift=4, Win=8）。
    internal sealed class Hotkey
    {
        public uint Mods;
        public int Vk;

        public Hotkey() { }
        public Hotkey(uint mods, int vk) { Mods = mods; Vk = vk; }

        public Hotkey Clone() { return new Hotkey(Mods, Vk); }

        public override string ToString() { return HotkeyUtil.Format(this); }

        public override bool Equals(object obj)
        {
            Hotkey o = obj as Hotkey;
            return o != null && o.Mods == Mods && o.Vk == Vk;
        }

        public override int GetHashCode() { return ((int)Mods * 397) ^ Vk; }
    }

    internal static class HotkeyUtil
    {
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_WIN = 0x0008;
        public const uint MOD_NOREPEAT = 0x4000;

        public static Hotkey DefaultMode { get { return new Hotkey(MOD_ALT | MOD_SHIFT, 0x56); } }       // Alt+Shift+V
        public static Hotkey DefaultShow { get { return new Hotkey(MOD_ALT | MOD_CONTROL | MOD_SHIFT, 0x48); } } // Ctrl+Alt+Shift+H
        public static Hotkey DefaultFull { get { return new Hotkey(MOD_ALT | MOD_CONTROL | MOD_SHIFT, 0x46); } } // Ctrl+Alt+Shift+F
        public static Hotkey DefaultDisconnect { get { return new Hotkey(MOD_ALT | MOD_CONTROL | MOD_SHIFT, 0x51); } } // Ctrl+Alt+Shift+Q

        private static readonly Dictionary<int, string> VkNames = BuildVkNames();
        private static readonly Dictionary<string, int> NameVks = BuildNameVks();

        private static Dictionary<int, string> BuildVkNames()
        {
            Dictionary<int, string> d = new Dictionary<int, string>();
            for (int i = 0; i < 26; i++) d[0x41 + i] = ((char)('A' + i)).ToString();
            for (int i = 0; i < 10; i++) d[0x30 + i] = ((char)('0' + i)).ToString();
            for (int i = 1; i <= 24; i++) d[0x70 + i - 1] = "F" + i;
            d[0x20] = "Space"; d[0x09] = "Tab"; d[0x0D] = "Enter"; d[0x1B] = "Esc"; d[0x08] = "Backspace";
            d[0x2D] = "Insert"; d[0x2E] = "Delete"; d[0x24] = "Home"; d[0x23] = "End";
            d[0x21] = "PageUp"; d[0x22] = "PageDown"; d[0x25] = "Left"; d[0x26] = "Up"; d[0x27] = "Right"; d[0x28] = "Down";
            d[0x2C] = "PrintScreen"; d[0x13] = "Pause"; d[0x90] = "NumLock"; d[0x14] = "CapsLock"; d[0x91] = "ScrollLock";
            d[0xC0] = "`"; d[0xBD] = "-"; d[0xBB] = "="; d[0xDB] = "["; d[0xDD] = "]"; d[0xDC] = "\\";
            d[0xBA] = ";"; d[0xDE] = "'"; d[0xBC] = ","; d[0xBE] = "."; d[0xBF] = "/";
            d[0x6A] = "Num*"; d[0x6B] = "Num+"; d[0x6D] = "Num-"; d[0x6E] = "Num."; d[0x6F] = "Num/";
            return d;
        }

        private static Dictionary<string, int> BuildNameVks()
        {
            Dictionary<string, int> d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<int, string> kv in VkNames) d[kv.Value] = kv.Key;
            return d;
        }

        public static string KeyName(int vk)
        {
            string n;
            if (VkNames.TryGetValue(vk, out n)) return n;
            return "0x" + vk.ToString("X2");
        }

        public static string Format(Hotkey hk)
        {
            if (hk == null) return "";
            List<string> parts = new List<string>();
            if ((hk.Mods & MOD_CONTROL) != 0) parts.Add("Ctrl");
            if ((hk.Mods & MOD_ALT) != 0) parts.Add("Alt");
            if ((hk.Mods & MOD_SHIFT) != 0) parts.Add("Shift");
            if ((hk.Mods & MOD_WIN) != 0) parts.Add("Win");
            parts.Add(KeyName(hk.Vk));
            return string.Join("+", parts.ToArray());
        }

        public static bool TryParse(string text, out Hotkey hk)
        {
            hk = null;
            if (string.IsNullOrEmpty(text)) return false;
            string[] parts = text.Split(new char[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return false;
            uint mods = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i].Trim();
                if (i == parts.Length - 1)
                {
                    int vk;
                    if (!NameVks.TryGetValue(p, out vk))
                    {
                        if (p.Length == 1 && (p[0] == '+' || p[0] == '-')) { vk = p[0] == '+' ? 0x6B : 0xBD; }
                        else return false;
                    }
                    hk = new Hotkey(mods, vk);
                    return true;
                }
                if (string.Equals(p, "Ctrl", StringComparison.OrdinalIgnoreCase) || string.Equals(p, "Control", StringComparison.OrdinalIgnoreCase)) mods |= MOD_CONTROL;
                else if (string.Equals(p, "Alt", StringComparison.OrdinalIgnoreCase)) mods |= MOD_ALT;
                else if (string.Equals(p, "Shift", StringComparison.OrdinalIgnoreCase)) mods |= MOD_SHIFT;
                else if (string.Equals(p, "Win", StringComparison.OrdinalIgnoreCase)) mods |= MOD_WIN;
                else return false;
            }
            return false;
        }

        public static Hotkey ParseOr(string text, Hotkey fallback)
        {
            Hotkey hk;
            if (TryParse(text, out hk)) return hk;
            return fallback.Clone();
        }

        public static Hotkey FromKeys(Keys keyData)
        {
            int vk = (int)(keyData & Keys.KeyCode);
            if (vk == 0) return null;
            uint mods = 0;
            if ((keyData & Keys.Control) != 0) mods |= MOD_CONTROL;
            if ((keyData & Keys.Alt) != 0) mods |= MOD_ALT;
            if ((keyData & Keys.Shift) != 0) mods |= MOD_SHIFT;
            return new Hotkey(mods, vk);
        }

        public static bool IsModifierOnly(Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            return k == Keys.None || k == Keys.Menu || k == Keys.ControlKey || k == Keys.ShiftKey ||
                   k == Keys.LWin || k == Keys.RWin || k == Keys.LControlKey || k == Keys.RControlKey ||
                   k == Keys.LShiftKey || k == Keys.RShiftKey || k == Keys.LMenu || k == Keys.RMenu;
        }

        // 和 Windows 桌面/系统自带热键的重叠（这些组合即使 RegisterHotKey 返回成功也不安全）。
        public static string SystemConflictReason(Hotkey hk)
        {
            if (hk == null) return "无效组合键";
            if ((hk.Mods & MOD_WIN) != 0) return "含 Win 键（Win 组合键由 Windows 桌面占用）";
            string k = KeyName(hk.Vk);
            if (hk.Mods == (MOD_ALT) && hk.Vk == 0x09) return "Alt+Tab（切换窗口）";
            if (hk.Mods == (MOD_ALT | MOD_SHIFT) && hk.Vk == 0x09) return "Alt+Shift+Tab（反向切换窗口）";
            if (hk.Mods == (MOD_CONTROL | MOD_ALT) && hk.Vk == 0x09) return "Ctrl+Alt+Tab（窗口切换）";
            if (hk.Mods == MOD_ALT && hk.Vk == 0xF4) return "Alt+F4（关闭窗口）";
            if (hk.Mods == MOD_ALT && hk.Vk == 0x1B) return "Alt+Esc（切换窗口）";
            if (hk.Mods == MOD_CONTROL && hk.Vk == 0x1B) return "Ctrl+Esc（打开开始菜单）";
            if (hk.Mods == (MOD_CONTROL | MOD_SHIFT) && hk.Vk == 0x1B) return "Ctrl+Shift+Esc（任务管理器）";
            if (hk.Mods == MOD_ALT && hk.Vk == 0x20) return "Alt+Space（窗口菜单）";
            if (hk.Mods == MOD_ALT && hk.Vk == 0x2C) return "Alt+PrintScreen（截取当前窗口）";
            if (hk.Mods == 0 && hk.Vk == 0x2C) return "PrintScreen（截屏）";
            if (hk.Mods == (MOD_CONTROL | MOD_ALT) && hk.Vk == 0x2E) return "Ctrl+Alt+Del（安全注意序列）";
            if (hk.Mods == MOD_CONTROL && hk.Vk == 0x20) return "Ctrl+Space（输入法切换）";
            // 纯符号/F 键等默认不占用；其它 Win 键组合已在上面拦截。
            return null;
        }

        // 真正试着注册一下，看是否被其它程序占用（调用前本程序自己的同名热键必须先注销）。
        public static bool IsRegisterable(IntPtr hwnd, Hotkey hk)
        {
            if (hwnd == IntPtr.Zero || hk == null) return false;
            const int testId = 0x7A11;
            bool ok = Native.RegisterHotKey(hwnd, testId, hk.Mods | MOD_NOREPEAT, (uint)hk.Vk);
            if (ok) Native.UnregisterHotKey(hwnd, testId);
            return ok;
        }
    }
}
