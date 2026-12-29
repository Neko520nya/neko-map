using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace NekoMapLauncher
{
    /// <summary>
    /// 启动器自己的开关，存在 state/launcher.json，跨重启保留：
    ///   startupWarningAcknowledged —— 首次启动风险提示只弹一次
    ///   announcementAcknowledged   —— 首次启动公告只弹一次
    ///   lanAccess                  —— 本地服务是否监听 0.0.0.0（允许局域网访问）
    /// </summary>
    internal static class LauncherSettings
    {
        private static readonly object Gate = new object();
        private static bool _loaded;

        public static bool StartupWarningAcknowledged { get; set; }
        public static bool AnnouncementAcknowledged { get; set; }
        public static bool LanAccess { get; set; }

        private static string FindRoot()
        {
            var env = Environment.GetEnvironmentVariable("PP_ROOT");
            if (!string.IsNullOrWhiteSpace(env) && File.Exists(Path.Combine(env, "snapshot_server.py")))
                return Path.GetFullPath(env);
            var dir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
            for (var i = 0; i < 5 && !string.IsNullOrEmpty(dir); i++)
            {
                if (File.Exists(Path.Combine(dir, "snapshot_server.py"))) return dir;
                var parent = Directory.GetParent(dir);
                if (parent == null) break;
                dir = parent.FullName;
            }
            return AppDomain.CurrentDomain.BaseDirectory;
        }

        public static string FilePath => Path.Combine(FindRoot(), "state", "launcher.json");

        public static void Load()
        {
            lock (Gate)
            {
                _loaded = true;
                try
                {
                    if (!File.Exists(FilePath)) return;
                    var parsed = MiniJson.Parse(File.ReadAllText(FilePath)) as Dictionary<string, object>;
                    if (parsed == null) return;
                    if (parsed.TryGetValue("startupWarningAcknowledged", out var warned) && warned is bool b1)
                        StartupWarningAcknowledged = b1;
                    if (parsed.TryGetValue("announcementAcknowledged", out var announced) && announced is bool b3)
                        AnnouncementAcknowledged = b3;
                    if (parsed.TryGetValue("lanAccess", out var lan) && lan is bool b2)
                        LanAccess = b2;
                }
                catch { }
            }
        }

        public static void Save()
        {
            lock (Gate)
            {
                try
                {
                    var path = FilePath;
                    var dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    var sb = new StringBuilder();
                    sb.Append("{\n");
                    sb.Append("  \"startupWarningAcknowledged\": ").Append(StartupWarningAcknowledged ? "true" : "false").Append(",\n");
                    sb.Append("  \"announcementAcknowledged\": ").Append(AnnouncementAcknowledged ? "true" : "false").Append(",\n");
                    sb.Append("  \"lanAccess\": ").Append(LanAccess ? "true" : "false").Append("\n");
                    sb.Append("}\n");
                    File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
                }
                catch { }
            }
        }

        public static void EnsureLoaded()
        {
            if (!_loaded) Load();
        }
    }
}
