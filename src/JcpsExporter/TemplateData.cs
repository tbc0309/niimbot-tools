using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NiimbotJcps
{
static class Data
{
    public static JavaScriptSerializer Json()
    {
        return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 256 };
    }
    public static string S(IDictionary<string, object> d, string k)
    {
        object v;
        return d.TryGetValue(k, out v) && v != null ? Convert.ToString(v) : "";
    }
    public static bool Yes(IDictionary<string, object> d, string k)
    {
        object v;
        return d.TryGetValue(k, out v) && v is bool && (bool)v;
    }
    public static double Num(IDictionary<string, object> d, string k)
    {
        double n;
        return double.TryParse(S(d, k), out n) ? n : 0;
    }
    public static string Hash(byte[] b)
    {
        using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(b))
            .Replace("-", "")
            .ToLowerInvariant();
    }
    public static byte[] ReadShared(string path)
    {
        using (var f = new FileStream(path, FileMode.Open, FileAccess.Read,
                                      FileShare.ReadWrite | FileShare.Delete)) using (var m =
                                                                                          new MemoryStream())
        {
            f.CopyTo(m);
            return m.ToArray();
        }
    }
    public static string Install()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\NIIMBOT_PRINT"))
        {
            if (k != null)
            {
                var s = k.GetValue("") as string;
                if (!string.IsNullOrEmpty(s))
                    return s;
            }
        }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                            "niimbot-print");
    }
    public static string Database()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                            @"niimbot.com\NIIMBOT\Niimbot\niimbot_db.isar");
    }
    public static Dictionary<string, object> Model(Dictionary<string, object> row)
    {
        var m = new Dictionary<string, object>(row);
        foreach (var k in new[] { "elements", "margin", "fileDataSources", "dataSourceModifies",
                                  "barcodeCategoryMap", "labelNames", "names", "extra", "dataSourceBindInfo",
                                  "dataSource", "values", "tubeFileSetting", "commodityInfo" })
        {
            var s = S(m, k);
            if (s.Length > 0 && (s[0] == '{' || s[0] == '['))
            {
                try
                {
                    m[k] = Json().DeserializeObject(s);
                }
                catch
                {
                }
            }
        }
        return m;
    }
    public static List<Dictionary<string, object>> Rows(object value)
    {
        var seq = value as IEnumerable;
        if (seq == null)
            return new List<Dictionary<string, object>>();
        return seq.Cast<object>().OfType<Dictionary<string, object>>().ToList();
    }
    public static string Safe(string s)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            s = s.Replace(c, '_');
        s = s.Trim().TrimEnd('.');
        if (s.Length > 75)
            s = s.Substring(0, 75);
        return string.IsNullOrWhiteSpace(s) ? "未命名模板" : s;
    }
    public static string Unique(string p)
    {
        if (!File.Exists(p) && !Directory.Exists(p))
            return p;
        var dir = Path.GetDirectoryName(p);
        var name = Path.GetFileNameWithoutExtension(p);
        var ext = Path.GetExtension(p);
        for (int n = 2;; n++)
        {
            var q = Path.Combine(dir, name + " (" + n + ")" + ext);
            if (!File.Exists(q) && !Directory.Exists(q))
                return q;
        }
    }
}
}
