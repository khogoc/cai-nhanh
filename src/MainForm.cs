// Cửa sổ chính: chọn nhiều phần mềm trong danh mục Kho Gốc rồi cài một lượt.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace KhoGoc.CaiNhanh
{
    public sealed class MainForm : Form
    {
        readonly Catalog catalog;
        readonly ListView list;
        readonly TextBox search;
        readonly Button btnInstall;
        readonly Label lbCount;
        readonly HashSet<string> chosen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool filling;

        public MainForm(Catalog c, IEnumerable<string> preselect)
        {
            catalog = c;
            if (preselect != null) foreach (var id in preselect) chosen.Add(id);
            Text = AppInfo.Name + " " + AppInfo.Version;
            Font = Ui.Font;
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(820, 620);
            MinimumSize = new Size(640, 480);
            BackColor = Color.White;
            Icon = Ui.AppIcon;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(18) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(root);

            root.Controls.Add(Ui.Title("Cài phần mềm cho laptop, máy tính mới"));
            root.Controls.Add(Ui.Note("Tích phần mềm cần dùng rồi bấm Cài. Bộ cài tải thẳng từ máy chủ của từng nhà phát hành qua winget của Microsoft; ứng dụng không thu thập dữ liệu của bạn."
                + (c.FromCache ? " (Đang mất mạng: dùng danh mục đã lưu lần trước.)" : "")));

            search = new TextBox { Width = 320, Margin = new Padding(0, 8, 0, 8) };
            SetCue(search, "Tìm phần mềm");
            root.Controls.Add(search);

            list = new ListView { Dock = DockStyle.Fill, View = View.Details, CheckBoxes = true, FullRowSelect = true, HeaderStyle = ColumnHeaderStyle.Nonclickable, ShowGroups = true };
            list.Columns.Add("Phần mềm", 220);
            list.Columns.Add("Dùng để", 300);
            list.Columns.Add("Tải từ", 220);
            root.Controls.Add(list);

            var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0, 10, 0, 0) };
            btnInstall = Ui.Primary("Cài các phần mềm đã chọn");
            lbCount = new Label { AutoSize = true, Margin = new Padding(0, 9, 12, 0), Font = Ui.Bold };
            bottom.Controls.Add(btnInstall);
            bottom.Controls.Add(lbCount);
            bottom.Controls.Add(Ui.Link("Mã nguồn trên GitHub", AppInfo.Source));
            bottom.Controls.Add(Ui.Link("khogoc.com", AppInfo.Site));
            root.Controls.Add(bottom);

            search.TextChanged += (s, e) => Fill();
            list.ItemChecked += (s, e) =>
            {
                if (filling) return;
                var a = (CatalogApp)e.Item.Tag;
                if (e.Item.Checked) chosen.Add(a.Id); else chosen.Remove(a.Id);
                UpdateCount();
            };
            btnInstall.Click += (s, e) => Install();
            Fill();
        }

        void Fill()
        {
            filling = true;
            list.BeginUpdate();
            list.Items.Clear();
            list.Groups.Clear();
            var groups = new Dictionary<string, ListViewGroup>();
            string q = search.Text.Trim().ToLowerInvariant();
            foreach (var a in catalog.Apps)
            {
                if (q.Length > 0 && (a.Name + " " + a.Desc + " " + a.Id).ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0) continue;
                ListViewGroup g;
                if (!groups.TryGetValue(a.Group, out g))
                {
                    string gname;
                    g = new ListViewGroup(catalog.Groups.TryGetValue(a.Group, out gname) ? gname : a.Group);
                    groups[a.Group] = g;
                    list.Groups.Add(g);
                }
                var it = new ListViewItem(new[] { a.Name, a.Desc, a.Host }, g) { Tag = a, Checked = chosen.Contains(a.Id) };
                if (!string.IsNullOrEmpty(a.Note)) it.ToolTipText = a.Note;
                list.Items.Add(it);
            }
            list.EndUpdate();
            filling = false;
            UpdateCount();
        }

        void UpdateCount()
        {
            lbCount.Text = chosen.Count == 0 ? "Chưa chọn phần mềm" : "Đã chọn " + chosen.Count;
            btnInstall.Enabled = chosen.Count > 0;
        }

        void Install()
        {
            var sel = new List<CatalogApp>();
            foreach (var a in catalog.Apps) if (chosen.Contains(a.Id)) sel.Add(a);
            if (sel.Count == 0) return;
            using (var f = new InstallForm(sel, false)) f.ShowDialog(this);
        }

        // Chữ mờ gợi ý trong ô tìm kiếm (EM_SETCUEBANNER).
        static void SetCue(TextBox tb, string cue)
        {
            tb.HandleCreated += (s, e) =>
            {
                try { NativeMethods.SendMessage(tb.Handle, 0x1501, (IntPtr)1, cue); } catch { }
            };
        }
    }

    static class NativeMethods
    {
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
    }
}
