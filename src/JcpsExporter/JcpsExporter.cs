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
static class Export
{
    public static string Write(Dictionary<string, object> row, string folder, bool resources, string install,
                               Dictionary<string, object> snapshot)
    {
        Directory.CreateDirectory(folder);
        var stem = Data.Safe(Data.S(row, "name")) + "-" + Data.Safe(Data.S(row, "templateId"));
        var path = Data.Unique(Path.Combine(folder, stem + ".jcps"));
        var model = Data.Model(row);
        var bytes = Encoding.UTF8.GetBytes(Data.Json().Serialize(model));
        var temp = Path.Combine(folder, ".jcps-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write)) using (
                var zip = new ZipArchive(file, ZipArchiveMode.Create))
            {
                var entry = zip.CreateEntry("template.json", CompressionLevel.Optimal);
                using (var s = entry.Open()) s.Write(bytes, 0, bytes.Length);
            }
            File.Move(temp, path);
        }
        finally
        {
            if (File.Exists(temp))
                File.Delete(temp);
        }
        if (resources)
        {
            var local = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Collect(model, local);
            var fonts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var e in Data.Rows(model.ContainsKey("elements") ? model["elements"] : null))
            {
                var f = Data.S(e, "fontFamily");
                if (f.Length > 0)
                    fonts.Add(f);
                var c = Data.S(e, "fontCode");
                if (c.Length > 0)
                    fonts.Add(c);
            }
            var assets = Path.Combine(install, @"data\flutter_assets");
            if (fonts.Count > 0 && Directory.Exists(assets))
                foreach (var f in Directory.EnumerateFiles(assets, "*", SearchOption.AllDirectories))
                {
                    var ext = Path.GetExtension(f).ToLowerInvariant();
                    if ((ext == ".ttf" || ext == ".otf") &&
                        fonts.Any(x => Path.GetFileNameWithoutExtension(f).Equals(
                                      x, StringComparison.OrdinalIgnoreCase)))
                        local.Add(f);
                }
            var res = Path.Combine(folder, Path.GetFileNameWithoutExtension(path) + ".resources");
            Directory.CreateDirectory(res);
            var manifest = new List<object>();
            foreach (var f in local)
            {
                if (!File.Exists(f))
                    continue;
                try
                {
                    var b = File.ReadAllBytes(f);
                    var name = Data.Hash(b).Substring(0, 16) + "-" + Data.Safe(Path.GetFileName(f));
                    File.WriteAllBytes(Path.Combine(res, name), b);
                    manifest.Add(new { source = f, file = name, sha256 = Data.Hash(b) });
                }
                catch (Exception e)
                {
                    manifest.Add(new { source = f, error = e.Message });
                }
            }
            File.WriteAllText(Path.Combine(res, "original-record.json"), Data.Json().Serialize(row),
                              new UTF8Encoding(false));
            File.WriteAllText(
                Path.Combine(res, "resources.json"),
                Data.Json().Serialize(
                    new { files = manifest, font_references = fonts.ToArray(),
                          note = "资源原路径和引用已保留。跨电脑导入时不会自动重绑路径；未下载远程资源。" }),
                new UTF8Encoding(false));
            var bound = Data.S(row, "datasourceId");
            if (Data.Yes(row, "bindExcel") || bound.Length > 0)
            {
                var ds = new Dictionary<string, object>();
                foreach (var key in new[] { "DatasourceModel", "DatasourceContentModel",
                                            "DatasourceLinkTemplateModel" })
                {
                    object v;
                    if (snapshot.TryGetValue(key, out v))
                        ds[key] = Data.Rows(v)
                                      .Where(x => bound.Length > 0 && Data.S(x, "datasourceId") == bound)
                                      .ToArray();
                }
                File.WriteAllText(Path.Combine(res, "datasources.json"), Data.Json().Serialize(ds),
                                  new UTF8Encoding(false));
            }
        }
        return path;
    }
    static void Collect(object o, HashSet<string> files)
    {
        var d = o as IDictionary<string, object>;
        if (d != null)
        {
            foreach (var v in d.Values)
                Collect(v, files);
            return;
        }
        var s = o as string;
        if (s != null)
        {
            if (s.Length > 2 && ((s[1] == ':' && (s[2] == '\\' || s[2] == '/')) || s.StartsWith(@"\\")))
                files.Add(s);
            return;
        }
        var seq = o as IEnumerable;
        if (seq != null)
            foreach (var v in seq)
                Collect(v, files);
    }
}
}
