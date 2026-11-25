using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace DRCOM;

public sealed class MainForm : Form
{
    private readonly TextBox pathBox = new();
    private readonly ListView files = new();
    private readonly Label status = new();
    private readonly Label help = new();
    private string currentPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private SortMode sortMode = SortMode.Name;
    private bool sortAscending = true;

    private enum SortMode { Name, Extension, Size, Date }

    public MainForm()
    {
        Text = "DR.COM - DOS File Manager";
        MinimumSize = new Size(900, 560);
        Size = new Size(1120, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(0, 0, 128);
        ForeColor = Color.White;
        Font = new Font("Consolas", 10F);
        KeyPreview = true;

        var banner = new Label
        {
            Text = " DR.COM  -  DIRECTORY / FILE MANAGEMENT ",
            Dock = DockStyle.Top, Height = 38, TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(0, 0, 64), ForeColor = Color.Yellow,
            Font = new Font("Consolas", 14F, FontStyle.Bold)
        };

        var pathPanel = new Panel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(10, 7, 10, 5) };
        var pathLabel = new Label { Text = "PATH:", AutoSize = true, Location = new Point(10, 10), ForeColor = Color.White };
        pathBox.SetBounds(75, 5, 900, 28);
        pathBox.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        pathBox.BackColor = Color.Black;
        pathBox.ForeColor = Color.Lime;
        pathBox.BorderStyle = BorderStyle.FixedSingle;
        pathBox.Font = new Font("Consolas", 10F);
        pathBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { Navigate(pathBox.Text); e.SuppressKeyPress = true; }
        };
        pathPanel.Controls.Add(pathLabel);
        pathPanel.Controls.Add(pathBox);
        pathPanel.Resize += (_, _) => pathBox.Width = pathPanel.ClientSize.Width - 90;

        files.Dock = DockStyle.Fill;
        files.View = View.Details;
        files.FullRowSelect = true;
        files.MultiSelect = true;
        files.HideSelection = false;
        files.BorderStyle = BorderStyle.FixedSingle;
        files.BackColor = Color.Black;
        files.ForeColor = Color.White;
        files.Font = new Font("Consolas", 10F);
        files.Columns.Add("NAME", 390);
        files.Columns.Add("EXT", 65);
        files.Columns.Add("SIZE", 110, HorizontalAlignment.Right);
        files.Columns.Add("DATE", 105);
        files.Columns.Add("TIME", 90);
        files.Columns.Add("ATTR", 90);
        files.DoubleClick += (_, _) => OpenSelected();
        files.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { OpenSelected(); e.SuppressKeyPress = true; }
            if (e.KeyCode == Keys.Delete) { DeleteSelected(); e.SuppressKeyPress = true; }
        };

        status.Dock = DockStyle.Bottom;
        status.Height = 28;
        status.Padding = new Padding(10, 5, 0, 0);
        status.BackColor = Color.FromArgb(0, 0, 64);
        status.ForeColor = Color.White;

        help.Dock = DockStyle.Bottom;
        help.Height = 34;
        help.TextAlign = ContentAlignment.MiddleCenter;
        help.BackColor = Color.FromArgb(0, 0, 64);
        help.ForeColor = Color.Yellow;
        help.Text = "F2 COPY   F3 VIEW   F4 RENAME   F5 DELETE   F6 ATTR   F7 SORT   F8 UP   F9 REFRESH   F10 EXIT";

        Controls.Add(files);
        Controls.Add(help);
        Controls.Add(status);
        Controls.Add(pathPanel);
        Controls.Add(banner);

        Shown += (_, _) => Navigate(currentPath);
        files.Resize += (_, _) => ResizeColumns();
    }

    private void ResizeColumns()
    {
        if (files.Columns.Count == 6)
            files.Columns[0].Width = Math.Max(260, files.ClientSize.Width - 470);
    }

    private void Navigate(string path)
    {
        try
        {
            var full = Path.GetFullPath(Environment.ExpandEnvironmentVariables(path.Trim().Trim('"')));
            if (!Directory.Exists(full))
            {
                MessageBox.Show($"Directory not found:\n{full}", "DR.COM", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            currentPath = full;
            pathBox.Text = currentPath;
            RefreshDirectory();
        }
        catch (Exception ex) { ShowError("Cannot open directory", ex); }
    }

    private void RefreshDirectory()
    {
        files.BeginUpdate();
        files.Items.Clear();
        try
        {
            var entries = new List<FileSystemInfo>();
            var dir = new DirectoryInfo(currentPath);
            if (dir.Parent != null)
            {
                var up = new ListViewItem("..") { Tag = dir.Parent.FullName, ForeColor = Color.Cyan };
                up.SubItems.Add("<DIR>"); up.SubItems.Add(""); up.SubItems.Add(""); up.SubItems.Add(""); up.SubItems.Add("");
                files.Items.Add(up);
            }

            foreach (var d in dir.EnumerateDirectories())
                entries.Add(d);
            foreach (var f in dir.EnumerateFiles())
                entries.Add(f);

            entries = SortEntries(entries);
            foreach (var entry in entries)
            {
                bool isDir = (entry.Attributes & FileAttributes.Directory) != 0;
                string ext = isDir ? "<DIR>" : entry.Extension.TrimStart('.').ToUpperInvariant();
                string size = isDir ? "<DIR>" : FormatSize(((FileInfo)entry).Length);
                string attr = FormatAttributes(entry.Attributes);
                var item = new ListViewItem(entry.Name) { Tag = entry.FullName, ForeColor = isDir ? Color.Cyan : Color.White };
                item.SubItems.Add(ext);
                item.SubItems.Add(size);
                item.SubItems.Add(entry.LastWriteTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                item.SubItems.Add(entry.LastWriteTime.ToString("HH:mm", CultureInfo.InvariantCulture));
                item.SubItems.Add(attr);
                files.Items.Add(item);
            }

            long totalBytes = 0;
            int fileCount = 0, dirCount = 0;
            foreach (var e in entries)
            {
                if ((e.Attributes & FileAttributes.Directory) != 0) dirCount++;
                else { fileCount++; try { totalBytes += ((FileInfo)e).Length; } catch { } }
            }
            status.Text = $" {dirCount} DIR(S)   {fileCount} FILE(S)   {FormatSize(totalBytes)}   |   SORT: {sortMode.ToString().ToUpperInvariant()} {(sortAscending ? "ASC" : "DESC")}";
        }
        catch (Exception ex) { ShowError("Unable to read directory", ex); }
        finally { files.EndUpdate(); }
        ResizeColumns();
    }

    private List<FileSystemInfo> SortEntries(List<FileSystemInfo> entries)
    {
        IEnumerable<FileSystemInfo> ordered = sortMode switch
        {
            SortMode.Extension => entries.OrderBy(x => x is DirectoryInfo ? "" : x.Extension, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase),
            SortMode.Size => entries.OrderBy(x => x is DirectoryInfo ? -1L : SafeLength((FileInfo)x)),
            SortMode.Date => entries.OrderBy(x => x.LastWriteTime),
            _ => entries.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
        };
        if (!sortAscending) ordered = ordered.Reverse();
        return ordered.ToList();
    }

    private static long SafeLength(FileInfo f) { try { return f.Length; } catch { return 0; } }
    private static string FormatSize(long n) => n.ToString("N0", CultureInfo.InvariantCulture);
    private static string FormatAttributes(FileAttributes a)
    {
        var s = "";
        if (a.HasFlag(FileAttributes.ReadOnly)) s += "R";
        if (a.HasFlag(FileAttributes.Hidden)) s += "H";
        if (a.HasFlag(FileAttributes.System)) s += "S";
        if (a.HasFlag(FileAttributes.Archive)) s += "A";
        return s.Length == 0 ? "-" : s;
    }

    private string[] SelectedPaths() => files.SelectedItems.Cast<ListViewItem>()
        .Where(i => i.Text != ".." && i.Tag is string).Select(i => (string)i.Tag!).ToArray();

    private void OpenSelected()
    {
        if (files.SelectedItems.Count != 1) return;
        var item = files.SelectedItems[0];
        if (item.Text == "..")
        {
            var parent = item.Tag as string;
            if (parent != null) Navigate(parent);
            return;
        }
        if (item.Tag is not string path) return;
        if (Directory.Exists(path)) Navigate(path);
        else ViewFile(path);
    }

    private void CopySelected()
    {
        var selected = SelectedPaths();
        if (selected.Length == 0) { Info("Select one or more files or folders first."); return; }
        using var dialog = new FolderBrowserDialog { Description = "Choose the destination folder", UseDescriptionForTitle = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        int copied = 0;
        try
        {
            foreach (var source in selected)
            {
                string dest = Path.Combine(dialog.SelectedPath, Path.GetFileName(source.TrimEnd(Path.DirectorySeparatorChar)));
                if (Directory.Exists(source)) CopyDirectory(source, dest);
                else File.Copy(source, GetNonClobberPath(dest), false);
                copied++;
            }
            Info($"Copied {copied} item(s) to:\n{dialog.SelectedPath}");
            RefreshDirectory();
        }
        catch (Exception ex) { ShowError("Copy operation stopped", ex); }
    }

    private static string GetNonClobberPath(string path)
    {
        if (!File.Exists(path) && !Directory.Exists(path)) return path;
        string dir = Path.GetDirectoryName(path)!;
        string name = Path.GetFileNameWithoutExtension(path);
        string ext = Path.GetExtension(path);
        for (int i = 1; i < 10000; i++)
        {
            string candidate = Path.Combine(dir, $"{name} ({i}){ext}");
            if (!File.Exists(candidate) && !Directory.Exists(candidate)) return candidate;
        }
        throw new IOException("Could not create a unique destination filename.");
    }

    private static void CopyDirectory(string source, string destination)
    {
        if (Directory.Exists(destination)) destination = GetNonClobberPath(destination);
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.GetFiles(source))
            File.Copy(file, GetNonClobberPath(Path.Combine(destination, Path.GetFileName(file))), false);
        foreach (string directory in Directory.GetDirectories(source))
            CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
    }

    private void DeleteSelected()
    {
        var selected = SelectedPaths();
        if (selected.Length == 0) { Info("Select one or more items first."); return; }
        if (MessageBox.Show(this, $"Permanently delete {selected.Length} selected item(s)?\n\nThis does not use the Recycle Bin.", "Confirm Delete",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try
        {
            foreach (var p in selected)
            {
                if (Directory.Exists(p)) Directory.Delete(p, true);
                else if (File.Exists(p))
                {
                    File.SetAttributes(p, FileAttributes.Normal);
                    File.Delete(p);
                }
            }
            RefreshDirectory();
        }
        catch (Exception ex) { ShowError("Delete operation stopped", ex); }
    }

    private void RenameSelected()
    {
        var selected = SelectedPaths();
        if (selected.Length != 1) { Info("Select exactly one item to rename."); return; }
        string oldPath = selected[0];
        string oldName = Path.GetFileName(oldPath);
        string? newName = PromptDialog.Show(this, "Rename", "New name:", oldName);
        if (string.IsNullOrWhiteSpace(newName) || newName == oldName) return;
        if (newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || newName is "." or "..")
        { Info("That name contains invalid characters."); return; }
        string newPath = Path.Combine(Path.GetDirectoryName(oldPath)!, newName);
        try
        {
            if (Directory.Exists(oldPath)) Directory.Move(oldPath, newPath);
            else File.Move(oldPath, newPath);
            RefreshDirectory();
        }
        catch (Exception ex) { ShowError("Rename failed", ex); }
    }

    private void ViewFile(string path)
    {
        try
        {
            const int maxBytes = 2 * 1024 * 1024;
            var info = new FileInfo(path);
            byte[] bytes;
            using (var stream = File.OpenRead(path))
            {
                int count = (int)Math.Min(stream.Length, maxBytes);
                bytes = new byte[count];
                stream.ReadExactly(bytes);
            }

            bool binary = bytes.Take(Math.Min(bytes.Length, 4096)).Any(b => b == 0);
            string content;
            if (binary)
            {
                var sb = new StringBuilder();
                for (int i = 0; i < bytes.Length; i += 16)
                {
                    var line = bytes.Skip(i).Take(16).ToArray();
                    sb.Append($"{i:X8}  ");
                    sb.Append(string.Join(" ", line.Select(b => b.ToString("X2"))).PadRight(47));
                    sb.Append("  ");
                    sb.Append(new string(line.Select(b => b >= 32 && b <= 126 ? (char)b : '.').ToArray()));
                    sb.AppendLine();
                }
                content = sb.ToString();
            }
            else content = new UTF8Encoding(false, false).GetString(bytes);

            using var viewer = new Form
            {
                Text = $"DR.COM - VIEW: {path}", Size = new Size(950, 650),
                StartPosition = FormStartPosition.CenterParent, BackColor = Color.Black, ForeColor = Color.White,
                Font = new Font("Consolas", 10F)
            };
            var text = new TextBox
            {
                Multiline = true, ReadOnly = true, WordWrap = false, ScrollBars = ScrollBars.Both,
                Dock = DockStyle.Fill, BackColor = Color.Black, ForeColor = Color.LightGreen,
                Font = new Font("Consolas", 10F), Text = content
            };
            var footer = new Label
            {
                Dock = DockStyle.Bottom, Height = 28,
                Text = $" {info.Name} | {FormatSize(info.Length)} bytes | {(info.Length > maxBytes ? "Showing first 2 MB" : "End of file")}",
                BackColor = Color.FromArgb(0, 0, 64), ForeColor = Color.Yellow, TextAlign = ContentAlignment.MiddleLeft
            };
            viewer.Controls.Add(text);
            viewer.Controls.Add(footer);
            viewer.ShowDialog(this);
        }
        catch (Exception ex) { ShowError("Cannot view file", ex); }
    }

    private void AttributesSelected()
    {
        var selected = SelectedPaths();
        if (selected.Length != 1) { Info("Select exactly one file or folder to change attributes."); return; }
        string p = selected[0];
        try
        {
            var attrs = File.GetAttributes(p);
            using var dlg = new Form
            {
                Text = "DR.COM - File Attributes", FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(310, 205),
                MaximizeBox = false, MinimizeBox = false, BackColor = Color.FromArgb(0, 0, 128), ForeColor = Color.White
            };
            var name = new Label { Text = Path.GetFileName(p), Left = 12, Top = 12, Width = 280, ForeColor = Color.Yellow };
            var readOnly = new CheckBox { Text = "Read-only (R)", Left = 18, Top = 42, Checked = attrs.HasFlag(FileAttributes.ReadOnly), AutoSize = true };
            var hidden = new CheckBox { Text = "Hidden (H)", Left = 18, Top = 68, Checked = attrs.HasFlag(FileAttributes.Hidden), AutoSize = true };
            var archive = new CheckBox { Text = "Archive (A)", Left = 155, Top = 42, Checked = attrs.HasFlag(FileAttributes.Archive), AutoSize = true };
            var system = new CheckBox { Text = "System (S)", Left = 155, Top = 68, Checked = attrs.HasFlag(FileAttributes.System), AutoSize = true };
            var ok = new Button { Text = "Apply", Left = 105, Top = 125, Width = 85, DialogResult = DialogResult.OK };
            dlg.Controls.AddRange([name, readOnly, hidden, archive, system, ok]);
            dlg.AcceptButton = ok;
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                var next = attrs & ~(FileAttributes.ReadOnly | FileAttributes.Hidden | FileAttributes.Archive | FileAttributes.System);
                if (readOnly.Checked) next |= FileAttributes.ReadOnly;
                if (hidden.Checked) next |= FileAttributes.Hidden;
                if (archive.Checked) next |= FileAttributes.Archive;
                if (system.Checked) next |= FileAttributes.System;
                File.SetAttributes(p, next);
                RefreshDirectory();
            }
        }
        catch (Exception ex) { ShowError("Unable to change attributes", ex); }
    }

    private void ShowInfo()
    {
        if (files.SelectedItems.Count != 1) return;
        var p = files.SelectedItems[0].Tag as string;
        if (p == null || (!File.Exists(p) && !Directory.Exists(p))) return;
        try
        {
            var a = File.GetAttributes(p);
            var isDir = a.HasFlag(FileAttributes.Directory);
            var details = isDir
                ? $"Directory: {p}\nCreated: {Directory.GetCreationTime(p)}\nModified: {Directory.GetLastWriteTime(p)}"
                : $"File: {p}\nSize: {new FileInfo(p).Length:N0} bytes\nCreated: {File.GetCreationTime(p)}\nModified: {File.GetLastWriteTime(p)}";
            details += $"\nAttributes: {a}\n\nNote: DOS first-cluster and reserved directory-entry bytes are not exposed by normal Windows file APIs.";
            MessageBox.Show(this, details, "DR.COM - File Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { ShowError("Unable to read item information", ex); }
    }

    private void RunSelected()
    {
        var selected = SelectedPaths();
        if (selected.Length != 1 || Directory.Exists(selected[0])) return;
        try
        {
            Process.Start(new ProcessStartInfo { FileName = selected[0], WorkingDirectory = Path.GetDirectoryName(selected[0])!, UseShellExecute = true });
        }
        catch (Exception ex) { ShowError("Unable to launch file", ex); }
    }

    private void SortNext()
    {
        sortMode = sortMode switch
        {
            SortMode.Name => SortMode.Extension,
            SortMode.Extension => SortMode.Size,
            SortMode.Size => SortMode.Date,
            _ => SortMode.Name
        };
        sortAscending = true;
        RefreshDirectory();
    }

    private void GoUp()
    {
        var parent = Directory.GetParent(currentPath);
        if (parent != null) Navigate(parent.FullName);
    }

    private void Info(string message) => MessageBox.Show(this, message, "DR.COM", MessageBoxButtons.OK, MessageBoxIcon.Information);
    private void ShowError(string title, Exception ex) => MessageBox.Show(this, $"{title}:\n{ex.Message}", "DR.COM", MessageBoxButtons.OK, MessageBoxIcon.Error);

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F2) { CopySelected(); return true; }
        if (keyData == Keys.F3) { if (files.SelectedItems.Count == 1 && files.SelectedItems[0].Tag is string p && File.Exists(p)) ViewFile(p); else Info("Select one file to view."); return true; }
        if (keyData == Keys.F4) { RenameSelected(); return true; }
        if (keyData == Keys.F5) { DeleteSelected(); return true; }
        if (keyData == Keys.F6) { AttributesSelected(); return true; }
        if (keyData == Keys.F7) { SortNext(); return true; }
        if (keyData == Keys.F8) { GoUp(); return true; }
        if (keyData == Keys.F9) { RefreshDirectory(); return true; }
        if (keyData == Keys.F10) { Close(); return true; }
        if (keyData == (Keys.Control | Keys.Enter)) { RunSelected(); return true; }
        if (keyData == (Keys.Alt | Keys.Enter)) { ShowInfo(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}

internal static class PromptDialog
{
    public static string? Show(IWin32Window owner, string title, string prompt, string initial)
    {
        using var form = new Form
        {
            Text = title, FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(440, 125), MaximizeBox = false, MinimizeBox = false
        };
        var label = new Label { Text = prompt, Left = 12, Top = 12, Width = 410 };
        var input = new TextBox { Text = initial, Left = 12, Top = 38, Width = 410 };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 250, Top = 78, Width = 80 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Left = 340, Top = 78, Width = 80 };
        form.Controls.AddRange([label, input, ok, cancel]);
        form.AcceptButton = ok; form.CancelButton = cancel;
        form.Shown += (_, _) => { input.SelectAll(); input.Focus(); };
        return form.ShowDialog(owner) == DialogResult.OK ? input.Text : null;
    }
}
