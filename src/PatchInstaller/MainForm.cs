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
class PatchForm : Form
{
    TextBox path, log;
    Label status;
    Button install, restore, detect, browse;
    bool busy;
    public PatchForm()
    {
        Text = "DATA_MATRIX_24 补丁安装器";
        Font = new Font("Microsoft YaHei UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(760, 520);
        MinimumSize = new Size(700, 540);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(245, 247, 251);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), RowCount = 7,
                                          ColumnCount = 1 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        Controls.Add(root);
        root.Controls.Add(new Label { Text = "DATA_MATRIX_24",
                                      Font = new Font(Font.FontFamily, 20, FontStyle.Bold), AutoSize = true },
                          0, 0);
        root.Controls.Add(new Label { Text = "适用 NIIMBOT 4.2.8 · Windows x64\r\n将 AZTEC 替换为固定 " +
                                             "24×24，支持反色及边框；原 DATA_MATRIX 保留自动尺寸。",
                                      Dock = DockStyle.Fill, ForeColor = Color.FromArgb(71, 84, 103) },
                          0, 1);
        var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 106));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 114));
        path = new TextBox { Anchor = AnchorStyles.Left | AnchorStyles.Right,
                             Margin = new Padding(0, 8, 8, 8), Text = Engine.Detect() };
        detect = Button("自动检测", false, 98);
        browse = Button("选择目录", false, 106);
        detect.Click += (s, e) =>
        {
            path.Text = Engine.Detect();
            RefreshState();
        };
        browse.Click += (s, e) =>
        {
            using (var d = new FolderBrowserDialog { SelectedPath = path.Text }) if (d.ShowDialog() ==
                                                                                     DialogResult.OK)
            {
                path.Text = d.SelectedPath;
                RefreshState();
            }
        };
        path.Leave += (s, e) => RefreshState();
        row.Controls.Add(path, 0, 0);
        row.Controls.Add(detect, 1, 0);
        row.Controls.Add(browse, 2, 0);
        root.Controls.Add(row, 0, 2);
        status = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
                             Font = new Font(Font, FontStyle.Bold) };
        root.Controls.Add(status, 0, 3);
        log = new TextBox { Dock = DockStyle.Fill,   ReadOnly = true,
                            Multiline = true,        ScrollBars = ScrollBars.Vertical,
                            BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        root.Controls.Add(log, 0, 4);
        var buttons =
            new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        install = Button("一键安装补丁", true, 190);
        restore = Button("恢复官方原版", false, 190);
        install.Height = 42;
        restore.Height = 42;
        install.Click += async (s, e) => await Run(true);
        restore.Click += async (s, e) => await Run(false);
        buttons.Controls.Add(install);
        buttons.Controls.Add(restore);
        root.Controls.Add(buttons, 0, 5);
        root.Controls.Add(new Label { Text = "操作前请保存并退出精臣。自动备份原件，不修改模板数据库。\r\n" +
                                             "含 24 模式的模板需要相同补丁；在原版软件中会显示为 AZTEC。",
                                      Dock = DockStyle.Fill, ForeColor = Color.FromArgb(102, 112, 133) },
                          0, 6);
        Shown += (s, e) => RefreshState();
    }
    static Button Button(string text, bool primary, int width)
    {
        var b = new Button { Text = text,
                             Width = width,
                             Height = 36,
                             Margin = new Padding(4, 4, 4, 4),
                             FlatStyle = FlatStyle.Flat,
                             BackColor = primary ? Color.FromArgb(220, 52, 58) : Color.White,
                             ForeColor = primary ? Color.White : Color.FromArgb(52, 64, 84),
                             UseVisualStyleBackColor = false,
                             Cursor = Cursors.Hand };
        b.FlatAppearance.BorderColor = Color.FromArgb(207, 215, 227);
        b.FlatAppearance.BorderSize = primary ? 0 : 1;
        return b;
    }
    void RefreshState()
    {
        if (busy)
            return;
        try
        {
            var states = Engine.Inspect(path.Text);
            bool valid = states.All(x => x != "unknown");
            status.Text = states.All(x => x == "patched")    ? "已安装 24×24 反色及边框补丁"
                          : states.All(x => x == "original") ? "检测到兼容的官方原版"
                          : states.Contains("global")        ? "检测到先前的全局 24×24 补丁"
                          : valid                            ? "检测到兼容文件，可安装或恢复"
                                                             : "文件不匹配，已禁用操作";
            status.ForeColor = valid ? Color.FromArgb(25, 110, 70) : Color.Firebrick;
            install.Enabled = valid && !states.All(x => x == "patched");
            restore.Enabled = valid && !states.All(x => x == "original");
            log.Text =
                "安装目录：" + path.Text + "\r\n\r\n" +
                string.Join("\r\n",
                            Engine.Specs.Select((s, i) => s.path + "：" +
                                                          (states[i] == "patched"    ? "已安装菜单补丁"
                                                           : states[i] == "original" ? "官方原版"
                                                           : states[i] == "global"   ? "旧版全局补丁"
                                                           : states[i] == "legacy"   ? "旧版 PDF417 位置补丁"
                                                                                     : "未知文件"))) +
                "\r\n\r\n安装与恢复前会同时校验两个文件。不同版本或未知修改会拒绝处理。";
        }
        catch (Exception e)
        {
            status.Text = "请定位 NIIMBOT 4.2.8 安装目录";
            status.ForeColor = Color.Firebrick;
            log.Text = e.Message;
            install.Enabled = false;
            restore.Enabled = false;
        }
        install.BackColor = install.Enabled ? Color.FromArgb(220, 52, 58) : Color.FromArgb(225, 230, 238);
        install.ForeColor = install.Enabled ? Color.White : Color.FromArgb(102, 112, 133);
    }
    async Task Run(bool apply)
    {
        if (busy)
            return;
        busy = true;
        install.Enabled = restore.Enabled = detect.Enabled = browse.Enabled = false;
        path.Enabled = false;
        status.Text = apply ? "正在备份并安装…" : "正在恢复原版…";
        try
        {
            string dir = path.Text;
            var message = await Task.Run(() => Engine.Change(dir, apply, true));
            MessageBox.Show(this, message, apply ? "安装完成" : "恢复完成", MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
        }
        catch (UnauthorizedAccessException)
        {
            MessageBox.Show(
                this,
                "该安装目录需要管理员权限。请关闭工具，右键选择“以管理员身份运行”。\r\n请勿更改目录权限。",
                "无法写入", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception e)
        {
            MessageBox.Show(this, e.Message, "操作未完成", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            busy = false;
            detect.Enabled = browse.Enabled = path.Enabled = true;
            RefreshState();
        }
    }
}
}
