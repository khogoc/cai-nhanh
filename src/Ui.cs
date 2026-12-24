// Kiểu chữ, màu và vài điều khiển dùng chung; lưu lựa chọn của người dùng.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace KhoGoc.CaiNhanh
{
    public static class Ui
    {
        public static readonly Color Green = Color.FromArgb(10, 125, 79);
        public static readonly Color Muted = Color.FromArgb(90, 107, 99);
        public static readonly Color Warn = Color.FromArgb(150, 90, 0);
        public static readonly Font Font = new Font("Segoe UI", 9.5f);
        public static readonly Font Bold = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        public static readonly Font Mono = new Font("Consolas", 9f);

        public static Icon AppIcon
        {
            get
            {
                try { return Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); }
                catch { return SystemIcons.Application; }
            }
        }

        public static Label Title(string t)
        {
            return new Label { Text = t, AutoSize = true, Font = new Font("Segoe UI Semibold", 15f), ForeColor = Color.FromArgb(19, 32, 27), Margin = new Padding(0, 0, 0, 4) };
        }

        public static Label Note(string t)
        {
            return new Label { Text = t, AutoSize = true, ForeColor = Muted, MaximumSize = new Size(600, 0), Margin = new Padding(0, 0, 0, 4) };
        }

        public static Button Primary(string t)
        {
            var b = new Button { Text = t, AutoSize = true, BackColor = Green, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = Bold, Padding = new Padding(14, 5, 14, 5) };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        /// Link chỉ mở trang https của khogoc.com hoặc github.com/khogoc.
        public static LinkLabel Link(string text, string url)
        {
            var l = new LinkLabel { Text = text, AutoSize = true, LinkColor = Green, Margin = new Padding(0, 3, 8, 0) };
            l.LinkClicked += (s, e) => Open(url);
            return l;
        }

        public static void Open(string url)
        {
            if (url.StartsWith("https://khogoc.com/", StringComparison.Ordinal) || url.StartsWith("https://github.com/khogoc/", StringComparison.Ordinal) || url.StartsWith("ms-windows-store://", StringComparison.Ordinal))
            {
                try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
            }
        }
    }

    /// Lưu vài lựa chọn (thư mục gốc) trong một tệp nhỏ; không lưu gì khác, không gửi đi đâu.
    public static class Settings
    {
        static Dictionary<string, string> map;
        static string FilePath { get { return Path.Combine(AppPaths.DataDir, "settings.txt"); } }

        static void Load()
        {
            if (map != null) return;
            map = new Dictionary<string, string>();
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (var line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    int i = line.IndexOf('=');
                    if (i > 0) map[line.Substring(0, i)] = line.Substring(i + 1);
                }
            }
            catch { }
        }

        public static string Get(string k, string def)
        {
            Load();
            string v;
            return map.TryGetValue(k, out v) ? v : def;
        }

        public static void Set(string k, string v)
        {
            Load();
            map[k] = v.Replace("\r", "").Replace("\n", "");
            try
            {
                Directory.CreateDirectory(AppPaths.DataDir);
                var sb = new StringBuilder();
                foreach (var kv in map) sb.Append(kv.Key).Append('=').AppendLine(kv.Value);
                File.WriteAllText(FilePath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }
    }
}
