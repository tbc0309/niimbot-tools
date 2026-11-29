using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using NiimbotJcps;
using NiimbotPatch;

namespace NiimbotTools.Tests
{
internal static class TestProgram
{
    private static int passed;

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
        passed++;
    }

    private static Spec SyntheticSpec(string path, int size, int extra)
    {
        var original = Enumerable.Range(0, size).Select(i => (byte)(i % 251)).ToArray();
        var patched = new byte[size + extra];
        Array.Copy(original, patched, size);
        var before = original.Skip(8).Take(3).ToArray();
        var after = new byte[] { 99, 88, 77 };
        Array.Copy(after, 0, patched, 8, 3);
        var parts = new List<Part> { new Part { offset = 8, before = Convert.ToBase64String(before),
                                                after = Convert.ToBase64String(after) } };
        if (extra > 0)
        {
            patched[size] = 42;
            parts.Add(new Part { offset = size, before = Convert.ToBase64String(new byte[extra]),
                                 after = Convert.ToBase64String(patched.Skip(size).ToArray()) });
        }
        return new Spec { path = path,
                          originalLength = size,
                          patchedLength = patched.Length,
                          originalHash = Engine.Hash(original),
                          patchedHash = Engine.Hash(patched),
                          parts = parts.ToArray() };
    }

    private static void Reset(string root, Spec[] specs)
    {
        foreach (var spec in specs)
        {
            var target = Path.Combine(root, spec.path);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.WriteAllBytes(
                target, Enumerable.Range(0, spec.originalLength).Select(i => (byte)(i % 251)).ToArray());
        }
    }

    private static void PatchTests(string root)
    {
        var real = Engine.Specs;
        Assert(real.Length == 2 && real.All(s => s.originalHash.Length == 64 && s.patchedHash.Length == 64),
               "Embedded patch definitions missing.");
        foreach (var spec in real.Concat(Engine.LegacySpecs))
            Assert(spec.parts.All(p => p.offset >= 0 && p.offset + Convert.FromBase64String(p.after).Length <=
                                                            spec.patchedLength),
                   "Embedded patch offset outside image.");
        var specs = new[] { SyntheticSpec("native.dll", 128, 32), SyntheticSpec(@"data\app.so", 160, 0) };
        Engine.Specs = specs;
        try
        {
            Reset(root, specs);
            Engine.Change(root, true, false);
            Assert(Engine.Inspect(root).All(k => k == "patched"), "Install failed.");
            Assert(File.Exists(Path.Combine(root, @"NIIMBOT_DM24_Backup\native.dll")),
                   "Original backup missing.");
            Engine.Change(root, true, false);
            Assert(Engine.Inspect(root).All(k => k == "patched"), "Repeat installation is not idempotent.");
            Engine.Change(root, false, false);
            Assert(Engine.Inspect(root).All(k => k == "original"), "Exact restoration failed.");

            bool failed = false;
            using (var locked = new FileStream(Path.Combine(root, specs[1].path), FileMode.Open,
                                               FileAccess.Read, FileShare.Read))
            {
                try
                {
                    Engine.Change(root, true, false);
                }
                catch (IOException)
                {
                    failed = true;
                }
            }
            Assert(failed && Engine.Inspect(root).All(k => k == "original"),
                   "First file was not rolled back when second file was locked.");

            var bad = Path.Combine(root, specs[1].path);
            var bytes = File.ReadAllBytes(bad);
            bytes[20] ^= 1;
            File.WriteAllBytes(bad, bytes);
            failed = false;
            try
            {
                Engine.Change(root, true, false);
            }
            catch
            {
                failed = true;
            }
            Assert(failed && Engine.Hash(File.ReadAllBytes(Path.Combine(root, specs[0].path))) ==
                                 specs[0].originalHash,
                   "Unknown second file must reject before changing first file.");

            Reset(root, specs);
            File.WriteAllBytes(Path.Combine(root, @"NIIMBOT_DM24_Backup\native.dll"), new byte[] { 1, 2, 3 });
            failed = false;
            try
            {
                Engine.Change(root, true, false);
            }
            catch
            {
                failed = true;
            }
            Assert(failed && Engine.Inspect(root).All(k => k == "original"),
                   "Corrupt backup must not be overwritten or installed over.");
        }
        finally
        {
            Engine.Specs = real;
        }
    }

    private static void ExportTests(string root)
    {
        var row = new Dictionary<string, object> {
            { "name", "测试模板 / 示例" },
            { "templateId", "synthetic-001" },
            { "templateVersion", "1.7.0.0" },
            { "width", 50.0 },
            { "height", 12.0 },
            { "elements", "[{\"type\":\"qrcode\",\"codeType\":34,\"correctLevel\":3,\"value\":\"DEMO-123\"},{\"type\":\"qrcode\",\"codeType\":34,\"correctLevel\":2,\"value\":\"FRAME-123\"}]" },
            { "margin", "[0,0,0,0]" },
            { "thumbnail", "" }
        };
        var model = Data.Model(row);
        Assert(Data.Rows(model["elements"]).Count == 2, "Element array decoding failed.");
        Assert(row["elements"] is string, "Normalizing export must not mutate source row.");
        var snapshot = new Dictionary<string, object>();
        var first = Export.Write(row, root, false, root, snapshot);
        var second = Export.Write(row, root, true, root, snapshot);
        Assert(first != second && File.Exists(first) && File.Exists(second),
               "Export overwrote an existing file.");
        using (var zip = ZipFile.OpenRead(first))
        {
            Assert(zip.Entries.Count == 1 && zip.Entries[0].FullName == "template.json",
                   "JCPS ZIP layout changed.");
            using (var reader = new StreamReader(zip.Entries[0].Open(), Encoding.UTF8))
            {
                var loaded = Data.Json().Deserialize<Dictionary<string, object>>(reader.ReadToEnd());
                Assert(Data.S(loaded, "name") == Data.S(row, "name"), "Unicode template name changed.");
                Assert(Data.S(loaded, "templateVersion") == "1.7.0.0", "Template version lost.");
                Assert(Data.S(Data.Rows(loaded["elements"])[1], "correctLevel") == "2",
                       "Framed inversion state lost during JCPS export.");
                var element = Data.Rows(loaded["elements"])[0];
                Assert(Data.S(element, "codeType") == "34" && Data.S(element, "correctLevel") == "3",
                       "Fixed matrix inversion state lost during JCPS export.");
                Assert(Data.S(Data.Rows(loaded["elements"])[0], "value") == "DEMO-123",
                       "Barcode content changed.");
            }
        }
        Assert(
            Directory.Exists(Path.Combine(root, Path.GetFileNameWithoutExtension(second) + ".resources")),
            "Resource sidecar missing.");
        Assert(!Path.GetFileName(first).Contains("/"), "Unsafe filename.");
    }

    [STAThread]
    private static int Main()
    {
        var root = Path.Combine(Path.GetTempPath(), "niimbot-tools-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            PatchTests(Path.Combine(root, "patch"));
            ExportTests(Path.Combine(root, "export"));
            Console.WriteLine("PASS: " + passed +
                              " synthetic checks; no NIIMBOT installation or user database used.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
        finally
        {
            // Only remove the fresh, GUID-named test directory created above.
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }
}
}
