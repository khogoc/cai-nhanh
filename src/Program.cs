// Điểm vào: tự cài lần đầu, nhận link khogoc://cai/<mã gói>, hoặc mở cửa sổ chọn phần mềm.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;

namespace KhoGoc.CaiNhanh
{
    static class Program
    {
        const int MaxIds = 60;

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string arg = args.Length > 0 ? args[0] : "";

            if (arg == "--go-cai-dat")
            {
                if (MessageBox.Show("Gỡ " + AppInfo.Name + " khỏi máy? Các phần mềm đã cài bằng ứng dụng vẫn giữ nguyên.", AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    Setup.Uninstall();
                return 0;
            }

            // Lần đầu chạy tệp tải về: tự cài cho người dùng hiện tại, không cần quyền quản trị.
            if (!AppPaths.RunningInstalled)
            {
                bool first = !Setup.IsInstalled;
                try { Setup.Install(); }
                catch (Exception ex)
                {
                    MessageBox.Show("Không cài được ứng dụng: " + ex.Message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }
                if (first && arg.Length == 0)
                {
                    MessageBox.Show("Đã cài " + AppInfo.Name + ".\n\nTừ giờ, trên khogoc.com bấm \"Cài bằng ứng dụng Kho Gốc\" là ứng dụng mở ra đúng phần mềm đó. Bạn cũng mở được ứng dụng từ menu Start.",
                        AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }

            if (!Winget.Available())
            {
                if (MessageBox.Show("Máy chưa có winget (thành phần App Installer của Windows). Mở Microsoft Store để cài App Installer?\n\nwinget cần Windows 10 bản 1809 trở lên hoặc Windows 11.",
                    AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    Ui.Open("ms-windows-store://pdp/?productid=9NBLGGH4NNS1");
                return 2;
            }

            Catalog catalog;
            try { catalog = Catalog.Load(); }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 3;
            }

            if (arg.StartsWith("khogoc:", StringComparison.OrdinalIgnoreCase))
            {
                List<string> bad;
                var apps = ParseLink(arg, catalog, out bad);
                if (bad.Count > 0)
                {
                    MessageBox.Show("Link yêu cầu cài gói không có trong danh mục Kho Gốc nên ứng dụng không cài:\n\n" + string.Join("\n", bad)
                        + "\n\nỨng dụng chỉ cài phần mềm trong danh mục do Kho Gốc kiểm. Nếu bạn không bấm link này trên khogoc.com, hãy đóng trang đã mở nó.",
                        AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                if (apps.Count > 0)
                {
                    Application.Run(new InstallForm(apps, true));
                    return 0;
                }
                if (bad.Count > 0) return 4;
            }

            Application.Run(new MainForm(catalog, null));
            return 0;
        }

        /// Chỉ nhận dạng khogoc://cai/<mã>[,<mã>…]; mọi phần khác của link bị bỏ qua.
        static List<CatalogApp> ParseLink(string link, Catalog c, out List<string> bad)
        {
            bad = new List<string>();
            var result = new List<CatalogApp>();
            string s = link.Substring("khogoc:".Length).TrimStart('/');
            int q = s.IndexOfAny(new[] { '?', '#' });
            if (q >= 0) s = s.Substring(0, q);
            s = s.TrimEnd('/');
            if (!s.StartsWith("cai/", StringComparison.OrdinalIgnoreCase)) return result;
            string list;
            try { list = Uri.UnescapeDataString(s.Substring(4)); } catch { return result; }
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var raw in list.Split(','))
            {
                string id = raw.Trim();
                if (id.Length == 0 || !seen.Add(id)) continue;
                if (seen.Count > MaxIds) break;
                var a = Catalog.IsValidId(id) ? c.Find(id) : null;
                if (a == null) bad.Add(id.Length > 60 ? id.Substring(0, 60) + "…" : id);
                else result.Add(a);
            }
            return result;
        }
    }
}
