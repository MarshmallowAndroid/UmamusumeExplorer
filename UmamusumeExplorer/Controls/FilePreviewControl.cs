using AssetsTools.NET.Extra;
using CriWareLibrary;
using NAudio.Wave;
using System.Text;
using UmamusumeAudio;
using UmamusumeData;
using UmamusumeExplorer.Assets;

namespace UmamusumeExplorer.Controls;

internal sealed class FilePreviewControl : UserControl
{
    private readonly ComboBox choices = new() { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList, Visible = false };
    private readonly TextBox details = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
    private readonly PictureBox picture = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Visible = false };
    private readonly Button play = new() { Dock = DockStyle.Bottom, Text = "Play", Visible = false };
    private readonly SemaphoreSlim gate = new(1);
    private WaveStream? wave;
    private WaveOutEvent? output;
    private AwbReader? bank;
    private FileStream? sourceFile;
    private int generation;

    public FilePreviewControl()
    {
        Controls.AddRange([picture, details, choices, play]);
        details.Text = "Select a file to preview.";
        choices.SelectedIndexChanged += async (_, _) =>
        {
            if (choices.SelectedItem is CatalogAsset asset) await ShowAsset(asset);
            else if (choices.SelectedItem is int) PrepareTrack();
        };
        choices.Format += (_, e) =>
        {
            if (e.ListItem is CatalogAsset asset) e.Value = $"{asset.Type} — {asset.Name}";
            if (e.ListItem is int id) e.Value = $"Track {id}";
        };
        choices.FormattingEnabled = true;
        play.Click += (_, _) => TogglePlayback();
        VisibleChanged += (_, _) => { if (!Visible) StopOutput(); };
    }

    private void StopOutput()
    {
        var old = output;
        output = null;
        old?.Dispose();
        play.Text = "Play";
    }

    private void ClearMedia()
    {
        StopOutput();
        wave?.Dispose();
        wave = null;
        play.Visible = false;
        picture.Visible = false;
        picture.Image?.Dispose();
        picture.Image = null;
        details.Clear();
    }

    public void ResetPreview()
    {
        generation++;
        ClearMedia();
        choices.Items.Clear();
        choices.Visible = false;
        bank?.Dispose();
        bank = null;
        sourceFile?.Dispose();
        sourceFile = null;
        details.Text = "Select a file to preview.";
    }

    private bool Current(int version) => version == generation && !IsDisposed && !Disposing;

    public async Task ShowEntry(ManifestEntry? entry, ManifestEntry? companion)
    {
        ResetPreview();
        if (entry == null) return;
        int version = generation;
        details.Text = $"Loading {entry.BaseName}…";
        await Task.Delay(120);
        await gate.WaitAsync();
        try
        {
            if (!Current(version)) return;
            string path = UmaDataHelper.GetPath(entry);
            if (path.Length == 0) { details.Text = "This file is not installed locally."; return; }
            using var file = File.OpenRead(path);
            byte[] header = new byte[8];
            file.Read(header);
            if (header.AsSpan().SequenceEqual("UnityFS\0"u8))
            {
                var assets = await Task.Run(() =>
                {
                    using var bundle = new CatalogBundle(entry);
                    return bundle.List(entry).OrderBy(a => a.Type switch
                    {
                        AssetClassID.Texture2D => 0, AssetClassID.TextAsset => 1, _ when a.Format == "JSON" => 2, _ => 3
                    }).ToArray();
                });
                if (!Current(version)) return;
                choices.Items.AddRange(assets);
                choices.Visible = assets.Length > 1;
                if (assets.Length > 0) choices.SelectedIndex = 0;
                else details.Text = "This bundle contains no serialized objects.";
            }
            else if (header.AsSpan().StartsWith("AFS2"u8) || entry.Name.EndsWith(".acb", StringComparison.OrdinalIgnoreCase))
            {
                string awbPath = UmaDataHelper.GetPath(companion);
                bool embedded = !header.AsSpan().StartsWith("AFS2"u8) && awbPath.Length == 0;
                string sourcePath = awbPath.Length > 0 ? awbPath : path;
                var opened = await Task.Run(() =>
                {
                    var stream = OpenEntry(awbPath.Length > 0 ? companion! : entry, sourcePath);
                    try
                    {
                        if (!embedded) return (stream, reader: new AwbReader(stream));
                        var acb = new AcbReader(stream);
                        if (!acb.HasMemoryAwb) throw new InvalidDataException("The companion AWB sound bank is not installed.");
                        return (stream, reader: acb.GetAwb());
                    }
                    catch { stream.Dispose(); throw; }
                });
                if (!Current(version)) { opened.reader.Dispose(); opened.stream.Dispose(); return; }
                sourceFile = opened.stream;
                bank = opened.reader;
                choices.Items.AddRange(bank.Waves.Select(w => (object)w.WaveId).ToArray());
                choices.Visible = choices.Items.Count > 1;
                if (choices.Items.Count > 0) choices.SelectedIndex = 0;
                else details.Text = "This sound bank contains no tracks.";
            }
            else if (header.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71 }) ||
                     header.AsSpan().StartsWith(new byte[] { 255, 216, 255 }) ||
                     header.AsSpan().StartsWith("GIF8"u8) || header.AsSpan().StartsWith("BM"u8))
            {
                var bitmap = await Task.Run(() =>
                {
                    using var data = OpenEntry(entry, path);
                    using var image = Image.FromStream(data);
                    return new Bitmap(image);
                });
                if (!Current(version)) { bitmap.Dispose(); return; }
                picture.Image = bitmap;
                picture.Visible = true;
                picture.BringToFront();
            }
            else if (header.AsSpan().StartsWith("RIFF"u8))
            {
                var data = OpenEntry(entry, path);
                try { wave = new WaveFileReader(data); sourceFile = data; }
                catch { data.Dispose(); throw; }
                details.Text = $"{entry.BaseName}\r\n{wave.TotalTime:g}";
                play.Visible = true;
            }
            else if (Path.GetExtension(entry.Name).ToLowerInvariant() is ".txt" or ".csv" or ".xml" or ".json")
            {
                using var data = OpenEntry(entry, path);
                using var reader = new StreamReader(data);
                char[] text = new char[8192];
                details.Text = new string(text, 0, reader.ReadBlock(text, 0, text.Length));
            }
            else details.Text = $"{entry.Name}\r\n{entry.Length:N0} bytes\r\nPreview unavailable for this file type.";
        }
        catch (Exception ex) { if (Current(version)) details.Text = $"Preview unavailable. {ex.Message}"; }
        finally { gate.Release(); }
    }

    private static FileStream OpenEntry(ManifestEntry entry, string path) =>
        entry.EncryptionKey == 0 ? File.OpenRead(path) : new EncryptedAssetStream(path, entry.EncryptionKey);

    public async Task ShowAsset(CatalogAsset asset)
    {
        int version = ++generation;
        ClearMedia();
        details.Text = $"{asset.Type}   {asset.Size:N0} bytes\r\n{asset.Source.Name}\r\nPath ID {asset.Id}";
        if (asset.Type != AssetClassID.Texture2D && asset.Type != AssetClassID.TextAsset && asset.Format != "JSON") return;
        await Task.Delay(120);
        await gate.WaitAsync();
        try
        {
            if (!Current(version)) return;
            var result = await Task.Run(() =>
            {
                using var bundle = new CatalogBundle(asset.Source);
                return bundle.Read(asset);
            });
            if (!Current(version)) return;
            switch (result.Extension)
            {
                case ".png": case ".jpg":
                    using (var stream = new MemoryStream(result.Bytes))
                    using (var image = Image.FromStream(stream)) picture.Image = new Bitmap(image);
                    picture.Visible = true;
                    picture.BringToFront();
                    choices.BringToFront();
                    break;
                case ".txt": case ".xml": case ".json":
                    details.AppendText("\r\n\r\n" + Encoding.UTF8.GetString(result.Bytes, 0, Math.Min(8192, result.Bytes.Length)));
                    break;
                case ".wav":
                    wave = new WaveFileReader(new MemoryStream(result.Bytes));
                    play.Visible = true;
                    break;
                default: details.AppendText($"\r\nEmbedded format: {result.Extension}"); break;
            }
        }
        catch (Exception ex) { if (Current(version)) details.AppendText($"\r\nPreview unavailable. {ex.Message}"); }
        finally { gate.Release(); }
    }

    private void PrepareTrack()
    {
        ClearMedia();
        if (bank == null || choices.SelectedItem is not int id) return;
        try
        {
            wave = new UmaWaveStream(bank, id) { Loop = false };
            details.Text = $"Track {id}   {wave.TotalTime:g}\r\n{wave.WaveFormat.SampleRate:N0} Hz   {wave.WaveFormat.Channels} channel(s)";
            play.Visible = true;
        }
        catch (Exception ex) { details.Text = $"Preview unavailable. {ex.Message}"; }
    }

    private void TogglePlayback()
    {
        if (wave == null) return;
        try
        {
            if (output?.PlaybackState == PlaybackState.Playing) { StopOutput(); return; }
            StopOutput();
            wave.Position = 0;
            var player = new WaveOutEvent();
            output = player;
            player.PlaybackStopped += (_, e) =>
            {
                if (output != player || IsDisposed) return;
                play.Text = "Play";
                if (e.Exception != null) details.AppendText($"\r\nPlayback failed. {e.Exception.Message}");
            };
            player.Init(wave);
            player.Play();
            play.Text = "Stop";
        }
        catch (Exception ex) { StopOutput(); details.AppendText($"\r\nPlayback unavailable. {ex.Message}"); }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed) ResetPreview();
        base.Dispose(disposing);
    }
}
