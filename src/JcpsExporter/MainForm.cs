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
class MainForm : Form
{
    TextBox install, db, search, output, details;
    DataGridView grid;
    PictureBox preview;
    Label status, previewNote;
    Button refresh, export;
    CheckBox resources;
    Dictionary<string, object> snapshot;
    List<Dictionary<string, object>> rows = new List<Dictionary<string, object>>();
    bool busy;
    bool filling;
    HashSet<string> checkedIds = new HashSet<string>();
    List<Control> actions = new List<Control>();
    Label selection;
    ToolTip tips = new ToolTip();
    public MainForm()
    {
        Text = "精臣 JCPS 导出工具";
        Font = new Font("Microsoft YaHei UI", 9.5F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1160, 780);
        MinimumSize = new Size(1020, 660);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(245, 247, 251);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6,
                                          Padding = new Padding(22, 14, 22, 12) };
        foreach (var h in new[] { 60, 100, 52 })
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 146));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        Controls.Add(root);
        var heading = new Panel { Dock = DockStyle.Fill };
        heading.Controls.Add(new Label { Text = "标签模板导出",
                                         Font = new Font(Font.FontFamily, 17, FontStyle.Bold),
                                         AutoSize = true, Location = new Point(0, 0) });
        heading.Controls.Add(new Label { Text = "预览已保存模板，选择后批量导出 JCPS",
                                         ForeColor = Color.FromArgb(102, 112, 133), AutoSize = true,
                                         Location = new Point(2, 34) });
        root.Controls.Add(heading, 0, 0);
        var top = new TableLayoutPanel { Dock = DockStyle.Fill,
                                         ColumnCount = 3,
                                         RowCount = 2,
                                         BackColor = Color.White,
                                         Padding = new Padding(12, 4, 8, 4),
                                         Margin = new Padding(0, 0, 0, 8) };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146));
        top.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        top.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        install = new TextBox { Text = Data.Install() };
        db = new TextBox { Text = Data.Database() };
        foreach (var t in new[] { install, db })
        {
            t.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            t.Margin = new Padding(0, 7, 12, 7);
        }
        top.Controls.Add(
            new Label { Text = "安装目录", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft },
            0, 0);
        top.Controls.Add(install, 1, 0);
        var browse = Btn("选择安装目录", false, 138);
        browse.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        browse.Click += (s, e) =>
        {
            using (var d = new FolderBrowserDialog { SelectedPath = install.Text }) if (d.ShowDialog() ==
                                                                                        DialogResult.OK)
                install.Text = d.SelectedPath;
        };
        top.Controls.Add(browse, 2, 0);
        top.Controls.Add(
            new Label { Text = "模板数据库", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft },
            0, 1);
        top.Controls.Add(db, 1, 1);
        var choose = Btn("选择备份数据库", false, 138);
        choose.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        choose.Click += async (s, e) =>
        {
            using (var d = new OpenFileDialog { Filter = "Isar 数据库 (*.isar)|*.isar", FileName = db.Text })
            {
                if (d.ShowDialog() == DialogResult.OK)
                {
                    db.Text = d.FileName;
                    await LoadRows();
                }
            }
        };
        top.Controls.Add(choose, 2, 1);
        root.Controls.Add(top, 0, 1);
        var bar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 1,
                                         Margin = new Padding(0, 0, 0, 8) };
        foreach (var w in new[] { 114, 76 })
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, w));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 154));
        refresh = Btn("刷新模板", false, 106);
        refresh.Click += async (s, e) => await LoadRows();
        bar.Controls.Add(refresh, 0, 0);
        bar.Controls.Add(
            new Label { Text = "搜索模板", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter },
            1, 0);
        search = new TextBox { Anchor = AnchorStyles.Left | AnchorStyles.Right,
                               Margin = new Padding(4, 8, 12, 8) };
        search.TextChanged += (s, e) => Fill();
        bar.Controls.Add(search, 2, 0);
        var all = Btn("全选当前列表", false, 104);
        all.Click += (s, e) =>
        {
            foreach (DataGridViewRow r in grid.Rows)
                r.Cells[0].Value = true;
        };
        bar.Controls.Add(all, 3, 0);
        var none = Btn("清空勾选", false, 104);
        none.Click += (s, e) =>
        {
            checkedIds.Clear();
            foreach (DataGridViewRow r in grid.Rows)
                r.Cells[0].Value = false;
            UpdateSelection();
        };
        bar.Controls.Add(none, 4, 0);
        selection = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight,
                                ForeColor = Color.FromArgb(71, 84, 103) };
        bar.Controls.Add(selection, 5, 0);
        root.Controls.Add(bar, 0, 2);
        var split =
            new SplitContainer { Size = new Size(1100, 400), Dock = DockStyle.Fill,  SplitterDistance = 640,
                                 Panel1MinSize = 460,        Panel2MinSize = 280,    SplitterWidth = 10,
                                 BackColor = BackColor,      Margin = new Padding(0) };
        grid = new DataGridView { Dock = DockStyle.Fill,
                                  AllowUserToAddRows = false,
                                  AllowUserToDeleteRows = false,
                                  RowHeadersVisible = false,
                                  SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                                  MultiSelect = false,
                                  BackgroundColor = Color.White,
                                  BorderStyle = BorderStyle.None,
                                  CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                                  GridColor = Color.FromArgb(234, 238, 244),
                                  AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                                  EnableHeadersVisualStyles = false,
                                  ColumnHeadersHeight = 40,
                                  ColumnHeadersHeightSizeMode =
                                      DataGridViewColumnHeadersHeightSizeMode.DisableResizing };
        grid.RowTemplate.Height = 36;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(234, 239, 246);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(52, 64, 84);
        grid.ColumnHeadersDefaultCellStyle.Font = new Font(Font, FontStyle.Bold);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(223, 235, 255);
        grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(26, 50, 88);
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 251, 254);
        grid.Columns.Add(
            new DataGridViewCheckBoxColumn { HeaderText = "选择", Width = 52,
                                             AutoSizeMode = DataGridViewAutoSizeColumnMode.None });
        grid.Columns.Add("name", "模板名称");
        grid.Columns.Add("size", "尺寸 mm");
        grid.Columns.Add("version", "版本");
        grid.Columns.Add("id", "模板 ID");
        grid.Columns[1].FillWeight = 180;
        grid.Columns[2].FillWeight = 110;
        grid.Columns[3].FillWeight = 90;
        grid.Columns[4].FillWeight = 120;
        for (int i = 1; i < grid.Columns.Count; i++)
            grid.Columns[i].ReadOnly = true;
        grid.SelectionChanged += (s, e) => ShowPreview();
        grid.CurrentCellDirtyStateChanged += (s, e) =>
        {
            if (grid.IsCurrentCellDirty)
                grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        grid.CellValueChanged += (s, e) =>
        {
            if (filling || e.RowIndex < 0 || e.ColumnIndex != 0)
                return;
            var r = grid.Rows[e.RowIndex];
            var row = r.Tag as Dictionary<string, object>;
            if (row != null)
            {
                var id = Data.S(row, "templateId");
                if (Convert.ToBoolean(r.Cells[0].Value ?? false))
                    checkedIds.Add(id);
                else
                    checkedIds.Remove(id);
            }
            UpdateSelection();
        };
        split.Panel1.Controls.Add(grid);
        var pane = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1,
                                          Margin = new Padding(0) };
        pane.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        pane.RowStyles.Add(new RowStyle(SizeType.Percent, 64));
        pane.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        pane.RowStyles.Add(new RowStyle(SizeType.Percent, 36));
        pane.Controls.Add(
            new Label { Text = "模板预览", Font = new Font(Font, FontStyle.Bold), Dock = DockStyle.Fill }, 0,
            0);
        preview = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom,
                                   BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle,
                                   Margin = new Padding(0) };
        previewNote = new Label { Dock = DockStyle.Fill, ForeColor = Color.DimGray, Text = "选择模板查看预览",
                                  Padding = new Padding(0, 6, 0, 0), Margin = new Padding(0) };
        details = new TextBox { Dock = DockStyle.Fill,   ReadOnly = true,
                                Multiline = true,        ScrollBars = ScrollBars.Vertical,
                                BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle,
                                Margin = new Padding(0) };
        pane.Controls.Add(preview, 0, 1);
        pane.Controls.Add(previewNote, 0, 2);
        pane.Controls.Add(details, 0, 3);
        split.Panel2.Controls.Add(pane);
        root.Controls.Add(split, 0, 3);
        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 4,
                                            Margin = new Padding(0, 8, 0, 0) };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        foreach (var h in new[] { 25, 44, 44, 25 })
            bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
        var outlabel =
            new Label { Text = "导出位置", Font = new Font(Font, FontStyle.Bold), Dock = DockStyle.Fill };
        bottom.Controls.Add(outlabel, 0, 0);
        output = new TextBox { Anchor = AnchorStyles.Left | AnchorStyles.Right,
                               Text = Path.Combine(
                                   Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                                   "NIIMBOT_JCPS导出"),
                               Margin = new Padding(0, 8, 12, 8) };
        bottom.Controls.Add(output, 0, 1);
        var folder = Btn("选择导出位置", false, 132);
        folder.Click += (s, e) =>
        {
            using (var d = new FolderBrowserDialog { SelectedPath = output.Text }) if (d.ShowDialog() ==
                                                                                       DialogResult.OK)
                output.Text = d.SelectedPath;
        };
        bottom.Controls.Add(folder, 1, 1);
        var open = Btn("打开导出文件夹", false, 182);
        open.Click += (s, e) =>
        {
            try
            {
                Directory.CreateDirectory(output.Text);
                Process.Start("explorer.exe", Quote(output.Text));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "无法打开文件夹");
            }
        };
        bottom.Controls.Add(open, 2, 1);
        resources = new CheckBox { Text = "同时备份本地关联资源", Checked = true, AutoSize = true,
                                   Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 0, 0) };
        bottom.Controls.Add(resources, 0, 2);
        export = Btn("请选择模板", true, 182);
        export.Height = 40;
        export.Font = new Font(Font, FontStyle.Bold);
        export.Click += async (s, e) => await ExportRows();
        bottom.Controls.Add(export, 2, 2);
        var hint = new Label { Text = "仅导出已保存模板。建议保存并退出精臣后刷新；预览使用已保存缩略图。",
                               AutoSize = true, ForeColor = Color.FromArgb(102, 112, 133),
                               Margin = new Padding(0, 4, 0, 0) };
        bottom.Controls.Add(hint, 0, 3);
        bottom.SetColumnSpan(hint, 3);
        root.Controls.Add(bottom, 0, 4);
        status = new Label { Text = "就绪", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(71, 84, 103) };
        root.Controls.Add(status, 0, 5);
        tips.SetToolTip(choose, "选择离线备份中的 .isar 文件，选择后自动刷新模板。");
        tips.SetToolTip(all, "只勾选当前搜索结果；已勾选的其他模板会保留。");
        tips.SetToolTip(none, "清空全部勾选，包括被搜索条件隐藏的模板。");
        tips.SetToolTip(resources, "将可找到的本地图片、字体及数据源信息另存到 resources 文件夹。");
        tips.SetToolTip(export, "导出所有已勾选模板，包括当前搜索结果之外的已选模板。");
        actions.AddRange(new Control[] { browse, choose, all, none, folder, open, install, db, search, output,
                                         resources });
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Size = new Size(Math.Min(Width, Math.Max(MinimumSize.Width, area.Width - 16)),
                        Math.Min(Height, Math.Max(MinimumSize.Height, area.Height - 16)));
        UpdateSelection();
        Shown += async (s, e) => await LoadRows();
    }
    Button Btn(string text, bool primary, int width)
    {
        var b = new Button { Text = text,
                             Width = width,
                             Height = 36,
                             FlatStyle = FlatStyle.Flat,
                             BackColor = primary ? Color.FromArgb(220, 52, 58) : Color.White,
                             ForeColor = primary ? Color.White : Color.FromArgb(52, 64, 84),
                             Cursor = Cursors.Hand,
                             Margin = new Padding(4, 3, 4, 3),
                             UseVisualStyleBackColor = false };
        b.FlatAppearance.BorderSize = primary ? 0 : 1;
        b.FlatAppearance.BorderColor = Color.FromArgb(207, 215, 227);
        b.FlatAppearance.MouseOverBackColor =
            primary ? Color.FromArgb(191, 36, 43) : Color.FromArgb(234, 241, 252);
        b.FlatAppearance.MouseDownBackColor =
            primary ? Color.FromArgb(169, 28, 35) : Color.FromArgb(215, 228, 247);
        return b;
    }
    void UpdateSelection()
    {
        if (selection != null)
            selection.Text = "已选 " + checkedIds.Count + " / 显示 " + (grid == null ? 0 : grid.Rows.Count);
        if (export != null)
        {
            export.Text = checkedIds.Count > 0 ? "导出已选（" + checkedIds.Count + "）" : "请选择模板";
            export.Enabled = !busy && snapshot != null && checkedIds.Count > 0;
            export.BackColor = export.Enabled ? Color.FromArgb(220, 52, 58) : Color.FromArgb(225, 230, 238);
            export.ForeColor = export.Enabled ? Color.White : Color.FromArgb(102, 112, 133);
        }
    }

    static string Quote(string s)
    {
        return "\"" + s.Replace("\"", "") + "\"";
    }
    void SetBusy(bool v, string text)
    {
        busy = v;
        refresh.Enabled = !v;
        foreach (var c in actions)
            c.Enabled = !v;
        status.Text = text;
        Cursor = v ? Cursors.WaitCursor : Cursors.Default;
        UpdateSelection();
    }
    async Task LoadRows()
    {
        if (busy)
            return;
        SetBusy(true, "正在复制并读取模板数据库…");
        var result = Path.Combine(Path.GetTempPath(), "jcps-scan-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var start =
                new ProcessStartInfo(Application.ExecutablePath,
                                     "--scan " + Quote(result) + " " + Quote(install.Text) + " " +
                                         Quote(db.Text)) { UseShellExecute = false, CreateNoWindow = true };
            int code = await Task.Run(() =>
                                      {
                                          using (var p = Process.Start(start))
                                          {
                                              if (!p.WaitForExit(60000))
                                              {
                                                  p.Kill();
                                                  throw new Exception("读取超时，请退出精臣后重试。");
                                              }
                                              return p.ExitCode;
                                          }
                                      });
            if (!File.Exists(result))
                throw new Exception("读取进程未返回结果。请确认 x64 Isar 库及数据库版本。");
            var text = File.ReadAllText(result, Encoding.UTF8);
            snapshot = Data.Json().Deserialize<Dictionary<string, object>>(text);
            if (code != 0)
                throw new Exception(Data.S(snapshot, "error"));
            rows = Data.Rows(snapshot["NiimBotTemplateCanvasDataModel"])
                       .Where(r => !Data.Yes(r, "isLabel") && !Data.Yes(r, "isDelete") &&
                                   Data.Model(r).ContainsKey("elements") &&
                                   Data.Model(r)["elements"] is IEnumerable &&
                                   !(Data.Model(r)["elements"] is string))
                       .OrderByDescending(r => Data.S(r, "updateTime"))
                       .ToList();
            checkedIds.IntersectWith(rows.Select(r => Data.S(r, "templateId")));
            Fill();
            status.Text = "已读取 " + rows.Count + " 个已保存模板 · 数据源只读副本 · " +
                          DateTime.Now.ToString("HH:mm:ss");
        }
        catch (Exception ex)
        {
            snapshot = null;
            rows.Clear();
            checkedIds.Clear();
            Fill();
            status.Text = "读取失败";
            MessageBox.Show(this, ex.Message, "无法读取模板", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            try
            {
                File.Delete(result);
            }
            catch
            {
            }
            SetBusy(false, status.Text);
        }
    }
    void Fill()
    {
        if (grid == null)
            return;
        filling = true;
        try
        {
            grid.Rows.Clear();
            var query = search.Text.Trim();
            foreach (var r in rows)
            {
                if (query.Length > 0 && (Data.S(r, "name") + " " + Data.S(r, "templateId"))
                                                .IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                int i = grid.Rows.Add(checkedIds.Contains(Data.S(r, "templateId")), Data.S(r, "name"),
                                      Data.S(r, "width") + " × " + Data.S(r, "height"),
                                      Data.S(r, "templateVersion"), Data.S(r, "templateId"));
                grid.Rows[i].Tag = r;
            }
        }
        finally
        {
            filling = false;
        }
        ShowPreview();
        UpdateSelection();
    }
    void ShowPreview()
    {
        if (preview == null || details == null)
            return;
        var old = preview.Image;
        preview.Image = null;
        if (old != null)
            old.Dispose();
        if (grid.CurrentRow == null || grid.CurrentRow.Tag == null)
        {
            details.Text = "";
            return;
        }
        var row = (Dictionary<string, object>)grid.CurrentRow.Tag;
        bool thumb = false;
        foreach (var key in new[] { "thumbnail", "localBackground" })
        {
            var path = Data.S(row, key);
            if (!File.Exists(path))
                continue;
            try
            {
                using (var ms = new MemoryStream(File.ReadAllBytes(path))) using (
                    var image = Image.FromStream(ms)) preview.Image = new Bitmap(image);
                thumb = true;
                break;
            }
            catch
            {
            }
        }
        if (!thumb)
            preview.Image = Sketch(Data.Model(row));
        previewNote.Text = thumb ? "已保存缩略图（非实时渲染）" : "布局示意：无可用缩略图，条码方框不供扫描";
        var elems = Data.Rows(Data.Model(row).ContainsKey("elements") ? Data.Model(row)["elements"] : null);
        details.Text = Data.S(row, "name") + "\r\n" + Data.S(row, "width") + " × " + Data.S(row, "height") +
                       " mm · 版本 " + Data.S(row, "templateVersion") + "\r\nID " +
                       Data.S(row, "templateId") + "\r\n更新 " + Data.S(row, "updateTime") + "\r\n\r\n" +
                       string.Join("\r\n", elems.Select(e => Data.S(e, "type") + ": " + Data.S(e, "value")));
    }
    static Image Sketch(Dictionary<string, object> row)
    {
        var image = new Bitmap(900, 430);
        using (var g = Graphics.FromImage(image))
        {
            g.Clear(Color.FromArgb(238, 241, 245));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            double w = Math.Max(1, Data.Num(row, "width")), h = Math.Max(1, Data.Num(row, "height"));
            float sc = (float)Math.Min(840 / w, 370 / h);
            float left = (900 - (float)w * sc) / 2, top = (430 - (float)h * sc) / 2;
            g.FillRectangle(Brushes.White, left, top, (float)w * sc, (float)h * sc);
            g.DrawRectangle(Pens.Silver, left, top, (float)w * sc, (float)h * sc);
            foreach (var e in Data.Rows(row.ContainsKey("elements") ? row["elements"] : null))
            {
                float x = left + (float)Data.Num(e, "x") * sc, y = top + (float)Data.Num(e, "y") * sc,
                      ew = (float)Math.Max(1, Data.Num(e, "width")) * sc,
                      eh = (float)Math.Max(1, Data.Num(e, "height")) * sc;
                g.DrawRectangle(Pens.Gray, x, y, ew, eh);
                using (var font =
                           new Font("Microsoft YaHei UI",
                                    Math.Max(7, Math.Min(18, (float)Data.Num(e, "fontSize") * sc / 2))))
                    g.DrawString(Data.S(e, "type") == "text" ? Data.S(e, "value") : Data.S(e, "type"), font,
                                 Brushes.Black, new RectangleF(x, y, ew, eh));
            }
        }
        return image;
    }
    async Task ExportRows()
    {
        if (busy || snapshot == null)
            return;
        grid.EndEdit();
        var chosen = rows.Where(r => checkedIds.Contains(Data.S(r, "templateId"))).ToList();
        if (chosen.Count == 0)
        {
            MessageBox.Show(this, "请先勾选要导出的模板。", "选择模板");
            return;
        }
        var dest = output.Text.Trim();
        if (dest.Length == 0)
        {
            MessageBox.Show(this, "请选择导出文件夹。");
            return;
        }
        bool res = resources.Checked;
        string app = Data.S(snapshot, "install");
        SetBusy(true, "正在导出 " + chosen.Count + " 个模板…");
        try
        {
            var paths =
                await Task.Run(() => chosen.Select(r => Export.Write(r, dest, res, app, snapshot)).ToArray());
            status.Text = "导出完成：" + paths.Length + " 个 JCPS · " + dest;
            MessageBox.Show(this,
                            "已导出 " + paths.Length + " 个模板。\r\n" + dest +
                                "\r\n\r\n同名文件自动编号，不覆盖已有导出。",
                            "导出完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            status.Text = "导出未全部完成";
            MessageBox.Show(this, ex.Message + "\r\n已成功导出的文件会保留。", "导出失败",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            SetBusy(false, status.Text);
        }
    }
}
}
