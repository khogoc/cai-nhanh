// Cửa sổ xác nhận và cài: luôn hiện rõ cài gì, tải từ đâu, vào thư mục nào, lệnh nào sẽ chạy.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace KhoGoc.CaiNhanh
{
    public sealed class InstallForm : Form
    {
        readonly List<CatalogApp> apps;
        readonly RadioButton rbDefault, rbCustom;
        readonly TextBox tbBase, tbCmd, tbLog;
        readonly Button btnPick, btnGo, btnCancel;
        readonly Label lbStatus;
        bool running;

        public InstallForm(List<CatalogApp> list, bool fromLink)
        {
            apps = list;
            Text = AppInfo.Name;
            Font = Ui.Font;
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(640, 600);
            MinimumSize = new Size(560, 520);
            BackColor = Color.White;
            Icon = Ui.AppIcon;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(18), AutoScroll = true };
            Controls.Add(root);

            string title = apps.Count == 1 ? "Cài " + apps[0].Name : "Cài " + apps.Count + " phần mềm";
            root.Controls.Add(Ui.Title(title));
            root.Controls.Add(Ui.Note(fromLink
                ? "Yêu cầu này đến từ một link trên khogoc.com. Kiểm tra đúng phần mềm bạn muốn rồi mới bấm Cài đặt."
                : "Kiểm tra danh sách rồi bấm Cài đặt."));

            // Danh sách: tên, nơi tải, trang trên Kho Gốc.
            var info = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 8) };
            foreach (var a in apps)
            {
                var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 2, 0, 2) };
                row.Controls.Add(new Label { Text = "•  " + a.Name, AutoSize = true, Font = Ui.Bold, Margin = new Padding(0, 3, 6, 0) });
                row.Controls.Add(new Label { Text = "tải từ máy chủ " + a.Host + (a.Loc ? "" : " · luôn cài vào thư mục mặc định"), AutoSize = true, ForeColor = Ui.Muted, Margin = new Padding(0, 3, 6, 0) });
                if (!string.IsNullOrEmpty(a.Page)) row.Controls.Add(Ui.Link("Xem trên Kho Gốc", a.Page));
                info.Controls.Add(row);
                if (!string.IsNullOrEmpty(a.Note)) info.Controls.Add(new Label { Text = "   " + a.Note, AutoSize = true, ForeColor = Ui.Warn, MaximumSize = new Size(580, 0) });
            }
            root.Controls.Add(info);

            // Chọn thư mục (chỉ khi có phần mềm cho phép).
            bool anyLoc = apps.Exists(x => x.Loc);
            var locBox = new GroupBox { Text = "Cài vào đâu", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10), Enabled = anyLoc };
            var locPanel = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3 };
            rbDefault = new RadioButton { Text = "Thư mục mặc định (thường là ổ C)", AutoSize = true, Checked = true };
            rbCustom = new RadioButton { Text = "Thư mục khác:", AutoSize = true };
            tbBase = new TextBox { Width = 300, Text = Settings.Get("base", @"D:\Apps") };
            btnPick = new Button { Text = "Chọn…", AutoSize = true };
            locPanel.Controls.Add(rbDefault, 0, 0);
            locPanel.SetColumnSpan(rbDefault, 3);
            locPanel.Controls.Add(rbCustom, 0, 1);
            locPanel.Controls.Add(tbBase, 1, 1);
            locPanel.Controls.Add(btnPick, 2, 1);
            var locNote = new Label
            {
                AutoSize = true, ForeColor = Ui.Muted, MaximumSize = new Size(580, 0),
                Text = anyLoc ? "Mỗi phần mềm vào một thư mục con riêng, ví dụ D:\\Apps\\Zalo." : "Bộ cài của các phần mềm này không cho chọn thư mục."
            };
            locPanel.Controls.Add(locNote, 0, 2);
            locPanel.SetColumnSpan(locNote, 3);
            locBox.Controls.Add(locPanel);
            root.Controls.Add(locBox);
            if (Settings.Get("custom", "0") == "1" && anyLoc) rbCustom.Checked = true;

            root.Controls.Add(new Label { Text = "Lệnh sẽ chạy (winget của Microsoft):", AutoSize = true, Font = Ui.Bold, Margin = new Padding(0, 10, 0, 2) });
            tbCmd = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Height = 90, Dock = DockStyle.Top, Font = Ui.Mono, BackColor = Color.FromArgb(246, 248, 247) };
            root.Controls.Add(tbCmd);

            lbStatus = new Label { AutoSize = true, Font = Ui.Bold, ForeColor = Ui.Green, Margin = new Padding(0, 10, 0, 2), MaximumSize = new Size(600, 0) };
            root.Controls.Add(lbStatus);
            tbLog = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Height = 120, Dock = DockStyle.Top, Font = Ui.Mono, Visible = false };
            root.Controls.Add(tbLog);

            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Top, AutoSize = true, Margin = new Padding(0, 12, 0, 0) };
            btnGo = Ui.Primary("Cài đặt");
            btnCancel = new Button { Text = "Hủy", AutoSize = true, Padding = new Padding(10, 4, 10, 4) };
            buttons.Controls.Add(btnGo);
            buttons.Controls.Add(btnCancel);
            buttons.Controls.Add(Ui.Link("Mã nguồn ứng dụng", AppInfo.Source));
            root.Controls.Add(buttons);

            AcceptButton = btnGo;
            CancelButton = btnCancel;
            rbDefault.CheckedChanged += (s, e) => Refresh2();
            rbCustom.CheckedChanged += (s, e) => Refresh2();
            tbBase.TextChanged += (s, e) => Refresh2();
            btnPick.Click += (s, e) => Pick();
            btnCancel.Click += (s, e) => Close();
            btnGo.Click += async (s, e) => await Go();
            FormClosing += (s, e) =>
            {
                if (running && MessageBox.Show(this, "Đang cài. Đóng cửa sổ thì phần mềm đang cài vẫn chạy nốt nhưng bạn sẽ không thấy kết quả. Vẫn đóng?", AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    e.Cancel = true;
            };
            Refresh2();
        }

        string BaseDir
        {
            get { return rbCustom.Checked ? tbBase.Text.Trim().TrimEnd('\\') : ""; }
        }

        string LocationFor(CatalogApp a)
        {
            if (!a.Loc || BaseDir.Length == 0) return "";
            return BaseDir + "\\" + a.Folder;
        }

        void Refresh2()
        {
            tbBase.Enabled = btnPick.Enabled = rbCustom.Checked;
            var sb = new StringBuilder();
            bool ok = true;
            if (rbCustom.Checked && !Winget.IsSafePath(BaseDir))
            {
                ok = false;
                sb.AppendLine("Thư mục chưa hợp lệ: chỉ dùng chữ không dấu, số, khoảng trắng và . _ - +, bắt đầu bằng ổ đĩa, ví dụ D:\\Apps");
            }
            else
            {
                foreach (var a in apps)
                {
                    try { sb.AppendLine("winget " + Winget.InstallArgs(a, LocationFor(a))); }
                    catch (Exception ex) { ok = false; sb.AppendLine(ex.Message); }
                }
            }
            tbCmd.Text = sb.ToString().TrimEnd();
            btnGo.Enabled = ok && !running;
        }

        void Pick()
        {
            using (var d = new FolderBrowserDialog { Description = "Chọn thư mục gốc để cài phần mềm", ShowNewFolderButton = true })
            {
                if (Directory.Exists(tbBase.Text)) d.SelectedPath = tbBase.Text;
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    if (Winget.IsSafePath(d.SelectedPath)) tbBase.Text = d.SelectedPath;
                    else MessageBox.Show(this, "Đường dẫn có ký tự có dấu hoặc ký tự đặc biệt. Chọn hoặc tạo thư mục tên không dấu, ví dụ D:\\Apps.", AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        async System.Threading.Tasks.Task Go()
        {
            running = true;
            btnGo.Enabled = false;
            rbDefault.Enabled = rbCustom.Enabled = tbBase.Enabled = btnPick.Enabled = false;
            btnCancel.Text = "Đóng";
            tbLog.Visible = true;
            Settings.Set("custom", rbCustom.Checked ? "1" : "0");
            if (rbCustom.Checked) Settings.Set("base", BaseDir);

            int okCount = 0;
            var results = new StringBuilder();
            for (int i = 0; i < apps.Count; i++)
            {
                var a = apps[i];
                string loc = LocationFor(a);
                if (loc.Length > 0) { try { Directory.CreateDirectory(loc); } catch { } }
                lbStatus.ForeColor = Ui.Green;
                lbStatus.Text = "Đang cài " + a.Name + (apps.Count > 1 ? " (" + (i + 1) + "/" + apps.Count + ")" : "") + "… Windows có thể hỏi quyền, bấm Có.";
                Log("== " + a.Name + " ==");
                Winget.Result r;
                try { r = await Winget.InstallAsync(a, loc, line => BeginInvoke((Action)(() => Log(line)))); }
                catch (Exception ex) { r = new Winget.Result { Code = -1, Output = ex.Message }; Log(ex.Message); }
                string msg = r.Code == -1 ? "Không chạy được winget." : Winget.Explain(r.Code);
                bool good = r.Code == 0 || unchecked((uint)r.Code) == 0x8A150061 || unchecked((uint)r.Code) == 0x8A15002B;
                if (good) okCount++;
                results.AppendLine((good ? "✓ " : "✗ ") + a.Name + ": " + msg);
                Log(msg);
            }
            running = false;
            lbStatus.ForeColor = okCount == apps.Count ? Ui.Green : Ui.Warn;
            lbStatus.Text = results.ToString().TrimEnd();
        }

        void Log(string s)
        {
            tbLog.AppendText(s + Environment.NewLine);
        }
    }
}
