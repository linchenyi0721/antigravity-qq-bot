// Entry point for Native Windows Antigravity QQ Agent Studio (AntigravityQQAgent.exe).
// Supports:
// - Normal interactive WPF Dark Aurora Studio + System Tray launch
// - `--minimized`: start directly in Windows System Tray
// - `--self-test`: headless verification mode for automated CI/unit tests

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;

namespace AntigravityQQStudio
{
    public static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        public static int Main(string[] args)
        {
            bool minimized = false;
            bool selfTest = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--minimized" || args[i] == "--tray") minimized = true;
                    if (args[i] == "--self-test") selfTest = true;
                }
            }

            if (selfTest)
            {
                BackendClient client = new BackendClient();
                Dictionary<string, object> info = new Dictionary<string, object>();
                info["ok"] = true;
                info["app"] = "AntigravityQQAgent";
                info["platform"] = "win32";
                info["projectRoot"] = client.ProjectRoot;
                info["gatewayBase"] = client.GatewayBase;
                info["ntqqBase"] = client.NtqqBase;
                info["nodeBinary"] = BackendClient.ResolveNodeBinary();
                Console.Out.WriteLine(BackendClient.CreateSerializer().Serialize(info));
                return 0;
            }

            bool createdNew = true;
            using (Mutex singleInstance = new Mutex(true, "Local\\AntigravityQQAgentStudioWin", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show(
                        "Antigravity QQ Agent Studio 已在运行中（请查看右下角系统托盘图标）。",
                        "Antigravity QQ Agent",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return 0;
                }

                try { SetProcessDPIAware(); } catch { }

                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                BackendClient client = new BackendClient();
                MainWindow win = new MainWindow(client, minimized);
                if (!minimized)
                {
                    win.Show();
                }
                app.Run();
                return 0;
            }
        }
    }
}
