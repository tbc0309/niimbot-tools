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
static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--selftest")
        {
            Directory.CreateDirectory(args[1]);
            try
            {
                var root = Path.Combine(args[1], "fixture");
                Directory.CreateDirectory(root);
                foreach (var s in Engine.Specs)
                {
                    string original = Path.Combine(args[1], "original", s.path);
                    string target = Path.Combine(root, s.path);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(original, target, true);
                }
                Engine.Change(root, true, false);
                if (!Engine.Inspect(root).All(x => x == "patched"))
                    throw new Exception("Install test failed");
                Engine.Change(root, true, false);
                Engine.Change(root, false, false);
                if (!Engine.Inspect(root).All(x => x == "original"))
                    throw new Exception("Restore test failed");
                var nativePath = Path.Combine(root, Engine.Specs[0].path);
                var global = File.ReadAllBytes(nativePath);
                byte[] oldGlobal = { 0x41, 0xb8, 0x08, 0, 0, 0, 0x90 };
                Array.Copy(oldGlobal, 0, global, 0xcfd70, oldGlobal.Length);
                if (Engine.Hash(global) != Engine.GlobalHash)
                    throw new Exception("Global fixture mismatch");
                File.WriteAllBytes(nativePath, global);
                Engine.Change(root, true, false);
                if (!Engine.Inspect(root).All(x => x == "patched"))
                    throw new Exception("Global upgrade failed");
                Engine.Change(root, false, false);
                for (int legacyIndex = 0; legacyIndex < Engine.LegacySpecs.Length; legacyIndex += 2)
                {
                    foreach (var legacy in Engine.LegacySpecs.Skip(legacyIndex).Take(2))
                    {
                        var original = File.ReadAllBytes(Path.Combine(args[1], "original", legacy.path));
                        File.WriteAllBytes(Path.Combine(root, legacy.path), Engine.Patched(legacy, original));
                    }
                    if (!Engine.Inspect(root).All(x => x == "legacy" || x == "patched") ||
                        !Engine.Inspect(root).Any(x => x == "legacy"))
                        throw new Exception("Compatible patch recognition failed");
                    Engine.Change(root, true, false);
                    if (!Engine.Inspect(root).All(x => x == "patched"))
                        throw new Exception("Compatible patch upgrade failed");
                    Engine.Change(root, false, false);
                }
                bool rolledBack = false;
                using (var locked = new FileStream(Path.Combine(root, Engine.Specs[1].path), FileMode.Open,
                                                   FileAccess.Read, FileShare.Read))
                {
                    try
                    {
                        Engine.Change(root, true, false);
                    }
                    catch (IOException)
                    {
                        rolledBack = true;
                    }
                }
                if (!rolledBack || !Engine.Inspect(root).All(x => x == "original"))
                    throw new Exception("Paired rollback failed");
                var bad = Path.Combine(root, Engine.Specs[1].path);
                var bytes = File.ReadAllBytes(bad);
                bytes[100] ^= 1;
                File.WriteAllBytes(bad, bytes);
                string before = Engine.Hash(File.ReadAllBytes(Path.Combine(root, Engine.Specs[0].path)));
                bool rejected = false;
                try
                {
                    Engine.Change(root, true, false);
                }
                catch
                {
                    rejected = true;
                }
                if (!rejected ||
                    before != Engine.Hash(File.ReadAllBytes(Path.Combine(root, Engine.Specs[0].path))))
                    throw new Exception("Tamper guard failed");
                File.WriteAllText(Path.Combine(args[1], "result.txt"),
                                  "PASS: install, repeat install, restore original, upgrade global and " +
                                      "legacy PDF417 patches, rollback first " +
                                      "file when second file is locked, reject unknown file without " +
                                      "changing companion file.");
                return 0;
            }
            catch (Exception e)
            {
                File.WriteAllText(Path.Combine(args[1], "result.txt"), e.ToString());
                return 1;
            }
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new PatchForm());
        return 0;
    }
}
}
