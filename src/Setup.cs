// Tự cài ứng dụng cho người dùng hiện tại (không cần quyền quản trị) và đăng ký link khogoc://
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace KhoGoc.CaiNhanh
{
    public static class AppInfo
    {
        public const string Name = "Kho Gốc Cài nhanh";
        public const string Publisher = "Kho Gốc";
        public const string Source = "https://github.com/khogoc/cai-nhanh";
        public const string Site = "https://khogoc.com/cong-cu/cai-may-moi/";
        public static string Version
        {
            get { var v = Assembly.GetExecutingAssembly().GetName().Version; return v.Major + "." + v.Minor + "." + v.Build; }
        }
    }

    public static class AppPaths
    {
        public static string InstallDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "KhoGoc"); }
        }
        public static string InstalledExe
        {
            get { return Path.Combine(InstallDir, "KhoGocCaiNhanh.exe"); }
        }
        public static string DataDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KhoGoc", "CaiNhanh"); }
        }
        public static string CurrentExe
        {
            get { return Assembly.GetExecutingAssembly().Location; }
        }
        public static bool RunningInstalled
        {
            get { return string.Equals(Path.GetFullPath(CurrentExe), Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase); }
        }
    }

    public static class Setup
    {
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\KhoGocCaiNhanh";
        const string ProtocolKey = @"Software\Classes\khogoc";

        public static bool IsInstalled
        {
            get { return File.Exists(AppPaths.InstalledExe); }
        }

        /// Chép tệp đang chạy vào %LOCALAPPDATA%\Programs\KhoGoc, đăng ký link khogoc://, lối tắt Start, mục gỡ cài đặt.
        public static void Install()
        {
            Directory.CreateDirectory(AppPaths.InstallDir);
            if (!AppPaths.RunningInstalled) File.Copy(AppPaths.CurrentExe, AppPaths.InstalledExe, true);
            string exe = AppPaths.InstalledExe;

            using (var k = Registry.CurrentUser.CreateSubKey(ProtocolKey))
            {
                k.SetValue("", "URL:Kho Gốc Cài nhanh");
                k.SetValue("URL Protocol", "");
                using (var i = k.CreateSubKey("DefaultIcon")) i.SetValue("", "\"" + exe + "\",0");
                using (var c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", "\"" + exe + "\" \"%1\"");
            }

            using (var u = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                u.SetValue("DisplayName", AppInfo.Name);
                u.SetValue("DisplayVersion", AppInfo.Version);
                u.SetValue("Publisher", AppInfo.Publisher);
                u.SetValue("DisplayIcon", exe);
                u.SetValue("URLInfoAbout", AppInfo.Source);
                u.SetValue("InstallLocation", AppPaths.InstallDir);
                u.SetValue("UninstallString", "\"" + exe + "\" --go-cai-dat");
                u.SetValue("NoModify", 1, RegistryValueKind.DWord);
                u.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }

            CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppInfo.Name + ".lnk"), exe);
        }

        /// Gỡ: xóa khóa đăng ký, lối tắt, rồi xóa thư mục sau khi ứng dụng thoát.
        public static void Uninstall()
        {
            try { Registry.CurrentUser.DeleteSubKeyTree(ProtocolKey, false); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch { }
            try { File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppInfo.Name + ".lnk")); } catch { }
            var psi = new ProcessStartInfo("cmd.exe",
                "/c timeout /t 2 /nobreak >nul & rmdir /s /q \"" + AppPaths.InstallDir + "\" & rmdir /s /q \"" + AppPaths.DataDir + "\"")
            { CreateNoWindow = true, UseShellExecute = false };
            Process.Start(psi);
        }

        static void CreateShortcut(string lnk, string target)
        {
            try
            {
                var t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return;
                object shell = Activator.CreateInstance(t);
                object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                var st = sc.GetType();
                st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
                st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(target) });
                st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "Cài phần mềm từ nguồn chính chủ qua winget" });
                st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
            }
            catch { }
        }
    }
}
