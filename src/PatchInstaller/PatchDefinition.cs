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
public class Part
{
    public int offset;
    public string before;
    public string after;
}
public class Spec
{
    public string path;
    public int originalLength;
    public int patchedLength;
    public string originalHash;
    public string patchedHash;
    public Part[] parts;
}
}
