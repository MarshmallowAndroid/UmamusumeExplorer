using UmamusumeExplorer.Controls;
using UmamusumeData;
using UmamusumeExplorer.Assets;


namespace UmamusumeExplorer.Pages;

internal sealed class AssetCatalogForm : Form
{
    private readonly TextBox search = new() { Width = 230, PlaceholderText = "Search name, class or bundle path" };
    private readonly ComboBox types = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Button export = new() { Text = "Export selected…", AutoSize = true, Enabled = false };
    private readonly Button stop = new() { Text = "Stop scan", AutoSize = true };
    private volatile bool stopScan;
    private readonly Label status = new() { AutoSize = true, Padding = new Padding(4) };
    private readonly ListView list = new() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, VirtualMode = true, HideSelection = false };
    private readonly FilePreviewControl preview = new() { Dock = DockStyle.Fill };
    private readonly CancellationTokenSource lifetime = new();

    private List<CatalogAsset> catalog = [];
    private List<CatalogAsset> visible = [];
    private string scanSummary = "";

    private bool exporting;

    public AssetCatalogForm(List<ManifestEntry> entries)
    {
        Text = "Browse Unity assets";
        Size = new Size(1050, 650);
        StartPosition = FormStartPosition.CenterParent;
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        types.Items.Add("All classes");
        types.SelectedIndex = 0;
        toolbar.Controls.AddRange([search, types, export, stop]);
        stop.Click += (_, _) => { stopScan = true; stop.Enabled = false; };
        foreach (var (label, width) in new[] { ("Object", 190), ("Unity class", 120), ("Export", 125), ("Bundle", 300) })
            list.Columns.Add(label, width);
        var panes = new SplitContainer { Dock = DockStyle.Fill, Width = 980, SplitterDistance = 670 };
        panes.Panel1.Controls.Add(list);
        panes.Panel2.Controls.Add(preview);
        status.Dock = DockStyle.Bottom;
        Controls.AddRange([panes, toolbar, status]);
        list.RetrieveVirtualItem += (_, e) =>
        {
            var item = visible[e.ItemIndex];
            e.Item = new ListViewItem([item.Name, item.Type.ToString(), item.Format, item.Source.Name]);
        };
        search.TextChanged += (_, _) => Filter();
        types.SelectedIndexChanged += (_, _) => Filter();
        list.SelectedIndexChanged += async (_, _) => await Preview();
        export.Click += async (_, _) => await Export();
        Shown += async (_, _) => await Scan(entries);
        FormClosing += (_, _) => lifetime.Cancel();

    }

    private async Task Scan(List<ManifestEntry> entries)
    {
        var token = lifetime.Token;
        IProgress<string> progress = new Progress<string>(message => { if (!IsDisposed) status.Text = message; });
        status.Text = $"Inspecting {entries.Count:N0} manifest entries…";
        int failed = 0;
        string firstError = "";
        try
        {
            catalog = await Task.Run(() =>
            {
                List<CatalogAsset> result = [];
                for (int i = 0; i < entries.Count; i++)
                {
                    token.ThrowIfCancellationRequested();
                    if (stopScan) break;
                    var entry = entries[i];
                    if (i % 50 == 0) progress.Report($"Inspecting {i + 1:N0} of {entries.Count:N0} entries…");
                    string path = UmaDataHelper.GetPath(entry);
                    if (path.Length == 0) continue;
                    try
                    {
                        // The signature is in the clear header, including for keyed entries.
                        using var input = File.OpenRead(path);
                        byte[] signature = new byte[8];
                        if (input.Read(signature) != 8 || !signature.AsSpan().SequenceEqual("UnityFS\0"u8)) continue;
                        using var bundle = new CatalogBundle(entry);
                        result.AddRange(bundle.List(entry));
                    }
                    catch (Exception ex)
                    {
                        if (failed++ == 0) firstError = $"{entry.BaseName}: {ex.Message}";
                    }
                }
                return result;
            }, token);
            if (token.IsCancellationRequested) return;
            scanSummary = failed == 0 ? "" : $"   {failed} unreadable bundles. First: {firstError}";
            if (stopScan) scanSummary = "   Partial scan." + scanSummary;
            foreach (string type in catalog.Select(a => a.Type.ToString()).Distinct().Order())
                types.Items.Add(type);
            Filter();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (!IsDisposed) status.Text = ex.Message; }
        finally { if (!IsDisposed) stop.Visible = false; }
    }

    private void Filter()
    {

        list.SelectedIndices.Clear();
        list.VirtualListSize = 0;
        string[] words = search.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        visible = catalog.Where(a =>
            (types.SelectedIndex == 0 || a.Type.ToString() == types.Text) &&
            words.All(w => a.Name.Contains(w, StringComparison.OrdinalIgnoreCase) ||
                a.Type.ToString().Contains(w, StringComparison.OrdinalIgnoreCase) ||
                a.Source.Name.Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
        list.VirtualListSize = visible.Count;
        list.Invalidate();
        preview.ResetPreview();
        export.Enabled = false;
        status.Text = $"{visible.Count:N0} of {catalog.Count:N0} objects{scanSummary}";
    }

    private async Task Preview()
    {
        preview.ResetPreview();
        export.Enabled = !exporting && list.SelectedIndices.Count > 0;
        if (list.SelectedIndices.Count == 1)
            await preview.ShowAsset(visible[list.SelectedIndices[0]]);
    }
    private async Task Export()
    {
        using var dialog = new FolderBrowserDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        string directory = dialog.SelectedPath;
        var selected = list.SelectedIndices.Cast<int>().Select(i => visible[i]).ToList();
        exporting = true;
        export.Enabled = false;
        status.Text = $"Exporting {selected.Count:N0} objects…";
        int written = 0, skipped = 0, failed = 0;
        string firstError = "";
        try
        {
            await Task.Run(() =>
            {
                foreach (var group in selected.GroupBy(item => item.Source.Id))
                {
                    if (lifetime.IsCancellationRequested) return;
                    try
                    {
                        using var bundle = new CatalogBundle(group.First().Source);
                        foreach (var item in group)
                        {
                            if (lifetime.IsCancellationRequested) return;
                            try
                            {
                                if (bundle.Export(item, directory)) written++;
                                else skipped++;
                            }
                            catch (Exception ex) { if (failed++ == 0) firstError = $"{item.Name}: {ex.Message}"; }
                        }
                    }
                    catch (Exception ex)
                    {
                        if (failed == 0) firstError = ex.Message;
                        failed += group.Count();
                    }
                }
            });
            if (!lifetime.IsCancellationRequested)
                status.Text = $"Exported {written:N0}. Already present: {skipped:N0}. Failed: {failed:N0}. {firstError}";
        }
        finally
        {
            exporting = false;
            if (!lifetime.IsCancellationRequested) export.Enabled = list.SelectedIndices.Count > 0;
        }
    }
}
