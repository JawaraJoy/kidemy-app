using System.Diagnostics;

namespace KimeeKatalog;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length > 0)
        {
            if (args.Length != 2) return 2;
            try { Catalog.Export(args[0], args[1], Console.WriteLine); return 0; }
            catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
        }
        ApplicationConfiguration.Initialize();
        Application.Run(new CatalogWindow());
        return 0;
    }
}

internal sealed class CatalogWindow : Form
{
    readonly Label status = new() { AutoSize = false, Dock = DockStyle.Fill };
    readonly Button action = new() { Text = "Pilih folder build…", AutoSize = true };
    readonly Button open = new() { Text = "Buka hasil", AutoSize = true, Visible = false };
    string? result;

    public CatalogWindow()
    {
        Text = "Kimee · Pembuat katalog WebGL";
        ClientSize = new Size(510, 230);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), RowCount = 3, ColumnCount = 1 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = "Buat katalog game", AutoSize = true, Font = new Font(Font.FontFamily, 18, FontStyle.Bold) });
        status.Text = "Pilih folder berisi build Unity WebGL atau ZIP per game. Menu HTML dan ZIP koleksi akan tersimpan di subfolder Kimee-Export.";
        status.Padding = new Padding(0, 8, 0, 4);
        layout.Controls.Add(status);
        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        buttons.Controls.AddRange([action, open]);
        layout.Controls.Add(buttons);
        Controls.Add(layout);
        AcceptButton = action;
        action.Click += async (_, _) => await Choose();
        open.Click += (_, _) => Process.Start(new ProcessStartInfo(result!) { UseShellExecute = true });
        FormClosing += (_, e) => { if (!action.Enabled && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };
    }

    async Task Choose()
    {
        using var picker = new FolderBrowserDialog { Description = "Pilih folder kumpulan build WebGL", UseDescriptionForTitle = true };
        if (picker.ShowDialog(this) != DialogResult.OK) return;
        action.Enabled = false;
        open.Visible = false;
        status.Text = "Mencari build…";
        IProgress<string> progress = new Progress<string>(message => status.Text = message);
        string source = picker.SelectedPath;
        try
        {
            var export = await Task.Run(() => Catalog.Export(source, Path.Combine(source, Catalog.ExportFolder), progress.Report));
            result = export.Path;
            open.Visible = true;
            status.Text = $"{export.Count} game berhasil dikemas. ZIP koleksi dan folder site untuk Netlify Drop ada di folder hasil.";
        }
        catch (Exception ex) { status.Text = "Gagal membuat katalog."; MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally { action.Enabled = true; }
    }
}
