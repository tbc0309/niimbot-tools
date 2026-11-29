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
static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length >= 4 && args[0] == "--scan")
        {
            try
            {
                var result = Native.Scan(args[2], args[3]);
                File.WriteAllText(args[1], Data.Json().Serialize(result), new UTF8Encoding(false));
                return 0;
            }
            catch (Exception e)
            {
                File.WriteAllText(args[1], Data.Json().Serialize(new { error = e.Message }),
                                  new UTF8Encoding(false));
                return 1;
            }
        }
        if (args.Length >= 2 && args[0] == "--test")
        {
            try
            {
                var result = Native.Scan(Data.Install(), Data.Database());
                var rows = Data.Rows(result["NiimBotTemplateCanvasDataModel"])
                               .Where(r => !Data.Yes(r, "isLabel") && !Data.Yes(r, "isDelete"))
                               .ToList();
                Directory.CreateDirectory(args[1]);
                foreach (var row in rows)
                    Export.Write(row, args[1], true, Data.Install(), result);
                File.WriteAllText(
                    Path.Combine(args[1], "test-result.json"),
                    Data.Json().Serialize(
                        new { templates = rows.Count, source_sha256 = Data.S(result, "source_sha256") }),
                    new UTF8Encoding(false));
                return 0;
            }
            catch (Exception e)
            {
                File.WriteAllText(Path.Combine(args[1], "error.txt"), e.ToString());
                return 1;
            }
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
        return 0;
    }
}
}
