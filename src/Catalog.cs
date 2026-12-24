// Danh mục phần mềm do Kho Gốc duy trì. Ứng dụng chỉ cài gói có trong danh mục này.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace KhoGoc.CaiNhanh
{
    public sealed class CatalogApp
    {
        public string Id;      // mã gói winget, ví dụ VNGCorp.Zalo
        public string Name;    // tên hiển thị
        public string Group;   // nhóm
        public string Desc;    // mô tả ngắn
        public string Host;    // máy chủ nhà phát hành nơi tải bộ cài
        public string Note;    // ghi chú (giấy phép, bản chậm…)
        public bool Loc;       // bộ cài cho phép chọn thư mục (winget --location)
        public string Folder;  // tên thư mục con gợi ý
        public string Page;    // trang trên khogoc.com (có thể rỗng)
    }

    public sealed class Catalog
    {
        public const string Url = "https://khogoc.com/wp-json/kg/v1/winget-catalog";
        static readonly Regex IdRx = new Regex(@"^[A-Za-z0-9][A-Za-z0-9.+_-]{1,99}$");

        public readonly List<CatalogApp> Apps = new List<CatalogApp>();
        public readonly Dictionary<string, string> Groups = new Dictionary<string, string>();
        public bool FromCache;
        public DateTime Updated;

        public CatalogApp Find(string id)
        {
            foreach (var a in Apps)
                if (string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase)) return a;
            return null;
        }

        public static bool IsValidId(string id)
        {
            return !string.IsNullOrEmpty(id) && IdRx.IsMatch(id);
        }

        static string CachePath
        {
            get { return Path.Combine(AppPaths.DataDir, "catalog.json"); }
        }

        /// Tải danh mục từ khogoc.com; mất mạng thì dùng bản đã lưu lần trước.
        public static Catalog Load()
        {
            string json = null;
            bool cache = false;
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                using (var wc = new WebClient())
                {
                    wc.Encoding = Encoding.UTF8;
                    wc.Headers[HttpRequestHeader.UserAgent] = "KhoGocCaiNhanh/" + AppInfo.Version;
                    json = wc.DownloadString(Url);
                }
                Directory.CreateDirectory(AppPaths.DataDir);
                File.WriteAllText(CachePath, json, Encoding.UTF8);
            }
            catch (Exception)
            {
                if (File.Exists(CachePath))
                {
                    json = File.ReadAllText(CachePath, Encoding.UTF8);
                    cache = true;
                }
            }
            if (json == null) throw new InvalidOperationException("Không tải được danh mục phần mềm từ khogoc.com. Kiểm tra kết nối mạng rồi mở lại.");
            var c = Parse(json);
            c.FromCache = cache;
            return c;
        }

        public static Catalog Parse(string json)
        {
            var c = new Catalog();
            var ser = new JavaScriptSerializer();
            var root = ser.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null) throw new InvalidOperationException("Danh mục không đúng định dạng.");
            object g;
            if (root.TryGetValue("groups", out g) && g is Dictionary<string, object>)
                foreach (var kv in (Dictionary<string, object>)g) c.Groups[kv.Key] = Convert.ToString(kv.Value);
            object apps;
            if (!root.TryGetValue("apps", out apps) || !(apps is object[])) throw new InvalidOperationException("Danh mục trống.");
            foreach (var o in (object[])apps)
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                var a = new CatalogApp
                {
                    Id = S(d, "id"), Name = S(d, "name"), Group = S(d, "group"), Desc = S(d, "desc"),
                    Host = S(d, "host"), Note = S(d, "note"), Folder = SafeFolder(S(d, "folder")), Page = S(d, "page"),
                    Loc = d.ContainsKey("loc") && d["loc"] is bool && (bool)d["loc"]
                };
                if (!IsValidId(a.Id) || string.IsNullOrEmpty(a.Name)) continue;
                if (!string.IsNullOrEmpty(a.Page) && !a.Page.StartsWith("https://khogoc.com/", StringComparison.Ordinal)) a.Page = "";
                c.Apps.Add(a);
            }
            c.Updated = DateTime.Now;
            return c;
        }

        static string S(Dictionary<string, object> d, string k)
        {
            object v;
            return d.TryGetValue(k, out v) && v != null ? Convert.ToString(v).Trim() : "";
        }

        /// Tên thư mục chỉ giữ chữ, số, khoảng trắng và . _ - +
        public static string SafeFolder(string f)
        {
            f = Regex.Replace(f ?? "", @"[^A-Za-z0-9 ._+-]", "").Trim(' ', '.');
            return f.Length == 0 ? "App" : (f.Length > 60 ? f.Substring(0, 60) : f);
        }
    }
}
