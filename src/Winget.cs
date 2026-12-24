// Gọi winget của Microsoft để cài từng gói. Chỉ truyền mã gói đã kiểm và thư mục đã kiểm, không truyền gì khác.
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace KhoGoc.CaiNhanh
{
    public static class Winget
    {
        static readonly Regex PathRx = new Regex(@"^[A-Za-z]:\\[A-Za-z0-9 ._+\\-]{0,200}$");

        public static string Exe
        {
            get
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\winget.exe");
                return File.Exists(p) ? p : "winget.exe";
            }
        }

        public static bool Available()
        {
            try
            {
                var r = Run("--version", null);
                return r.Code == 0;
            }
            catch { return false; }
        }

        public static bool IsSafePath(string p)
        {
            return !string.IsNullOrEmpty(p) && PathRx.IsMatch(p) && !p.Contains("..");
        }

        /// Dòng lệnh đúng như sẽ chạy, để hiện cho người dùng xem.
        public static string InstallArgs(CatalogApp app, string location)
        {
            if (!Catalog.IsValidId(app.Id)) throw new ArgumentException("Mã gói không hợp lệ.");
            var sb = new StringBuilder("install --id " + app.Id + " -e --source winget -h --accept-package-agreements --accept-source-agreements --disable-interactivity");
            if (!string.IsNullOrEmpty(location))
            {
                if (!app.Loc) throw new ArgumentException(app.Name + " không cho đổi thư mục cài.");
                if (!IsSafePath(location)) throw new ArgumentException("Thư mục chỉ được chứa chữ không dấu, số, khoảng trắng và . _ - +");
                sb.Append(" --location \"").Append(location.TrimEnd('\\')).Append('"');
            }
            return sb.ToString();
        }

        public sealed class Result
        {
            public int Code;
            public string Output;
        }

        public static Result Run(string args, Action<string> onLine)
        {
            var psi = new ProcessStartInfo(Exe, args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            var all = new StringBuilder();
            using (var p = new Process { StartInfo = psi })
            {
                DataReceivedEventHandler h = (s, e) =>
                {
                    if (e.Data == null) return;
                    string line = Clean(e.Data);
                    if (line.Length == 0) return;
                    lock (all) all.AppendLine(line);
                    if (onLine != null) onLine(line);
                };
                p.OutputDataReceived += h;
                p.ErrorDataReceived += h;
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                p.WaitForExit();
                return new Result { Code = p.ExitCode, Output = all.ToString() };
            }
        }

        public static Task<Result> InstallAsync(CatalogApp app, string location, Action<string> onLine)
        {
            string args = InstallArgs(app, location);
            return Task.Run(() => Run(args, onLine));
        }

        /// winget vẽ thanh tiến trình bằng \r và ký tự khối; chỉ giữ phần chữ cuối cùng của mỗi dòng.
        static string Clean(string s)
        {
            int i = s.LastIndexOf('\r');
            if (i >= 0) s = s.Substring(i + 1);
            s = s.Trim();
            if (s.Length <= 2 && Regex.IsMatch(s, @"^[-\\|/ ]*$")) return "";
            if (s.IndexOf('█') >= 0 || s.IndexOf('▒') >= 0)
            {
                var m = Regex.Match(s, @"(\d+(\.\d+)?\s*[KMG]?B\s*/\s*\d+(\.\d+)?\s*[KMG]?B|\d+%)");
                return m.Success ? "Đang tải: " + m.Value : "";
            }
            return s;
        }

        public static string Explain(int code)
        {
            switch (unchecked((uint)code))
            {
                case 0: return "Đã cài xong.";
                case 0x8A150061: return "Phần mềm này đã có trên máy.";
                case 0x8A15002B: return "Máy đã có bản mới nhất, không cần cài lại.";
                case 0x8A150014: return "Không tìm thấy gói trên kho winget. Kho Gốc sẽ kiểm lại mã gói.";
                case 0x8A150010: return "Không có bộ cài hợp với máy này (kiến trúc hoặc phiên bản Windows).";
                case 0x8A150011: return "Mã băm bộ cài không khớp, winget đã dừng để bảo vệ máy. Thử lại sau.";
                case 0x8A150109: return "Cần khởi động lại máy để hoàn tất cài đặt.";
                case 0x8A15010A: return "Cài chưa được: khởi động lại máy rồi thử lại.";
                case 0x8A15010D: return "Trên máy đã có một bản khác của phần mềm này.";
                default: return "winget báo lỗi 0x" + unchecked((uint)code).ToString("X8") + ". Xem chi tiết ở khung bên dưới.";
            }
        }
    }
}
