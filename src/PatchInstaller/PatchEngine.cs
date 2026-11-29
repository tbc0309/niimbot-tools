using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NiimbotPatch
{
static class Engine
{
    public const string GlobalHash = "95b946767951fd1ed9d92d401acf1bef262828302ed11fb150f0a1656bb3f300";
    public static Spec[] Specs = ReadSpecs();
    public static Spec[] LegacySpecs = ReadSpecs("legacy-pdf417.json");
    static Spec[] ReadSpecs(string resource = "patch-data.json")
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)) using (
            var r = new StreamReader(s, Encoding.UTF8)) return new JavaScriptSerializer()
            .Deserialize<Spec[]>(r.ReadToEnd());
    }
    public static string Hash(byte[] b)
    {
        using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(b))
            .Replace("-", "")
            .ToLowerInvariant();
    }
    public static string Detect()
    {
        var candidates = new List<string>();
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\NIIMBOT_PRINT"))
        {
            if (k != null)
                candidates.Add(k.GetValue("") as string);
        }
        candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "niimbot-print"));
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
            foreach (var path in new[] { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                                         @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" })
            {
                using (var k = hive.OpenSubKey(path))
                {
                    if (k == null)
                        continue;
                    foreach (var sub in k.GetSubKeyNames())
                    {
                        try
                        {
                            using (var u = k.OpenSubKey(sub))
                            {
                                if (u != null &&
                                    Convert.ToString(u.GetValue("DisplayName"))
                                            .IndexOf("NIIMBOT", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    candidates.Add(u.GetValue("InstallLocation") as string);
                                    var icon = u.GetValue("DisplayIcon") as string;
                                    if (!string.IsNullOrWhiteSpace(icon))
                                    {
                                        icon = icon.Trim('"').Split(',')[0];
                                        candidates.Add(Path.GetDirectoryName(icon));
                                    }
                                }
                            }
                        }
                        catch
                        {
                        }
                    }
                }
            }
        return candidates.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x) &&
                                              File.Exists(Path.Combine(x, "niimbot_netal.dll")) &&
                                              File.Exists(Path.Combine(x, @"data\app.so"))) ??
               candidates.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? "";
    }
    public static string Kind(Spec s, byte[] b)
    {
        string h = Hash(b);
        if (h == s.originalHash)
            return "original";
        if (h == s.patchedHash)
            return "patched";
        if (s.path == "niimbot_netal.dll" && h == GlobalHash)
            return "global";
        if (LegacySpecs.Any(v => v.path == s.path && v.patchedHash == h && v.originalHash == s.originalHash))
            return "legacy";
        return "unknown";
    }
    public static byte[] Original(Spec s, byte[] b)
    {
        var kind = Kind(s, b);
        if (kind == "unknown")
            throw new Exception("文件不匹配，拒绝修改：" + s.path);
        if (kind == "legacy")
            return Original(LegacySpecs.First(v => v.path == s.path && v.patchedHash == Hash(b)), b);
        if (kind == "global")
        {
            var copy = (byte[])b.Clone();
            byte[] before = { 0x4c, 0x63, 0x81, 0x48, 0x01, 0x00, 0x00 };
            Array.Copy(before, 0, copy, 0xcfd70, before.Length);
            if (Hash(copy) != s.originalHash)
                throw new Exception("全局补丁还原校验失败。");
            return copy;
        }
        if (kind == "original")
            return (byte[])b.Clone();
        var result = new byte[s.originalLength];
        Array.Copy(b, result, result.Length);
        foreach (var p in s.parts)
        {
            var bytes = Convert.FromBase64String(p.before);
            if (p.offset >= result.Length)
                continue;
            Array.Copy(bytes, 0, result, p.offset, Math.Min(bytes.Length, result.Length - p.offset));
        }
        if (Hash(result) != s.originalHash)
            throw new Exception("原版重建校验失败：" + s.path);
        return result;
    }
    public static byte[] Patched(Spec s, byte[] original)
    {
        if (Hash(original) != s.originalHash)
            throw new Exception("原件校验失败。");
        var result = new byte[s.patchedLength];
        Array.Copy(original, result, original.Length);
        foreach (var p in s.parts)
        {
            var bytes = Convert.FromBase64String(p.after);
            Array.Copy(bytes, 0, result, p.offset, bytes.Length);
        }
        if (Hash(result) != s.patchedHash)
            throw new Exception("补丁重建校验失败：" + s.path);
        return result;
    }
    public static string[] Inspect(string root)
    {
        return Specs.Select(s => Kind(s, File.ReadAllBytes(Path.Combine(root, s.path)))).ToArray();
    }
    public static void Guard(string root)
    {
        string prefix = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + "\\";
        foreach (var name in new[] { "muses_flutter", "niimbot_cef_host" })
            foreach (var p in Process.GetProcessesByName(name))
            {
                try
                {
                    if (p.MainModule.FileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        throw new IOException("请先保存并退出精臣软件，再点击操作。安装器不会强制结束进程。");
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    throw new IOException("无法确认精臣进程是否已关闭，请退出精臣后重试。");
                }
                finally
                {
                    p.Dispose();
                }
            }
    }
    static void Replace(string path, byte[] data)
    {
        string tmp = path + ".dm24-" + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(tmp, data);
            File.Replace(tmp, path, null);
        }
        finally
        {
            if (File.Exists(tmp))
                File.Delete(tmp);
        }
    }
    public static string Change(string root, bool install, bool checkProcesses)
    {
        root = Path.GetFullPath(root);
        if (checkProcesses)
            Guard(root);
        var current = new Dictionary<string, byte[]>();
        var originals = new Dictionary<string, byte[]>();
        var desired = new Dictionary<string, byte[]>();
        foreach (var s in Specs)
        {
            string file = Path.Combine(root, s.path);
            var b = File.ReadAllBytes(file);
            current[s.path] = b;
            var orig = Original(s, b);
            originals[s.path] = orig;
            desired[s.path] = install ? Patched(s, orig) : orig;
        }
        if (Specs.All(s => Hash(current[s.path]) == Hash(desired[s.path])))
            return install ? "此目录已经安装 DATA_MATRIX_24 补丁，无需重复安装。"
                           : "两个程序文件已经是官方原版，无需恢复。";
        var backup = Path.Combine(root, "NIIMBOT_DM24_Backup");
        Directory.CreateDirectory(backup);
        foreach (var s in Specs)
        {
            var dest = Path.Combine(backup, s.path);
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            if (File.Exists(dest))
            {
                if (Hash(File.ReadAllBytes(dest)) != s.originalHash)
                    throw new Exception("已有备份哈希不符，未修改程序：" + dest);
            }
            else
                File.WriteAllBytes(dest, originals[s.path]);
        }
        var receipt = new { created = DateTime.Now.ToString("o"), version = "4.2.8",
                            files = Specs
                                        .Select(s => new { path = s.path, original_sha256 = s.originalHash,
                                                           patched_sha256 = s.patchedHash })
                                        .ToArray() };
        File.WriteAllText(Path.Combine(backup, "backup-info.json"),
                          new JavaScriptSerializer().Serialize(receipt), new UTF8Encoding(false));
        var written = new List<Spec>();
        try
        {
            foreach (var s in Specs)
            {
                Replace(Path.Combine(root, s.path), desired[s.path]);
                written.Add(s);
                if (Hash(File.ReadAllBytes(Path.Combine(root, s.path))) != Hash(desired[s.path]))
                    throw new IOException("写入后的文件校验失败：" + s.path);
            }
        }
        catch (Exception e)
        {
            var errors = new List<string>();
            foreach (var s in written)
            {
                try
                {
                    Replace(Path.Combine(root, s.path), current[s.path]);
                }
                catch (Exception r)
                {
                    errors.Add(s.path + ": " + r.Message);
                }
            }
            if (errors.Count > 0)
                throw new IOException(e.Message + "\r\n回滚未完成，请保留备份文件：\r\n" +
                                      string.Join("\r\n", errors));
            throw new IOException("操作失败，已回滚本次修改。\r\n" + e.Message, e);
        }
        return (install ? "安装成功。请启动精臣，在编码格式中选择 DATA_MATRIX_24。"
                        : "已恢复官方原版。PDF417 菜单及原 Data Matrix 行为已恢复。") +
               "\r\n\r\n原版备份：" + backup;
    }
}
}
