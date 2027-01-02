// Native Windows Backend REST Client & Local Daemon Bootstrapper for Antigravity QQ Agent Studio.
// Strict C# 5 syntax for zero-SDK compilation with Windows built-in .NET Framework 4.x csc.exe.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace AntigravityQQStudio
{
    public sealed class BackendClient
    {
        public string ProjectRoot { get; private set; }
        public string GatewayBase { get; private set; }
        public string NtqqBase { get; private set; }
        public string ControlToken { get; private set; }

        public BackendClient()
        {
            ProjectRoot = ResolveProjectRoot();
            GatewayBase = "http://127.0.0.1:3190";
            NtqqBase = "http://127.0.0.1:3191";
            ControlToken = "";
            ReloadEndpointsAndToken();
        }

        public static string ResolveProjectRoot()
        {
            string envRoot = Environment.GetEnvironmentVariable("QQ_BOT_ROOT");
            if (!string.IsNullOrEmpty(envRoot) && Directory.Exists(envRoot))
            {
                return Path.GetFullPath(envRoot);
            }

            // Walk upward from dist\AntigravityQQAgent.exe to locate package.json / src\gateway\cli.mjs
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                DirectoryInfo dir = new DirectoryInfo(exeDir);
                for (int i = 0; i < 4 && dir != null; i++)
                {
                    if (File.Exists(Path.Combine(dir.FullName, "package.json")) &&
                        File.Exists(Path.Combine(dir.FullName, "src", "gateway", "cli.mjs")))
                    {
                        return dir.FullName;
                    }
                    dir = dir.Parent;
                }
            }
            catch { }

            string cwd = Directory.GetCurrentDirectory();
            if (File.Exists(Path.Combine(cwd, "package.json")))
            {
                return cwd;
            }

            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string scratchCandidate = Path.Combine(home, ".gemini", "antigravity", "scratch", "antigravity-qq-bot-win");
            if (Directory.Exists(scratchCandidate)) return scratchCandidate;
            return Path.Combine(home, "Projects", "antigravity-qq-bot");
        }

        public static string ResolveNodeBinary()
        {
            string[] candidates = new string[]
            {
                @"C:\Program Files\nodejs\node.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "nodejs", "node.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "nodejs", "node.exe"),
                "node.exe"
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                string c = candidates[i];
                if (c == "node.exe" || File.Exists(c)) return c;
            }
            return "node.exe";
        }

        public void ReloadEndpointsAndToken()
        {
            string dataDir = Path.Combine(ProjectRoot, "data");
            try
            {
                string cfgPath = Path.Combine(ProjectRoot, "config.json");
                if (File.Exists(cfgPath))
                {
                    Dictionary<string, object> cfg = ParseJsonObj(File.ReadAllText(cfgPath, Encoding.UTF8));
                    Dictionary<string, object> ctrl = GetObj(cfg, "control");
                    if (ctrl != null)
                    {
                        string h = GetStr(ctrl, "host", "127.0.0.1");
                        int p = GetInt(ctrl, "port", 3190);
                        GatewayBase = string.Format(CultureInfo.InvariantCulture, "http://{0}:{1}", h, p);
                        string explicitTok = GetStr(ctrl, "token", "").Trim();
                        if (explicitTok.Length >= 16) ControlToken = explicitTok;
                    }
                    Dictionary<string, object> ob = GetObj(cfg, "onebot");
                    Dictionary<string, object> nt = GetObj(ob, "nativeNtqq");
                    if (nt != null)
                    {
                        string nh = GetStr(nt, "controlHost", "127.0.0.1");
                        int np = GetInt(nt, "controlPort", 3191);
                        NtqqBase = string.Format(CultureInfo.InvariantCulture, "http://{0}:{1}", nh, np);
                    }
                    Dictionary<string, object> mem = GetObj(cfg, "memory");
                    string dbRel = GetStr(mem, "dbPath", "data/memory.db");
                    string dbAbs = Path.IsPathRooted(dbRel) ? dbRel : Path.Combine(ProjectRoot, dbRel);
                    dataDir = Path.GetDirectoryName(dbAbs);
                }
            }
            catch { }

            try
            {
                string epFile = Path.Combine(dataDir, "gateway-endpoint.json");
                if (File.Exists(epFile))
                {
                    Dictionary<string, object> ep = ParseJsonObj(File.ReadAllText(epFile, Encoding.UTF8));
                    string h = GetStr(ep, "host", "127.0.0.1");
                    int p = GetInt(ep, "port", 0);
                    if (p > 0) GatewayBase = string.Format(CultureInfo.InvariantCulture, "http://{0}:{1}", h, p);
                }
            }
            catch { }

            try
            {
                string tokFile = Path.Combine(dataDir, "control-token");
                if (File.Exists(tokFile))
                {
                    string t = File.ReadAllText(tokFile, Encoding.UTF8).Trim();
                    if (t.Length >= 16) ControlToken = t;
                }
            }
            catch { }
        }

        public string BuildWebUiUrl()
        {
            ReloadEndpointsAndToken();
            if (string.IsNullOrEmpty(ControlToken)) return GatewayBase + "/";
            return GatewayBase + "/?token=" + Uri.EscapeDataString(ControlToken);
        }

        public bool SpawnDetachedNode(string relativeScript, string extraArgs)
        {
            string scriptPath = Path.Combine(ProjectRoot, relativeScript.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(scriptPath)) return false;

            string nodeBin = ResolveNodeBinary();
            string args = "\"" + scriptPath + "\"" + (string.IsNullOrEmpty(extraArgs) ? "" : (" " + extraArgs));
            ProcessStartInfo psi = new ProcessStartInfo(nodeBin, args);
            psi.WorkingDirectory = ProjectRoot;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            psi.EnvironmentVariables["QQ_BOT_CONFIG"] = Path.Combine(ProjectRoot, "config.json");

            try
            {
                Process.Start(psi);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> CheckHealthAsync(string baseUrl)
        {
            try
            {
                Dictionary<string, object> res = await RequestJsonAsync(baseUrl, "/healthz", "GET", null, 1800);
                return GetBool(res, "ok", false);
            }
            catch
            {
                return false;
            }
        }

        public string ReadConfiguredRuntimeMode()
        {
            try
            {
                string cfgPath = Path.Combine(ProjectRoot, "config.json");
                if (File.Exists(cfgPath))
                {
                    Dictionary<string, object> cfg = ParseJsonObj(File.ReadAllText(cfgPath, Encoding.UTF8));
                    Dictionary<string, object> rt = GetObj(cfg, "runtime");
                    return GetStr(rt, "mode", "antigravity").Trim().ToLowerInvariant();
                }
            }
            catch { }
            return "antigravity";
        }

        public async Task EnsureLocalServicesAsync()
        {
            // Match macOS Studio: in "antigravity" runtime mode, Antigravity's qq-gateway sidecar
            // must own Gateway (:3190) so agentapi inherits ANTIGRAVITY_LS_ADDRESS. Only auto-spawn
            // standalone Gateway from Desktop Studio when using standalone "direct-llm" mode.
            if (ReadConfiguredRuntimeMode() == "direct-llm")
            {
                bool gwOk = await CheckHealthAsync(GatewayBase);
                if (!gwOk)
                {
                    SpawnDetachedNode("src/gateway/cli.mjs", "start");
                    for (int i = 0; i < 12; i++)
                    {
                        await Task.Delay(250);
                        ReloadEndpointsAndToken();
                        if (await CheckHealthAsync(GatewayBase)) break;
                    }
                }
            }

            bool ntOk = await CheckHealthAsync(NtqqBase);
            if (!ntOk)
            {
                SpawnDetachedNode("src/qq/native-ntqq/daemon.mjs", "");
                for (int i = 0; i < 10; i++)
                {
                    await Task.Delay(250);
                    if (await CheckHealthAsync(NtqqBase)) break;
                }
            }
        }

        public async Task<Dictionary<string, object>> RequestJsonAsync(
            string baseUrl,
            string pathAndQuery,
            string method,
            object bodyObj,
            int timeoutMs)
        {
            bool targetIsNtqq = (!string.IsNullOrEmpty(baseUrl) && baseUrl == NtqqBase);
            ReloadEndpointsAndToken();
            string resolvedBase = targetIsNtqq ? NtqqBase : (string.IsNullOrEmpty(baseUrl) ? GatewayBase : GatewayBase);
            if (!targetIsNtqq && !string.IsNullOrEmpty(baseUrl) && baseUrl != GatewayBase && baseUrl.IndexOf(":319", StringComparison.Ordinal) < 0)
            {
                resolvedBase = baseUrl;
            }
            return await Task.Run(delegate()
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(resolvedBase + pathAndQuery);
                req.Method = method;
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                req.ContentType = "application/json; charset=utf-8";
                if (!string.IsNullOrEmpty(ControlToken))
                {
                    req.Headers["x-qq-control-token"] = ControlToken;
                }

                if (bodyObj != null)
                {
                    JavaScriptSerializer ser = CreateSerializer();
                    byte[] payload = Encoding.UTF8.GetBytes(ser.Serialize(bodyObj));
                    req.ContentLength = payload.Length;
                    using (Stream rs = req.GetRequestStream())
                    {
                        rs.Write(payload, 0, payload.Length);
                    }
                }
                else if (method == "POST")
                {
                    req.ContentLength = 0;
                }

                try
                {
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream s = resp.GetResponseStream())
                    using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                    {
                        string raw = sr.ReadToEnd();
                        return ParseJsonObj(raw);
                    }
                }
                catch (WebException wex)
                {
                    if (wex.Response != null)
                    {
                        using (Stream s = wex.Response.GetResponseStream())
                        using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                        {
                            string errBody = sr.ReadToEnd();
                            Dictionary<string, object> parsed = ParseJsonObj(errBody);
                            if (parsed != null && parsed.Count > 0) return parsed;
                        }
                    }
                    throw;
                }
            });
        }

        public async Task<Dictionary<string, object>> UploadBinaryJsonAsync(
            string pathAndQuery,
            byte[] payload,
            Dictionary<string, string> extraHeaders,
            int timeoutMs)
        {
            ReloadEndpointsAndToken();
            string resolvedBase = GatewayBase;
            return await Task.Run(delegate()
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(resolvedBase + pathAndQuery);
                req.Method = "POST";
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                req.ContentType = "application/octet-stream";
                if (!string.IsNullOrEmpty(ControlToken))
                {
                    req.Headers["x-qq-control-token"] = ControlToken;
                }
                if (extraHeaders != null)
                {
                    foreach (KeyValuePair<string, string> kv in extraHeaders)
                    {
                        if (!string.IsNullOrEmpty(kv.Key) && kv.Value != null)
                        {
                            req.Headers[kv.Key] = kv.Value;
                        }
                    }
                }
                byte[] bytes = payload ?? new byte[0];
                req.ContentLength = bytes.Length;
                if (bytes.Length > 0)
                {
                    using (Stream rs = req.GetRequestStream())
                    {
                        rs.Write(bytes, 0, bytes.Length);
                    }
                }
                try
                {
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream s = resp.GetResponseStream())
                    using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                    {
                        return ParseJsonObj(sr.ReadToEnd());
                    }
                }
                catch (WebException wex)
                {
                    if (wex.Response != null)
                    {
                        using (Stream s = wex.Response.GetResponseStream())
                        using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                        {
                            Dictionary<string, object> parsed = ParseJsonObj(sr.ReadToEnd());
                            if (parsed != null && parsed.Count > 0) return parsed;
                        }
                    }
                    throw;
                }
            });
        }

        public async Task<byte[]> DownloadBytesAsync(string pathAndQuery, int timeoutMs)
        {
            ReloadEndpointsAndToken();
            string resolvedBase = GatewayBase;
            return await Task.Run(delegate()
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(resolvedBase + pathAndQuery);
                req.Method = "GET";
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                if (!string.IsNullOrEmpty(ControlToken))
                {
                    req.Headers["x-qq-control-token"] = ControlToken;
                }
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream s = resp.GetResponseStream())
                using (MemoryStream ms = new MemoryStream())
                {
                    byte[] buf = new byte[16384];
                    int read;
                    while ((read = s.Read(buf, 0, buf.Length)) > 0)
                    {
                        ms.Write(buf, 0, read);
                    }
                    return ms.ToArray();
                }
            });
        }

        public static JavaScriptSerializer CreateSerializer()
        {
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            return ser;
        }

        public static Dictionary<string, object> ParseJsonObj(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return new Dictionary<string, object>();
            try
            {
                JavaScriptSerializer ser = CreateSerializer();
                Dictionary<string, object> d = ser.Deserialize<Dictionary<string, object>>(raw);
                return d ?? new Dictionary<string, object>();
            }
            catch
            {
                return new Dictionary<string, object>();
            }
        }

        public static string PrettyJson(object obj)
        {
            if (obj == null) return "{}";
            StringBuilder sb = new StringBuilder();
            FormatJsonValue(obj, sb, 0);
            return sb.ToString();
        }

        private static void FormatJsonValue(object val, StringBuilder sb, int indent)
        {
            string pad = new string(' ', indent * 2);
            string innerPad = new string(' ', (indent + 1) * 2);

            if (val == null)
            {
                sb.Append("null");
                return;
            }
            if (val is bool)
            {
                sb.Append(((bool)val) ? "true" : "false");
                return;
            }
            if (val is int || val is long || val is double || val is decimal || val is float)
            {
                sb.Append(Convert.ToString(val, CultureInfo.InvariantCulture));
                return;
            }
            IDictionary dict = val as IDictionary;
            if (dict != null)
            {
                if (dict.Count == 0) { sb.Append("{}"); return; }
                sb.Append("{\n");
                int idx = 0;
                foreach (DictionaryEntry de in dict)
                {
                    if (idx++ > 0) sb.Append(",\n");
                    sb.Append(innerPad);
                    sb.Append(CreateSerializer().Serialize(de.Key.ToString()));
                    sb.Append(": ");
                    FormatJsonValue(de.Value, sb, indent + 1);
                }
                sb.Append("\n").Append(pad).Append("}");
                return;
            }
            IEnumerable list = val as IEnumerable;
            if (list != null && !(val is string))
            {
                List<object> items = new List<object>();
                foreach (object item in list) items.Add(item);
                if (items.Count == 0) { sb.Append("[]"); return; }
                sb.Append("[\n");
                for (int i = 0; i < items.Count; i++)
                {
                    if (i > 0) sb.Append(",\n");
                    sb.Append(innerPad);
                    FormatJsonValue(items[i], sb, indent + 1);
                }
                sb.Append("\n").Append(pad).Append("]");
                return;
            }
            sb.Append(CreateSerializer().Serialize(val.ToString()));
        }

        public static Dictionary<string, object> GetObj(Dictionary<string, object> d, string key)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return null;
            return d[key] as Dictionary<string, object>;
        }

        public static ArrayList GetList(Dictionary<string, object> d, string key)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return new ArrayList();
            ArrayList arr = d[key] as ArrayList;
            if (arr != null) return arr;
            object[] objArr = d[key] as object[];
            if (objArr != null) return new ArrayList(objArr);
            return new ArrayList();
        }

        public static string GetStr(Dictionary<string, object> d, string key, string defVal)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return defVal;
            return d[key].ToString();
        }

        public static int GetInt(Dictionary<string, object> d, string key, int defVal)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return defVal;
            try { return Convert.ToInt32(d[key], CultureInfo.InvariantCulture); }
            catch { return defVal; }
        }

        public static double GetDouble(Dictionary<string, object> d, string key, double defVal)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return defVal;
            try { return Convert.ToDouble(d[key], CultureInfo.InvariantCulture); }
            catch { return defVal; }
        }

        public static bool GetBool(Dictionary<string, object> d, string key, bool defVal)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return defVal;
            if (d[key] is bool) return (bool)d[key];
            bool b;
            if (bool.TryParse(d[key].ToString(), out b)) return b;
            return defVal;
        }
    }
}
