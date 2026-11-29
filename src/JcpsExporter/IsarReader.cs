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
static class Native
{
    const string D = "isar.dll";
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr LoadLibrary(string path);
    [DllImport(D)]
    static extern long isar_instance_create(out IntPtr instance, IntPtr name, IntPtr path, IntPtr schema,
                                            long max, byte relaxed, uint minFile, uint minBytes,
                                            double ratio);
    [DllImport(D)]
    static extern long isar_instance_get_collection(IntPtr instance, out IntPtr collection, ulong id);
    [DllImport(D)]
    static extern long isar_txn_begin(IntPtr instance, out IntPtr txn, byte sync, byte write, byte silent,
                                      long port);
    [DllImport(D)]
    static extern long isar_txn_finish(IntPtr txn, byte commit);
    [DllImport(D)]
    static extern IntPtr isar_qb_create(IntPtr collection);
    [DllImport(D)]
    static extern IntPtr isar_qb_build(IntPtr builder);
    [DllImport(D)]
    static extern long isar_q_export_json(IntPtr query, IntPtr collection, IntPtr txn, IntPtr id,
                                          out IntPtr bytes, out uint length);
    [DllImport(D)]
    static extern void isar_free_json(IntPtr bytes, uint length);
    [DllImport(D)]
    static extern void isar_q_free(IntPtr query);
    [DllImport(D)]
    static extern IntPtr isar_get_error(long code);
    [DllImport(D)]
    [return:MarshalAs(UnmanagedType.I1)]
    static extern bool isar_instance_close(IntPtr instance);
    static IntPtr Utf(string s)
    {
        var b = Encoding.UTF8.GetBytes(s + "\0");
        var p = Marshal.AllocHGlobal(b.Length);
        Marshal.Copy(b, 0, p, b.Length);
        return p;
    }
    static void Check(long c)
    {
        if (c == 0)
            return;
        var p = isar_get_error(c);
        var a = new List<byte>();
        if (p != IntPtr.Zero)
            for (int i = 0; i < 8192; i++)
            {
                byte v = Marshal.ReadByte(p, i);
                if (v == 0)
                    break;
                a.Add(v);
            }
        throw new Exception("Isar " + c + ": " + Encoding.UTF8.GetString(a.ToArray()));
    }
    static List<object> Schemas(byte[] b)
    {
        var text = Encoding.UTF8.GetString(b);
        var found = new Dictionary<string, object>();
        foreach (Match m in Regex.Matches(text, "\\{\"name\":\"[^\"]+\",\"embedded\":"))
        {
            int end = m.Index, level = 0;
            bool quoted = false, escaped = false;
            for (; end < text.Length; end++)
            {
                char c = text[end];
                if (quoted)
                {
                    if (escaped)
                        escaped = false;
                    else if (c == '\\')
                        escaped = true;
                    else if (c == '\"')
                        quoted = false;
                }
                else
                {
                    if (c == '\"')
                        quoted = true;
                    else if (c == '{')
                        level++;
                    else if (c == '}' && --level == 0)
                    {
                        end++;
                        break;
                    }
                }
            }
            try
            {
                var s = Data.Json().Deserialize<Dictionary<string, object>>(
                    text.Substring(m.Index, end - m.Index));
                found[Data.S(s, "name")] = s;
            }
            catch
            {
            }
        }
        if (!found.ContainsKey("NiimBotTemplateCanvasDataModel"))
            throw new Exception("未找到模板结构，请检查选择的数据库。");
        return found.Values.ToList();
    }
    public static Dictionary<string, object> Scan(string install, string source)
    {
        if (!File.Exists(source))
            throw new Exception("未找到本地数据库。请先在精臣软件中保存模板，或选择备份的 .isar 文件。");
        var dll = Path.Combine(install, "isar.dll");
        if (!File.Exists(dll))
            throw new Exception("安装目录中没有 isar.dll。");
        if (Data.Hash(File.ReadAllBytes(dll)) !=
            "65940c9210627dbbd9dd5746e2b192d0c22df4a903061bf19cc33cb03099b41a")
            throw new Exception("Isar 库版本不匹配。此工具已验证 NIIMBOT 4.2.8；未打开数据库。");
        byte[] bytes = null;
        for (int i = 0; i < 3; i++)
        {
            var a = Data.ReadShared(source);
            var b = Data.ReadShared(source);
            if (Data.Hash(a) == Data.Hash(b))
            {
                bytes = a;
                break;
            }
        }
        if (bytes == null)
            throw new Exception("数据库正在更新，请保存并退出精臣后刷新。");
        var schemas = Schemas(bytes);
        var td = Path.Combine(Path.GetTempPath(), "niimbot-jcps-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(td);
        var strings = new List<IntPtr>();
        IntPtr inst = IntPtr.Zero, txn = IntPtr.Zero;
        try
        {
            File.WriteAllBytes(Path.Combine(td, "niimbot_db.isar"), bytes);
            if (LoadLibrary(Path.GetFullPath(dll)) == IntPtr.Zero)
                throw new Exception("无法加载 x64 Isar 库：" + Marshal.GetLastWin32Error());
            Func<string, IntPtr> u = s =>
            {
                var p = Utf(s);
                strings.Add(p);
                return p;
            };
            Check(isar_instance_create(out inst, u("niimbot_db"), u(td), u(Data.Json().Serialize(schemas)),
                                       1024, 0, 0, 0, 0));
            Check(isar_txn_begin(inst, out txn, 1, 0, 1, 0));
            var result = new Dictionary<string, object>();
            var names = new[] { "NiimBotTemplateCanvasDataModel", "DatasourceModel", "DatasourceContentModel",
                                "DatasourceLinkTemplateModel" };
            var ids = new ulong[] { 13748104880050466384UL, 12130347467900584850UL, 9220948187492656050UL,
                                    7802986246213139351UL };
            for (int i = 0; i < names.Length; i++)
            {
                IntPtr col;
                Check(isar_instance_get_collection(inst, out col, ids[i]));
                var q = isar_qb_build(isar_qb_create(col));
                IntPtr raw = IntPtr.Zero;
                uint len = 0;
                try
                {
                    Check(isar_q_export_json(q, col, txn, u("id"), out raw, out len));
                    var data = new byte[len];
                    Marshal.Copy(raw, data, 0, (int)len);
                    result[names[i]] = Data.Json().DeserializeObject(Encoding.UTF8.GetString(data));
                }
                finally
                {
                    if (raw != IntPtr.Zero)
                        isar_free_json(raw, len);
                    isar_q_free(q);
                }
            }
            result["source"] = source;
            result["source_sha256"] = Data.Hash(bytes);
            result["scan_time"] = DateTime.Now.ToString("o");
            result["install"] = install;
            return result;
        }
        finally
        {
            if (txn != IntPtr.Zero)
                isar_txn_finish(txn, 0);
            if (inst != IntPtr.Zero)
                isar_instance_close(inst);
            foreach (var p in strings)
                Marshal.FreeHGlobal(p);
            try
            {
                Directory.Delete(td, true);
            }
            catch
            {
            }
        }
    }
}
}
