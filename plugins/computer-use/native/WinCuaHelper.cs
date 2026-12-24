// Native Windows UIAutomation-first Computer Use Helper (WinCuaHelper.exe).
// Compiles cleanly with built-in .NET Framework 4.x csc.exe (C# 5 syntax, zero external SDK/NuGet).
// Features: UIAutomation tree + ref actions, DPI-aware screen/window JPEG capture, Win32 SendInput
// mouse & Unicode/CJK keyboard, password-manager blocklist, physical Esc emergency kill-switch,
// and SetThreadExecutionState keep-awake companion mode.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Automation;
using System.Windows.Forms;

namespace AntigravityWinCua
{
    internal static class NativeMethods
    {
        public const int WH_KEYBOARD_LL = 13;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int VK_ESCAPE = 0x1B;
        public const uint DESKTOP_SWITCHDESKTOP = 0x0100;
        public const int DWMWA_CLOAKED = 14;

        public const uint ES_CONTINUOUS = 0x80000000;
        public const uint ES_SYSTEM_REQUIRED = 0x00000001;
        public const uint ES_DISPLAY_REQUIRED = 0x00000002;

        public const int SW_HIDE = 0;
        public const int SW_RESTORE = 9;
        public const int SW_MINIMIZE = 6;
        public const int SW_SHOW = 5;

        public const uint INPUT_MOUSE = 0;
        public const uint INPUT_KEYBOARD = 1;

        public const uint MOUSEEVENTF_MOVE = 0x0001;
        public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        public const uint MOUSEEVENTF_LEFTUP = 0x0004;
        public const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        public const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        public const uint MOUSEEVENTF_WHEEL = 0x0800;
        public const uint MOUSEEVENTF_HWHEEL = 0x01000;

        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const uint KEYEVENTF_UNICODE = 0x0004;

        public static readonly IntPtr CUA_EVENT_MAGIC = new IntPtr(0x41474355); // "AGCU"

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion
        {
            [FieldOffset(0)]
            public MOUSEINPUT mi;
            [FieldOffset(0)]
            public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public int mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSG
        {
            public IntPtr hwnd;
            public uint message;
            public IntPtr wParam;
            public IntPtr lParam;
            public uint time;
            public int pt_x;
            public int pt_y;
        }

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr OpenInputDesktop(uint dwFlags, bool fInherit, uint dwDesiredAccess);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool CloseDesktop(IntPtr hDesktop);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

        [DllImport("user32.dll")]
        public static extern bool TranslateMessage(ref MSG lpMsg);

        [DllImport("user32.dll")]
        public static extern IntPtr DispatchMessage(ref MSG lpMsg);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("kernel32.dll")]
        public static extern uint SetThreadExecutionState(uint esFlags);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);
    }

    internal sealed class CancelManager
    {
        public static readonly CancelManager Shared = new CancelManager();

        private readonly object _sync = new object();
        private bool _cancelled;
        private long _cancelledAtMs;
        private bool _hookActive;
        private NativeMethods.LowLevelKeyboardProc _hookDelegate;
        private IntPtr _hookHandle = IntPtr.Zero;

        public bool IsCancelled
        {
            get { lock (_sync) { return _cancelled; } }
        }

        public long CancelledAtMs
        {
            get { lock (_sync) { return _cancelledAtMs; } }
        }

        public bool HookActive
        {
            get { lock (_sync) { return _hookActive; } }
        }

        public void TriggerCancel()
        {
            lock (_sync)
            {
                _cancelled = true;
                _cancelledAtMs = CurrentUnixMs();
            }
        }

        public void Reset()
        {
            lock (_sync)
            {
                _cancelled = false;
                _cancelledAtMs = 0;
            }
        }

        public void StartEscHookThread()
        {
            Thread t = new Thread(delegate()
            {
                _hookDelegate = new NativeMethods.LowLevelKeyboardProc(HookCallback);
                IntPtr hMod = NativeMethods.GetModuleHandle(null);
                _hookHandle = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _hookDelegate, hMod, 0);
                if (_hookHandle != IntPtr.Zero)
                {
                    lock (_sync) { _hookActive = true; }
                    NativeMethods.MSG msg;
                    while (NativeMethods.GetMessage(out msg, IntPtr.Zero, 0, 0) > 0)
                    {
                        NativeMethods.TranslateMessage(ref msg);
                        NativeMethods.DispatchMessage(ref msg);
                    }
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN)
                {
                    NativeMethods.KBDLLHOOKSTRUCT info = (NativeMethods.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.KBDLLHOOKSTRUCT));
                    if (info.vkCode == NativeMethods.VK_ESCAPE && info.dwExtraInfo != NativeMethods.CUA_EVENT_MAGIC)
                    {
                        TriggerCancel();
                    }
                }
            }
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        public static long CurrentUnixMs()
        {
            DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            return (long)(DateTime.UtcNow - epoch).TotalMilliseconds;
        }
    }

    internal sealed class AxCachedRef
    {
        public AutomationElement Element;
        public int Pid;
        public string Role;
        public string ProcessName;
        public Rectangle Bounds;
    }

    internal sealed class AxRefStore
    {
        public static readonly AxRefStore Shared = new AxRefStore();
        private readonly object _sync = new object();
        private readonly Dictionary<string, AxCachedRef> _refs = new Dictionary<string, AxCachedRef>();
        private int _counter;

        public void Reset()
        {
            lock (_sync)
            {
                _refs.Clear();
                _counter = 0;
            }
        }

        public string Put(AutomationElement elem, int pid, string role, string procName, Rectangle bounds)
        {
            lock (_sync)
            {
                _counter += 1;
                string id = "e" + _counter.ToString(CultureInfo.InvariantCulture);
                AxCachedRef entry = new AxCachedRef();
                entry.Element = elem;
                entry.Pid = pid;
                entry.Role = role;
                entry.ProcessName = procName;
                entry.Bounds = bounds;
                _refs[id] = entry;
                return id;
            }
        }

        public AxCachedRef Get(string id)
        {
            lock (_sync)
            {
                AxCachedRef val;
                if (_refs.TryGetValue(id ?? "", out val)) return val;
                return null;
            }
        }
    }

    internal sealed class WindowEntry
    {
        public long WindowId;
        public IntPtr Hwnd;
        public int Pid;
        public string App;
        public string Title;
        public bool Frontmost;
        public bool Minimized;
        public Rectangle Bounds;
    }

    internal static class Program
    {
        private static readonly HashSet<string> BlockedProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "1password",
            "bitwarden",
            "keepass",
            "keepassxc",
            "credentialuibroker",
            "consent",
            "logonui"
        };

        private static readonly HashSet<string> BlockedLaunchApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "cmd", "cmd.exe", "powershell", "powershell.exe", "pwsh", "pwsh.exe",
            "wt", "wt.exe", "wscript", "wscript.exe", "cscript", "cscript.exe",
            "mshta", "mshta.exe", "regedit", "regedit.exe", "rundll32", "rundll32.exe",
            "msiexec", "msiexec.exe", "wsl", "wsl.exe", "bash", "bash.exe",
            "1password", "bitwarden", "keepass", "keepassxc"
        };

        private static readonly HashSet<string> InteractiveRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "AXButton", "AXTextField", "AXTextArea", "AXCheckBox", "AXRadioButton",
            "AXComboBox", "AXMenuItem", "AXMenuBarItem", "AXLink", "AXSlider",
            "AXTab", "AXListItem", "AXRow", "AXCell", "AXSplitButton", "AXTreeItem"
        };

        private static JavaScriptSerializer CreateSerializer()
        {
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            return ser;
        }

        private static void WriteJsonLine(object obj)
        {
            JavaScriptSerializer ser = CreateSerializer();
            string json = ser.Serialize(obj);
            Console.Out.WriteLine(json);
            Console.Out.Flush();
        }

        private static int RunKeepAwakeLoop(int parentPid)
        {
            uint flags = NativeMethods.ES_CONTINUOUS | NativeMethods.ES_SYSTEM_REQUIRED | NativeMethods.ES_DISPLAY_REQUIRED;
            NativeMethods.SetThreadExecutionState(flags);
            try
            {
                while (true)
                {
                    if (parentPid > 0)
                    {
                        try
                        {
                            Process p = Process.GetProcessById(parentPid);
                            if (p.HasExited) break;
                        }
                        catch
                        {
                            break;
                        }
                    }
                    Thread.Sleep(5000);
                    NativeMethods.SetThreadExecutionState(flags);
                }
            }
            finally
            {
                NativeMethods.SetThreadExecutionState(NativeMethods.ES_CONTINUOUS);
            }
            return 0;
        }

        private static bool IsWorkstationLocked()
        {
            IntPtr hDesk = NativeMethods.OpenInputDesktop(0, false, NativeMethods.DESKTOP_SWITCHDESKTOP);
            if (hDesk == IntPtr.Zero)
            {
                return true;
            }
            NativeMethods.CloseDesktop(hDesk);
            return false;
        }

        private static string GetWindowTitle(IntPtr hWnd)
        {
            int len = NativeMethods.GetWindowTextLength(hWnd);
            if (len <= 0) return "";
            StringBuilder sb = new StringBuilder(len + 2);
            NativeMethods.GetWindowText(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        private static string SafeProcessName(int pid)
        {
            try
            {
                return Process.GetProcessById(pid).ProcessName;
            }
            catch
            {
                return "unknown";
            }
        }

        private static bool IsWindowCloaked(IntPtr hWnd)
        {
            int cloaked = 0;
            int hr = NativeMethods.DwmGetWindowAttribute(hWnd, NativeMethods.DWMWA_CLOAKED, out cloaked, sizeof(int));
            return hr == 0 && cloaked != 0;
        }

        private static List<WindowEntry> CollectWindows(bool onScreenOnly, string appFilter)
        {
            List<WindowEntry> list = new List<WindowEntry>();
            IntPtr fg = NativeMethods.GetForegroundWindow();
            string filter = (appFilter ?? "").Trim();

            NativeMethods.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!NativeMethods.IsWindowVisible(hWnd)) return true;
                if (IsWindowCloaked(hWnd)) return true;

                bool iconic = NativeMethods.IsIconic(hWnd);
                if (onScreenOnly && iconic) return true;

                NativeMethods.RECT rc;
                if (!NativeMethods.GetWindowRect(hWnd, out rc)) return true;
                int w = rc.Right - rc.Left;
                int h = rc.Bottom - rc.Top;
                if (onScreenOnly && (w < 24 || h < 24)) return true;

                string title = GetWindowTitle(hWnd);
                uint pidU = 0;
                NativeMethods.GetWindowThreadProcessId(hWnd, out pidU);
                int pid = (int)pidU;
                string procName = SafeProcessName(pid);

                if (BlockedProcesses.Contains(procName)) return true;
                if (string.IsNullOrEmpty(title) && string.Equals(procName, "explorer", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (!string.IsNullOrEmpty(filter))
                {
                    bool hitApp = procName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
                    bool hitTitle = title.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!hitApp && !hitTitle) return true;
                }

                WindowEntry entry = new WindowEntry();
                entry.WindowId = hWnd.ToInt64();
                entry.Hwnd = hWnd;
                entry.Pid = pid;
                entry.App = procName;
                entry.Title = title;
                entry.Frontmost = (hWnd == fg);
                entry.Minimized = iconic;
                entry.Bounds = new Rectangle(rc.Left, rc.Top, Math.Max(0, w), Math.Max(0, h));
                list.Add(entry);
                return true;
            }, IntPtr.Zero);

            return list;
        }

        private static Dictionary<string, object> CheckCancelGuard()
        {
            if (!CancelManager.Shared.IsCancelled) return null;
            Dictionary<string, object> res = new Dictionary<string, object>();
            res["ok"] = false;
            res["cancelled"] = true;
            res["cancelledAtMs"] = CancelManager.Shared.CancelledAtMs;
            res["error"] = "Emergency stop triggered by physical Esc key. Call cua_status(reset_cancel=true) only after explicit user re-authorization.";
            return res;
        }

        private static bool GetBool(Dictionary<string, object> p, string key, bool defVal)
        {
            if (p == null || !p.ContainsKey(key) || p[key] == null) return defVal;
            if (p[key] is bool) return (bool)p[key];
            bool parsed;
            if (bool.TryParse(p[key].ToString(), out parsed)) return parsed;
            return defVal;
        }

        private static int GetInt(Dictionary<string, object> p, string key, int defVal)
        {
            if (p == null || !p.ContainsKey(key) || p[key] == null) return defVal;
            try { return Convert.ToInt32(p[key], CultureInfo.InvariantCulture); }
            catch { return defVal; }
        }

        private static long GetLong(Dictionary<string, object> p, string key, long defVal)
        {
            if (p == null || !p.ContainsKey(key) || p[key] == null) return defVal;
            try { return Convert.ToInt64(p[key], CultureInfo.InvariantCulture); }
            catch { return defVal; }
        }

        private static double GetDouble(Dictionary<string, object> p, string key, double defVal)
        {
            if (p == null || !p.ContainsKey(key) || p[key] == null) return defVal;
            try { return Convert.ToDouble(p[key], CultureInfo.InvariantCulture); }
            catch { return defVal; }
        }

        private static string GetStr(Dictionary<string, object> p, string key, string defVal)
        {
            if (p == null || !p.ContainsKey(key) || p[key] == null) return defVal;
            return p[key].ToString();
        }

        private static Dictionary<string, object> HandleStatus(Dictionary<string, object> p)
        {
            if (GetBool(p, "reset_cancel", false))
            {
                CancelManager.Shared.Reset();
            }

            bool locked = IsWorkstationLocked();
            Rectangle bounds = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.Bounds : new Rectangle(0, 0, 1920, 1080);
            IntPtr fg = NativeMethods.GetForegroundWindow();
            uint fgPidU = 0;
            if (fg != IntPtr.Zero) NativeMethods.GetWindowThreadProcessId(fg, out fgPidU);
            string fgApp = fgPidU > 0 ? SafeProcessName((int)fgPidU) : "";
            string fgTitle = fg != IntPtr.Zero ? GetWindowTitle(fg) : "";

            Dictionary<string, object> perms = new Dictionary<string, object>();
            perms["accessibility"] = true;
            perms["screenRecording"] = !locked;
            perms["secureInputActive"] = locked;

            Dictionary<string, object> disp = new Dictionary<string, object>();
            disp["count"] = Screen.AllScreens != null ? Screen.AllScreens.Length : 1;
            disp["width"] = bounds.Width;
            disp["height"] = bounds.Height;
            disp["asleep"] = false;
            disp["screenLocked"] = locked;

            Dictionary<string, object> res = new Dictionary<string, object>();
            res["ok"] = true;
            res["platform"] = "win32";
            res["permissions"] = perms;
            res["display"] = disp;
            res["frontmostApp"] = fgApp;
            res["frontmostTitle"] = fgTitle;
            res["frontmostPid"] = (int)fgPidU;
            res["cancelled"] = CancelManager.Shared.IsCancelled;
            res["escTapActive"] = CancelManager.Shared.HookActive;
            return res;
        }

        private static Dictionary<string, object> HandleListWindows(Dictionary<string, object> p)
        {
            Dictionary<string, object> cancelled = CheckCancelGuard();
            if (cancelled != null) return cancelled;

            bool onScreenOnly = GetBool(p, "on_screen_only", true);
            string appFilter = GetStr(p, "app", "");
            List<WindowEntry> wins = CollectWindows(onScreenOnly, appFilter);
            List<Dictionary<string, object>> items = new List<Dictionary<string, object>>();

            foreach (WindowEntry w in wins)
            {
                Dictionary<string, object> b = new Dictionary<string, object>();
                b["x"] = w.Bounds.X;
                b["y"] = w.Bounds.Y;
                b["w"] = w.Bounds.Width;
                b["h"] = w.Bounds.Height;

                Dictionary<string, object> item = new Dictionary<string, object>();
                item["windowId"] = w.WindowId;
                item["pid"] = w.Pid;
                item["app"] = w.App;
                item["bundleId"] = w.App + ".exe";
                item["title"] = w.Title;
                item["frontmost"] = w.Frontmost;
                item["bounds"] = b;
                items.Add(item);
            }

            Dictionary<string, object> res = new Dictionary<string, object>();
            res["ok"] = true;
            res["count"] = items.Count;
            res["windows"] = items;
            return res;
        }

        private static WindowEntry ResolveTargetWindow(Dictionary<string, object> p)
        {
            long winId = GetLong(p, "window_id", 0);
            int targetPid = GetInt(p, "pid", 0);
            string appName = GetStr(p, "app", "").Trim();
            string bundleId = GetStr(p, "bundle_id", "").Trim();
            if (string.IsNullOrEmpty(appName) && !string.IsNullOrEmpty(bundleId))
            {
                appName = bundleId.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                    ? bundleId.Substring(0, bundleId.Length - 4)
                    : bundleId;
            }

            List<WindowEntry> all = CollectWindows(false, "");
            if (winId != 0)
            {
                foreach (WindowEntry w in all)
                {
                    if (w.WindowId == winId) return w;
                }
            }
            if (targetPid > 0)
            {
                foreach (WindowEntry w in all)
                {
                    if (w.Pid == targetPid) return w;
                }
            }
            if (!string.IsNullOrEmpty(appName))
            {
                foreach (WindowEntry w in all)
                {
                    if (w.App.IndexOf(appName, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        w.Title.IndexOf(appName, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return w;
                    }
                }
            }
            foreach (WindowEntry w in all)
            {
                if (w.Frontmost) return w;
            }
            return all.Count > 0 ? all[0] : null;
        }

        private static string MapControlTypeToAxRole(ControlType ct)
        {
            if (ct == null) return "AXUnknown";
            if (ct == ControlType.Button) return "AXButton";
            if (ct == ControlType.Edit) return "AXTextField";
            if (ct == ControlType.Document) return "AXTextArea";
            if (ct == ControlType.CheckBox) return "AXCheckBox";
            if (ct == ControlType.RadioButton) return "AXRadioButton";
            if (ct == ControlType.ComboBox) return "AXComboBox";
            if (ct == ControlType.MenuItem) return "AXMenuItem";
            if (ct == ControlType.MenuBar) return "AXMenuBar";
            if (ct == ControlType.Menu) return "AXMenu";
            if (ct == ControlType.Hyperlink) return "AXLink";
            if (ct == ControlType.Slider) return "AXSlider";
            if (ct == ControlType.TabItem) return "AXTab";
            if (ct == ControlType.Tab) return "AXTabGroup";
            if (ct == ControlType.ListItem) return "AXListItem";
            if (ct == ControlType.List) return "AXList";
            if (ct == ControlType.DataItem) return "AXRow";
            if (ct == ControlType.TreeItem) return "AXTreeItem";
            if (ct == ControlType.Window) return "AXWindow";
            if (ct == ControlType.Pane || ct == ControlType.Group) return "AXGroup";
            if (ct == ControlType.ToolBar) return "AXToolbar";
            if (ct == ControlType.Text) return "AXStaticText";
            string prog = ct.ProgrammaticName ?? "ControlType.Custom";
            int dot = prog.IndexOf('.');
            return "AX" + (dot >= 0 ? prog.Substring(dot + 1) : prog);
        }

        private static Dictionary<string, object> HandleAxTree(Dictionary<string, object> p)
        {
            Dictionary<string, object> cancelled = CheckCancelGuard();
            if (cancelled != null) return cancelled;

            WindowEntry target = ResolveTargetWindow(p);
            if (target == null || target.Hwnd == IntPtr.Zero)
            {
                Dictionary<string, object> err = new Dictionary<string, object>();
                err["ok"] = false;
                err["error"] = "No matching visible desktop window found.";
                return err;
            }
            if (BlockedProcesses.Contains(target.App))
            {
                Dictionary<string, object> err = new Dictionary<string, object>();
                err["ok"] = false;
                err["error"] = "Refused: target application is a protected credential/security window.";
                return err;
            }

            int maxDepth = Math.Max(2, Math.Min(14, GetInt(p, "max_depth", 8)));
            int maxNodes = Math.Max(20, Math.Min(400, GetInt(p, "max_nodes", 200)));
            bool interactiveOnly = GetBool(p, "interactive_only", true);
            string search = GetStr(p, "search", "").Trim();

            AutomationElement root;
            try
            {
                root = AutomationElement.FromHandle(target.Hwnd);
            }
            catch (Exception ex)
            {
                Dictionary<string, object> err = new Dictionary<string, object>();
                err["ok"] = false;
                err["error"] = "UIAutomation root lookup failed: " + ex.Message;
                return err;
            }

            AxRefStore.Shared.Reset();
            List<Dictionary<string, object>> nodes = new List<Dictionary<string, object>>();
            bool truncated = false;

            WalkUiaNode(root, 0, maxDepth, maxNodes, interactiveOnly, search, target.Pid, target.App, nodes, ref truncated);

            Dictionary<string, object> res = new Dictionary<string, object>();
            res["ok"] = true;
            res["app"] = target.App;
            res["bundleId"] = target.App + ".exe";
            res["pid"] = target.Pid;
            res["windowId"] = target.WindowId;
            res["windowTitle"] = target.Title;
            res["nodeCount"] = nodes.Count;
            res["truncated"] = truncated;
            res["nodes"] = nodes;
            return res;
        }

        private static void WalkUiaNode(
            AutomationElement elem,
            int depth,
            int maxDepth,
            int maxNodes,
            bool interactiveOnly,
            string search,
            int pid,
            string procName,
            List<Dictionary<string, object>> nodes,
            ref bool truncated)
        {
            if (elem == null || depth > maxDepth) return;
            if (nodes.Count >= maxNodes)
            {
                truncated = true;
                return;
            }

            string role = "AXUnknown";
            string name = "";
            string helpText = "";
            string valStr = "";
            bool enabled = true;
            bool focused = false;
            bool isPassword = false;
            Rectangle rect = Rectangle.Empty;
            List<string> actions = new List<string>();

            try
            {
                AutomationElement.AutomationElementInformation cur = elem.Current;
                role = MapControlTypeToAxRole(cur.ControlType);
                name = cur.Name ?? "";
                helpText = cur.HelpText ?? "";
                enabled = cur.IsEnabled;
                focused = cur.HasKeyboardFocus;
                isPassword = cur.IsPassword;
                if (isPassword) role = "AXSecureTextField";

                System.Windows.Rect r = cur.BoundingRectangle;
                if (!r.IsEmpty && !double.IsInfinity(r.Width) && !double.IsInfinity(r.Height) && r.Width > 0 && r.Height > 0)
                {
                    rect = new Rectangle((int)Math.Round(r.X), (int)Math.Round(r.Y), (int)Math.Round(r.Width), (int)Math.Round(r.Height));
                }

                object patObj;
                if (elem.TryGetCurrentPattern(InvokePattern.Pattern, out patObj)) actions.Add("AXPress");
                if (elem.TryGetCurrentPattern(TogglePattern.Pattern, out patObj)) actions.Add("AXPress");
                if (elem.TryGetCurrentPattern(SelectionItemPattern.Pattern, out patObj)) actions.Add("AXPress");
                if (elem.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out patObj)) actions.Add("AXShowMenu");
                if (elem.TryGetCurrentPattern(ValuePattern.Pattern, out patObj))
                {
                    actions.Add("AXSetValue");
                    if (!isPassword)
                    {
                        try { valStr = ((ValuePattern)patObj).Current.Value ?? ""; }
                        catch { }
                    }
                }
            }
            catch
            {
                return;
            }

            bool isInteractive = InteractiveRoles.Contains(role) || actions.Count > 0 || focused;
            bool hasKeyText = (role == "AXStaticText" && !string.IsNullOrEmpty(name) && name.Length <= 160);
            bool includeNode = depth > 0 && (!interactiveOnly || isInteractive || hasKeyText);

            if (includeNode && !string.IsNullOrEmpty(search))
            {
                string hay = (role + " " + name + " " + helpText + " " + valStr);
                if (hay.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    includeNode = false;
                }
            }

            if (includeNode)
            {
                string refId = AxRefStore.Shared.Put(elem, pid, role, procName, rect);
                Dictionary<string, object> node = new Dictionary<string, object>();
                node["ref"] = refId;
                node["role"] = role;
                node["depth"] = depth;
                if (!string.IsNullOrEmpty(name)) node["title"] = name;
                if (!string.IsNullOrEmpty(helpText)) node["desc"] = helpText;
                if (!string.IsNullOrEmpty(valStr)) node["value"] = valStr.Length > 200 ? valStr.Substring(0, 200) : valStr;
                node["enabled"] = enabled;
                node["focused"] = focused;
                if (rect.Width > 0 && rect.Height > 0)
                {
                    Dictionary<string, object> f = new Dictionary<string, object>();
                    f["x"] = rect.X;
                    f["y"] = rect.Y;
                    f["w"] = rect.Width;
                    f["h"] = rect.Height;
                    node["frame"] = f;
                }
                if (actions.Count > 0) node["actions"] = actions;
                nodes.Add(node);
            }

            if (depth >= maxDepth) return;

            AutomationElement child = null;
            try { child = TreeWalker.ControlViewWalker.GetFirstChild(elem); }
            catch { child = null; }

            while (child != null)
            {
                if (nodes.Count >= maxNodes)
                {
                    truncated = true;
                    return;
                }
                WalkUiaNode(child, depth + 1, maxDepth, maxNodes, interactiveOnly, search, pid, procName, nodes, ref truncated);
                try { child = TreeWalker.ControlViewWalker.GetNextSibling(child); }
                catch { child = null; }
            }
        }

        private static void PerformMouseClickAt(int x, int y, string kind)
        {
            NativeMethods.SetCursorPos(x, y);
            Thread.Sleep(15);
            if (kind == "right_click")
            {
                SendMouseFlags(NativeMethods.MOUSEEVENTF_RIGHTDOWN);
                SendMouseFlags(NativeMethods.MOUSEEVENTF_RIGHTUP);
            }
            else if (kind == "double_click")
            {
                SendMouseFlags(NativeMethods.MOUSEEVENTF_LEFTDOWN);
                SendMouseFlags(NativeMethods.MOUSEEVENTF_LEFTUP);
                Thread.Sleep(45);
                SendMouseFlags(NativeMethods.MOUSEEVENTF_LEFTDOWN);
                SendMouseFlags(NativeMethods.MOUSEEVENTF_LEFTUP);
            }
            else
            {
                SendMouseFlags(NativeMethods.MOUSEEVENTF_LEFTDOWN);
                SendMouseFlags(NativeMethods.MOUSEEVENTF_LEFTUP);
            }
        }

        private static void SendMouseFlags(uint flags, int mouseData = 0)
        {
            NativeMethods.INPUT[] inputs = new NativeMethods.INPUT[1];
            inputs[0].type = NativeMethods.INPUT_MOUSE;
            inputs[0].U.mi.dwFlags = flags;
            inputs[0].U.mi.mouseData = mouseData;
            inputs[0].U.mi.dwExtraInfo = NativeMethods.CUA_EVENT_MAGIC;
            NativeMethods.SendInput(1, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        private static Dictionary<string, object> HandleAct(Dictionary<string, object> p)
        {
            Dictionary<string, object> cancelled = CheckCancelGuard();
            if (cancelled != null) return cancelled;

            string refId = GetStr(p, "ref", "").Trim();
            string action = GetStr(p, "action", "press").Trim().ToLowerInvariant();
            string val = GetStr(p, "value", "");
            bool fallbackClick = GetBool(p, "fallback_click", true);

            AxCachedRef entry = AxRefStore.Shared.Get(refId);
            if (entry == null || entry.Element == null)
            {
                Dictionary<string, object> err = new Dictionary<string, object>();
                err["ok"] = false;
                err["error"] = "Unknown or expired element ref '" + refId + "'. Run cua_ax_tree first.";
                return err;
            }
            if (BlockedProcesses.Contains(entry.ProcessName))
            {
                Dictionary<string, object> err = new Dictionary<string, object>();
                err["ok"] = false;
                err["error"] = "Refused: cannot interact with protected security process.";
                return err;
            }

            Rectangle rect = entry.Bounds;
            try
            {
                System.Windows.Rect live = entry.Element.Current.BoundingRectangle;
                if (!live.IsEmpty && live.Width > 0 && live.Height > 0)
                {
                    rect = new Rectangle((int)Math.Round(live.X), (int)Math.Round(live.Y), (int)Math.Round(live.Width), (int)Math.Round(live.Height));
                }
            }
            catch { }

            int cx = rect.X + rect.Width / 2;
            int cy = rect.Y + rect.Height / 2;

            try
            {
                if (action == "click_center" || action == "double_click" || action == "right_click")
                {
                    if (rect.Width <= 0 || rect.Height <= 0)
                    {
                        Dictionary<string, object> err = new Dictionary<string, object>();
                        err["ok"] = false;
                        err["error"] = "Element has no on-screen bounds for coordinate click.";
                        return err;
                    }
                    PerformMouseClickAt(cx, cy, action);
                    Dictionary<string, object> okClick = new Dictionary<string, object>();
                    okClick["ok"] = true;
                    okClick["ref"] = refId;
                    okClick["action"] = action;
                    okClick["x"] = cx;
                    okClick["y"] = cy;
                    return okClick;
                }

                if (action == "focus" || action == "raise")
                {
                    entry.Element.SetFocus();
                    Dictionary<string, object> okF = new Dictionary<string, object>();
                    okF["ok"] = true;
                    okF["ref"] = refId;
                    okF["action"] = action;
                    return okF;
                }

                if (action == "set_value")
                {
                    object vpObj;
                    if (entry.Element.TryGetCurrentPattern(ValuePattern.Pattern, out vpObj))
                    {
                        ((ValuePattern)vpObj).SetValue(val);
                    }
                    else if (rect.Width > 0 && rect.Height > 0)
                    {
                        PerformMouseClickAt(cx, cy, "click");
                        Thread.Sleep(40);
                        SendHotkeyCombo("ctrl+a");
                        Thread.Sleep(25);
                        TypeTextWithPasteFallback(val, true, false);
                    }
                    else
                    {
                        Dictionary<string, object> err = new Dictionary<string, object>();
                        err["ok"] = false;
                        err["error"] = "Element does not support ValuePattern and has no clickable bounds.";
                        return err;
                    }
                    Dictionary<string, object> okV = new Dictionary<string, object>();
                    okV["ok"] = true;
                    okV["ref"] = refId;
                    okV["action"] = "set_value";
                    return okV;
                }

                // press / confirm / show_menu
                object pat;
                if (action == "show_menu" && entry.Element.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out pat))
                {
                    ExpandCollapsePattern ecp = (ExpandCollapsePattern)pat;
                    if (ecp.Current.ExpandCollapseState == ExpandCollapseState.Collapsed) ecp.Expand();
                    else ecp.Collapse();
                }
                else if (entry.Element.TryGetCurrentPattern(InvokePattern.Pattern, out pat))
                {
                    ((InvokePattern)pat).Invoke();
                }
                else if (entry.Element.TryGetCurrentPattern(TogglePattern.Pattern, out pat))
                {
                    ((TogglePattern)pat).Toggle();
                }
                else if (entry.Element.TryGetCurrentPattern(SelectionItemPattern.Pattern, out pat))
                {
                    ((SelectionItemPattern)pat).Select();
                }
                else if (entry.Element.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out pat))
                {
                    ((ExpandCollapsePattern)pat).Expand();
                }
                else if (fallbackClick && rect.Width > 0 && rect.Height > 0)
                {
                    PerformMouseClickAt(cx, cy, "click");
                }
                else
                {
                    Dictionary<string, object> err = new Dictionary<string, object>();
                    err["ok"] = false;
                    err["error"] = "Element does not support UIA Invoke/Toggle/Selection and fallback_click is disabled.";
                    return err;
                }

                Dictionary<string, object> okRes = new Dictionary<string, object>();
                okRes["ok"] = true;
                okRes["ref"] = refId;
                okRes["action"] = action;
                return okRes;
            }
            catch (Exception ex)
            {
                if (fallbackClick && rect.Width > 0 && rect.Height > 0)
                {
                    PerformMouseClickAt(cx, cy, "click");
                    Dictionary<string, object> okFb = new Dictionary<string, object>();
                    okFb["ok"] = true;
                    okFb["ref"] = refId;
                    okFb["action"] = "fallback_click";
                    okFb["x"] = cx;
                    okFb["y"] = cy;
                    return okFb;
                }
                Dictionary<string, object> err = new Dictionary<string, object>();
                err["ok"] = false;
                err["error"] = "UIA action failed: " + ex.Message;
                return err;
            }
        }

        private static Dictionary<string, object> HandleMouse(Dictionary<string, object> p)
        {
            Dictionary<string, object> cancelled = CheckCancelGuard();
            if (cancelled != null) return cancelled;

            string action = GetStr(p, "action", "click").Trim().ToLowerInvariant();
            int x = (int)Math.Round(GetDouble(p, "x", Cursor.Position.X));
            int y = (int)Math.Round(GetDouble(p, "y", Cursor.Position.Y));

            if (action == "move")
            {
                NativeMethods.SetCursorPos(x, y);
            }
            else if (action == "click" || action == "double_click" || action == "right_click")
            {
                PerformMouseClickAt(x, y, action);
            }
            else if (action == "drag")
            {
                int toX = (int)Math.Round(GetDouble(p, "to_x", x));
                int toY = (int)Math.Round(GetDouble(p, "to_y", y));
                NativeMethods.SetCursorPos(x, y);
                Thread.Sleep(20);
                SendMouseFlags(NativeMethods.MOUSEEVENTF_LEFTDOWN);
                int steps = 10;
                for (int i = 1; i <= steps; i++)
                {
                    int ix = x + (toX - x) * i / steps;
                    int iy = y + (toY - y) * i / steps;
                    NativeMethods.SetCursorPos(ix, iy);
                    Thread.Sleep(12);
                }
                SendMouseFlags(NativeMethods.MOUSEEVENTF_LEFTUP);
            }
            else if (action == "scroll")
            {
                if (p != null && (p.ContainsKey("x") || p.ContainsKey("y")))
                {
                    NativeMethods.SetCursorPos(x, y);
                }
                int dy = GetInt(p, "dy", -3);
                int dx = GetInt(p, "dx", 0);
                if (dy != 0) SendMouseFlags(NativeMethods.MOUSEEVENTF_WHEEL, dy * 120);
                if (dx != 0) SendMouseFlags(NativeMethods.MOUSEEVENTF_HWHEEL, dx * 120);
            }
            else
            {
                Dictionary<string, object> err = new Dictionary<string, object>();
                err["ok"] = false;
                err["error"] = "Unsupported mouse action: " + action;
                return err;
            }

            Dictionary<string, object> res = new Dictionary<string, object>();
            res["ok"] = true;
            res["action"] = action;
            res["x"] = x;
            res["y"] = y;
            return res;
        }

        private static void SendVirtualKey(ushort vk, bool keyUp)
        {
            NativeMethods.INPUT[] inputs = new NativeMethods.INPUT[1];
            inputs[0].type = NativeMethods.INPUT_KEYBOARD;
            inputs[0].U.ki.wVk = vk;
            inputs[0].U.ki.dwFlags = keyUp ? NativeMethods.KEYEVENTF_KEYUP : 0;
            inputs[0].U.ki.dwExtraInfo = NativeMethods.CUA_EVENT_MAGIC;
            NativeMethods.SendInput(1, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        private static void SendUnicodeChar(char ch)
        {
            NativeMethods.INPUT[] inputs = new NativeMethods.INPUT[2];
            inputs[0].type = NativeMethods.INPUT_KEYBOARD;
            inputs[0].U.ki.wScan = (ushort)ch;
            inputs[0].U.ki.dwFlags = NativeMethods.KEYEVENTF_UNICODE;
            inputs[0].U.ki.dwExtraInfo = NativeMethods.CUA_EVENT_MAGIC;

            inputs[1].type = NativeMethods.INPUT_KEYBOARD;
            inputs[1].U.ki.wScan = (ushort)ch;
            inputs[1].U.ki.dwFlags = NativeMethods.KEYEVENTF_UNICODE | NativeMethods.KEYEVENTF_KEYUP;
            inputs[1].U.ki.dwExtraInfo = NativeMethods.CUA_EVENT_MAGIC;

            NativeMethods.SendInput(2, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        private static ushort ResolveKeyToken(string token)
        {
            string t = (token ?? "").Trim().ToLowerInvariant();
            switch (t)
            {
                case "ctrl": case "control": case "cmd": case "command": return 0x11; // VK_CONTROL
                case "alt": case "opt": case "option": return 0x12; // VK_MENU
                case "shift": return 0x10; // VK_SHIFT
                case "win": case "super": case "meta": return 0x5B; // VK_LWIN
                case "return": case "enter": return 0x0D;
                case "tab": return 0x09;
                case "esc": case "escape": return 0x1B;
                case "space": return 0x20;
                case "backspace": return 0x08;
                case "delete": case "del": return 0x2E;
                case "up": return 0x26;
                case "down": return 0x28;
                case "left": return 0x25;
                case "right": return 0x27;
                case "home": return 0x24;
                case "end": return 0x23;
                case "pageup": case "pgup": return 0x21;
                case "pagedown": case "pgdn": return 0x22;
                case "f1": return 0x70;
                case "f2": return 0x71;
                case "f3": return 0x72;
                case "f4": return 0x73;
                case "f5": return 0x74;
                case "f6": return 0x75;
                case "f7": return 0x76;
                case "f8": return 0x77;
                case "f9": return 0x78;
                case "f10": return 0x79;
                case "f11": return 0x7A;
                case "f12": return 0x7B;
            }
            if (t.Length == 1)
            {
                char c = t[0];
                if (c >= 'a' && c <= 'z') return (ushort)('A' + (c - 'a'));
                if (c >= '0' && c <= '9') return (ushort)c;
            }
            return 0;
        }

        private static bool SendHotkeyCombo(string keys)
        {
            string normalized = (keys ?? "").Trim().ToLowerInvariant();
            if (normalized == "cmd+space" || normalized == "command+space")
            {
                normalized = "win+s";
            }
            string[] parts = normalized.Split(new char[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            List<ushort> vks = new List<ushort>();
            foreach (string part in parts)
            {
                ushort vk = ResolveKeyToken(part);
                if (vk == 0) return false;
                vks.Add(vk);
            }
            if (vks.Count == 0) return false;

            for (int i = 0; i < vks.Count; i++) SendVirtualKey(vks[i], false);
            Thread.Sleep(20);
            for (int i = vks.Count - 1; i >= 0; i--) SendVirtualKey(vks[i], true);
            return true;
        }

        private static void TypeTextWithPasteFallback(string text, bool forcePaste, bool pressEnter)
        {
            if (string.IsNullOrEmpty(text))
            {
                if (pressEnter) SendHotkeyCombo("enter");
                return;
            }

            bool hasNonAsciiOrNewline = false;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] > 126 || text[i] == '\n' || text[i] == '\r')
                {
                    hasNonAsciiOrNewline = true;
                    break;
                }
            }

            if (forcePaste || hasNonAsciiOrNewline)
            {
                Thread sta = new Thread(delegate()
                {
                    string priorText = null;
                    bool hadText = false;
                    try
                    {
                        if (Clipboard.ContainsText())
                        {
                            priorText = Clipboard.GetText();
                            hadText = true;
                        }
                    }
                    catch { }

                    try
                    {
                        Clipboard.SetText(text);
                        Thread.Sleep(20);
                        SendHotkeyCombo("ctrl+v");
                        Thread.Sleep(60);
                    }
                    catch { }
                    finally
                    {
                        try
                        {
                            if (hadText && priorText != null) Clipboard.SetText(priorText);
                        }
                        catch { }
                    }
                });
                sta.SetApartmentState(ApartmentState.STA);
                sta.Start();
                sta.Join(4000);
            }
            else
            {
                for (int i = 0; i < text.Length; i++)
                {
                    SendUnicodeChar(text[i]);
                    Thread.Sleep(6);
                }
            }

            if (pressEnter)
            {
                Thread.Sleep(25);
                SendHotkeyCombo("enter");
            }
        }

        private static Dictionary<string, object> HandleKeyboard(Dictionary<string, object> p)
        {
            Dictionary<string, object> cancelled = CheckCancelGuard();
            if (cancelled != null) return cancelled;

            string action = GetStr(p, "action", "type").Trim().ToLowerInvariant();
            if (action == "type")
            {
                string text = GetStr(p, "text", "");
                bool paste = GetBool(p, "paste", false);
                bool pressEnter = GetBool(p, "press_enter", false);
                TypeTextWithPasteFallback(text, paste, pressEnter);
                Dictionary<string, object> okT = new Dictionary<string, object>();
                okT["ok"] = true;
                okT["action"] = "type";
                okT["chars"] = text.Length;
                return okT;
            }
            if (action == "hotkey" || action == "key")
            {
                string keys = GetStr(p, "keys", "");
                if (!SendHotkeyCombo(keys))
                {
                    Dictionary<string, object> err = new Dictionary<string, object>();
                    err["ok"] = false;
                    err["error"] = "Unsupported key/hotkey combo: " + keys;
                    return err;
                }
                Dictionary<string, object> okK = new Dictionary<string, object>();
                okK["ok"] = true;
                okK["action"] = action;
                okK["keys"] = keys;
                return okK;
            }

            Dictionary<string, object> bad = new Dictionary<string, object>();
            bad["ok"] = false;
            bad["error"] = "Unsupported keyboard action: " + action;
            return bad;
        }

        private static string MapFriendlyWinApp(string app)
        {
            string low = (app ?? "").Trim().ToLowerInvariant();
            switch (low)
            {
                case "calculator": case "计算器": return "calc.exe";
                case "notepad": case "notes": case "记事本": return "notepad.exe";
                case "finder": case "explorer": case "资源管理器": return "explorer.exe";
                case "paint": case "preview": case "画图": return "mspaint.exe";
                case "safari": case "edge": case "microsoft edge": return "msedge.exe";
                case "microsoft excel": case "excel": return "excel.exe";
                case "microsoft word": case "word": return "winword.exe";
                case "microsoft powerpoint": case "powerpoint": return "powerpnt.exe";
            }
            return app;
        }

        private static Dictionary<string, object> HandleApp(Dictionary<string, object> p)
        {
            Dictionary<string, object> cancelled = CheckCancelGuard();
            if (cancelled != null) return cancelled;

            string action = GetStr(p, "action", "").Trim().ToLowerInvariant();
            if (action == "wait")
            {
                int ms = Math.Max(0, Math.Min(15000, GetInt(p, "ms", 500)));
                Thread.Sleep(ms);
                Dictionary<string, object> okW = new Dictionary<string, object>();
                okW["ok"] = true;
                okW["waitedMs"] = ms;
                return okW;
            }

            if (action == "open_url")
            {
                string url = GetStr(p, "url", "").Trim();
                Uri uri;
                if (!Uri.TryCreate(url, UriKind.Absolute, out uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    Dictionary<string, object> err = new Dictionary<string, object>();
                    err["ok"] = false;
                    err["error"] = "Refused: open_url only accepts valid http:// or https:// URLs.";
                    return err;
                }
                Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
                Dictionary<string, object> okU = new Dictionary<string, object>();
                okU["ok"] = true;
                okU["openedUrl"] = uri.AbsoluteUri;
                return okU;
            }

            string app = GetStr(p, "app", "").Trim();
            if (action == "activate" || action == "hide")
            {
                WindowEntry win = ResolveTargetWindow(p);
                if (win == null || win.Hwnd == IntPtr.Zero)
                {
                    Dictionary<string, object> err = new Dictionary<string, object>();
                    err["ok"] = false;
                    err["error"] = "Target window not found for action=" + action;
                    return err;
                }
                if (action == "activate")
                {
                    if (NativeMethods.IsIconic(win.Hwnd)) NativeMethods.ShowWindow(win.Hwnd, NativeMethods.SW_RESTORE);
                    NativeMethods.SetForegroundWindow(win.Hwnd);
                }
                else
                {
                    NativeMethods.ShowWindow(win.Hwnd, NativeMethods.SW_MINIMIZE);
                }
                Dictionary<string, object> okA = new Dictionary<string, object>();
                okA["ok"] = true;
                okA["action"] = action;
                okA["app"] = win.App;
                okA["windowId"] = win.WindowId;
                return okA;
            }

            if (action == "launch")
            {
                if (string.IsNullOrEmpty(app) ||
                    app.Contains("/") || app.Contains("\\") || app.Contains("..") ||
                    BlockedLaunchApps.Contains(app))
                {
                    Dictionary<string, object> err = new Dictionary<string, object>();
                    err["ok"] = false;
                    err["error"] = "Refused: target application is blocked or invalid.";
                    return err;
                }
                string mapped = MapFriendlyWinApp(app);
                if (BlockedLaunchApps.Contains(mapped))
                {
                    Dictionary<string, object> err = new Dictionary<string, object>();
                    err["ok"] = false;
                    err["error"] = "Refused: target application is blocked by security policy.";
                    return err;
                }
                try
                {
                    Process proc = Process.Start(new ProcessStartInfo(mapped) { UseShellExecute = true });
                    Dictionary<string, object> okL = new Dictionary<string, object>();
                    okL["ok"] = true;
                    okL["launched"] = mapped;
                    if (proc != null) okL["pid"] = proc.Id;
                    return okL;
                }
                catch (Exception ex)
                {
                    Dictionary<string, object> err = new Dictionary<string, object>();
                    err["ok"] = false;
                    err["error"] = "Failed to launch '" + app + "': " + ex.Message;
                    return err;
                }
            }

            Dictionary<string, object> bad = new Dictionary<string, object>();
            bad["ok"] = false;
            bad["error"] = "Unsupported app action: " + action;
            return bad;
        }

        private static ImageCodecInfo FindJpegEncoder()
        {
            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageDecoders();
            foreach (ImageCodecInfo c in codecs)
            {
                if (c.FormatID == ImageFormat.Jpeg.Guid) return c;
            }
            return null;
        }

        private static Dictionary<string, object> HandleScreenshot(Dictionary<string, object> p)
        {
            Dictionary<string, object> cancelled = CheckCancelGuard();
            if (cancelled != null) return cancelled;

            if (IsWorkstationLocked())
            {
                Dictionary<string, object> err = new Dictionary<string, object>();
                err["ok"] = false;
                err["screenLocked"] = true;
                err["displayAsleep"] = false;
                err["error"] = "Windows 当前处于锁屏状态 (screenLocked=true)，受安全桌面隔离限制无法截屏或操控窗口。请先解锁电脑或开启「防息屏保活」。";
                return err;
            }

            int maxWidth = Math.Max(320, Math.Min(2048, GetInt(p, "max_width", 1280)));
            double qualityRaw = GetDouble(p, "quality", 0.78);
            long qualityPct = (long)Math.Max(25, Math.Min(95, Math.Round(qualityRaw * 100.0)));
            string outPath = GetStr(p, "out_path", "").Trim();

            Rectangle captureBounds = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.Bounds : SystemInformation.VirtualScreen;
            string targetLabel = string.Format(CultureInfo.InvariantCulture, "Primary Display ({0}x{1})", captureBounds.Width, captureBounds.Height);

            long winId = GetLong(p, "window_id", 0);
            string appName = GetStr(p, "app", "").Trim();
            if (winId != 0 || !string.IsNullOrEmpty(appName))
            {
                WindowEntry win = ResolveTargetWindow(p);
                if (win == null || win.Bounds.Width <= 0 || win.Bounds.Height <= 0)
                {
                    Dictionary<string, object> err = new Dictionary<string, object>();
                    err["ok"] = false;
                    err["error"] = "Target window not found or minimized.";
                    return err;
                }
                captureBounds = win.Bounds;
                targetLabel = win.App + (string.IsNullOrEmpty(win.Title) ? "" : (" - " + win.Title));
            }

            if (p != null && p.ContainsKey("rect") && p["rect"] is Dictionary<string, object>)
            {
                Dictionary<string, object> r = (Dictionary<string, object>)p["rect"];
                int rx = (int)Math.Round(GetDouble(r, "x", captureBounds.X));
                int ry = (int)Math.Round(GetDouble(r, "y", captureBounds.Y));
                int rw = (int)Math.Round(GetDouble(r, "w", captureBounds.Width));
                int rh = (int)Math.Round(GetDouble(r, "h", captureBounds.Height));
                if (rw > 4 && rh > 4)
                {
                    captureBounds = new Rectangle(rx, ry, rw, rh);
                }
            }

            try
            {
                using (Bitmap rawBmp = new Bitmap(Math.Max(1, captureBounds.Width), Math.Max(1, captureBounds.Height), PixelFormat.Format24bppRgb))
                {
                    using (Graphics g = Graphics.FromImage(rawBmp))
                    {
                        g.CopyFromScreen(captureBounds.Left, captureBounds.Top, 0, 0, rawBmp.Size, CopyPixelOperation.SourceCopy);
                    }

                    int outW = rawBmp.Width;
                    int outH = rawBmp.Height;
                    if (outW > maxWidth)
                    {
                        double ratio = (double)maxWidth / (double)outW;
                        outW = maxWidth;
                        outH = Math.Max(1, (int)Math.Round(rawBmp.Height * ratio));
                    }

                    using (Bitmap finalBmp = new Bitmap(outW, outH, PixelFormat.Format24bppRgb))
                    {
                        using (Graphics sg = Graphics.FromImage(finalBmp))
                        {
                            sg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            sg.SmoothingMode = SmoothingMode.HighQuality;
                            sg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            sg.DrawImage(rawBmp, 0, 0, outW, outH);
                        }

                        byte[] jpegBytes;
                        using (MemoryStream ms = new MemoryStream())
                        {
                            ImageCodecInfo jpgEncoder = FindJpegEncoder();
                            if (jpgEncoder != null)
                            {
                                EncoderParameters encParams = new EncoderParameters(1);
                                encParams.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, qualityPct);
                                finalBmp.Save(ms, jpgEncoder, encParams);
                            }
                            else
                            {
                                finalBmp.Save(ms, ImageFormat.Jpeg);
                            }
                            jpegBytes = ms.ToArray();
                        }

                        if (!string.IsNullOrEmpty(outPath))
                        {
                            string dir = Path.GetDirectoryName(outPath);
                            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                            File.WriteAllBytes(outPath, jpegBytes);
                        }

                        Dictionary<string, object> res = new Dictionary<string, object>();
                        res["ok"] = true;
                        res["target"] = targetLabel;
                        res["width"] = outW;
                        res["height"] = outH;
                        res["bytes"] = jpegBytes.Length;
                        res["mimeType"] = "image/jpeg";
                        res["savedPath"] = outPath;
                        res["base64"] = Convert.ToBase64String(jpegBytes);
                        return res;
                    }
                }
            }
            catch (Exception ex)
            {
                Dictionary<string, object> err = new Dictionary<string, object>();
                err["ok"] = false;
                err["screenLocked"] = IsWorkstationLocked();
                err["displayAsleep"] = false;
                err["error"] = "Screen capture failed: " + ex.Message;
                return err;
            }
        }

        private static Dictionary<string, object> Dispatch(Dictionary<string, object> req)
        {
            string method = GetStr(req, "method", "");
            Dictionary<string, object> p = null;
            if (req != null && req.ContainsKey("params") && req["params"] is Dictionary<string, object>)
            {
                p = (Dictionary<string, object>)req["params"];
            }

            switch (method)
            {
                case "status": return HandleStatus(p);
                case "list_windows": return HandleListWindows(p);
                case "ax_tree": return HandleAxTree(p);
                case "act": return HandleAct(p);
                case "mouse": return HandleMouse(p);
                case "keyboard": return HandleKeyboard(p);
                case "app": return HandleApp(p);
                case "screenshot": return HandleScreenshot(p);
                case "ping":
                    Dictionary<string, object> pong = new Dictionary<string, object>();
                    pong["ok"] = true;
                    pong["pong"] = true;
                    return pong;
                default:
                    Dictionary<string, object> err = new Dictionary<string, object>();
                    err["ok"] = false;
                    err["error"] = "Unknown method: " + method;
                    return err;
            }
        }

        [STAThread]
        public static int Main(string[] args)
        {
            Console.InputEncoding = Encoding.UTF8;
            Console.OutputEncoding = new UTF8Encoding(false);
            try { NativeMethods.SetProcessDPIAware(); } catch { }

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--status-once")
                    {
                        WriteJsonLine(HandleStatus(null));
                        return 0;
                    }
                    if (args[i] == "--keep-awake")
                    {
                        int pid = 0;
                        if (i + 1 < args.Length) int.TryParse(args[i + 1], out pid);
                        return RunKeepAwakeLoop(pid);
                    }
                }
            }

            CancelManager.Shared.StartEscHookThread();
            JavaScriptSerializer ser = CreateSerializer();

            string line;
            while ((line = Console.In.ReadLine()) != null)
            {
                string trimmed = line.Trim();
                if (trimmed.Length == 0) continue;

                object reqId = null;
                Dictionary<string, object> resp = new Dictionary<string, object>();
                try
                {
                    Dictionary<string, object> req = ser.Deserialize<Dictionary<string, object>>(trimmed);
                    if (req != null && req.ContainsKey("id")) reqId = req["id"];
                    resp["id"] = reqId;
                    resp["result"] = Dispatch(req);
                }
                catch (Exception ex)
                {
                    Dictionary<string, object> err = new Dictionary<string, object>();
                    err["ok"] = false;
                    err["error"] = "Invalid JSON request: " + ex.Message;
                    resp["id"] = reqId;
                    resp["result"] = err;
                }
                WriteJsonLine(resp);
            }
            return 0;
        }
    }
}
