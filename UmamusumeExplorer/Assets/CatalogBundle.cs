using AssetsTools.NET;
using AssetsTools.NET.Extra;
using AssetsTools.NET.Texture;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System.Text;
using System.Text.Json;
using UmamusumeData;
using SharpImage = SixLabors.ImageSharp.Image;

namespace UmamusumeExplorer.Assets;

internal sealed record CatalogAsset(ManifestEntry Source, int FileIndex, long Id, AssetClassID Type, string Name, uint Size)
{
    public string Format => Type switch
    {
        AssetClassID.Texture2D => "PNG",
        AssetClassID.TextAsset => "Embedded file",
        AssetClassID.Font => "Font or raw",
        AssetClassID.Material or AssetClassID.GameObject or AssetClassID.Transform => "JSON",
        _ => "Unity object (.bin)"
    };
}

internal sealed class CatalogBundle : IDisposable
{
    private readonly AssetsManager manager = new();
    private readonly FileStream stream;
    private readonly BundleFileInstance bundle;

    public CatalogBundle(ManifestEntry entry) : this(UmaDataHelper.GetPath(entry), entry.EncryptionKey) { }

    public CatalogBundle(string path, long encryptionKey)
    {

        stream = encryptionKey == 0 ? File.OpenRead(path) : new EncryptedAssetStream(path, encryptionKey);
        try
        {
            bundle = manager.LoadBundleFile(stream);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    public IEnumerable<CatalogAsset> List(ManifestEntry entry)
    {
        var files = bundle.file.BlockAndDirInfo.DirectoryInfos;
        for (int index = 0; index < files.Count; index++)
        {
            if ((files[index].Flags & 4) == 0) continue;
            var file = manager.LoadAssetsFileFromBundle(bundle, index)?.file;
            if (file == null) continue;
            foreach (var info in file.AssetInfos)
            {
                string name = "";
                var tree = file.Metadata.TypeTreeEnabled
                    ? file.Metadata.FindTypeTreeTypeByID(info.TypeId, info.GetScriptIndex(file)) : null;
                if (tree?.Nodes.Count > 1 && tree.Nodes[1].GetNameString(tree.StringBufferBytes) == "m_Name" && info.ByteSize >= 4)
                {
                    file.Reader.Position = info.GetAbsoluteByteOffset(file);
                    int length = file.Reader.ReadInt32();
                    if (length > 0 && length <= 4096 && length <= info.ByteSize - 4)
                        name = file.Reader.ReadStringLength(length);
                }
                yield return new(entry, index, info.PathId, (AssetClassID)info.TypeId,
                    string.IsNullOrWhiteSpace(name) ? $"Object {info.PathId}" : name, info.ByteSize);
            }
        }
    }

    public (byte[] Bytes, string Extension) Read(CatalogAsset asset)
    {
        var file = manager.LoadAssetsFileFromBundle(bundle, asset.FileIndex);
        var info = file.file.GetAssetInfo(asset.Id);
        switch (asset.Type)
        {
            case AssetClassID.Texture2D:
                var texture = TextureFile.ReadTextureFile(manager.GetBaseField(file, info));
                var pixels = texture.DecodeTextureRaw(texture.FillPictureData(file))
                    ?? throw new InvalidDataException($"Cannot decode texture format {texture.m_TextureFormat}.");
                using (var image = SharpImage.LoadPixelData<Bgra32>(pixels, texture.m_Width, texture.m_Height))
                using (var png = new MemoryStream())
                {
                    image.Mutate(op => op.Flip(FlipMode.Vertical));
                    image.SaveAsPng(png);
                    return (png.ToArray(), ".png");
                }
            case AssetClassID.Font:
                var font = manager.GetBaseField(file, info)["m_FontData"]["Array"];
                var bytes = font.Value?.ValueType == AssetValueType.ByteArray ? font.AsByteArray : font.Children.Select(c => c.AsByte).ToArray();
                if (bytes.Length == 0) goto default;
                return (bytes, Extension(bytes));
            case AssetClassID.TextAsset:
                var script = manager.GetBaseField(file, info)["m_Script"].AsByteArray;
                return (script, Extension(script));
            case AssetClassID.Material:
            case AssetClassID.Transform:
            case AssetClassID.GameObject:
                using (var buffer = new MemoryStream())
                {
                    using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true }))
                        WriteField(writer, manager.GetBaseField(file, info));
                    return (buffer.ToArray(), ".json");
                }
            default:
                file.file.Reader.Position = info.GetAbsoluteByteOffset(file.file);
                var raw = file.file.Reader.ReadBytes(checked((int)info.ByteSize));
                if (raw.Length != info.ByteSize) throw new EndOfStreamException();
                return (raw, ".bin");
        }
    }

    public bool Export(CatalogAsset asset, string directory, string? outputStem = null)
    {
        var (bytes, extension) = Read(asset);
        var invalid = Path.GetInvalidFileNameChars();
        string name = string.Concat(asset.Name.Take(100).Select(c => invalid.Contains(c) ? '_' : c));
        string stem = outputStem ?? $"{asset.Source.Id}_{asset.FileIndex}_{asset.Id}_{name}";
        string path = Path.Combine(directory, stem + extension);
        if (File.Exists(path)) return false;
        string temp = Path.Combine(directory, Path.GetRandomFileName());
        using var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write);
        try
        {
            output.Write(bytes);
            output.Close();
            try { File.Move(temp, path); }
            catch (IOException) when (File.Exists(path)) { return false; }
            return true;
        }
        finally
        {
            output.Dispose();
            File.Delete(temp);
        }
    }

    private static void WriteField(Utf8JsonWriter writer, AssetTypeValueField field)
    {
        if (field.TemplateField.IsArray && field.Value?.ValueType != AssetValueType.ByteArray)
        {
            writer.WriteStartArray();
            foreach (var child in field.Children) WriteField(writer, child);
            writer.WriteEndArray();
        }
        else if (field.Value != null)
        {
            if (field.Value.ValueType == AssetValueType.String) writer.WriteStringValue(field.AsString);
            else JsonSerializer.Serialize(writer, field.AsObject);
        }
        else
        {
            writer.WriteStartObject();
            foreach (var child in field.Children)
            {
                writer.WritePropertyName(child.TemplateField.Name);
                WriteField(writer, child);
            }
            writer.WriteEndObject();
        }
    }

    private static string Extension(byte[] bytes)
    {
        ReadOnlySpan<byte> data = bytes;
        if (data.StartsWith("OTTO"u8)) return ".otf";
        if (data.StartsWith(new byte[] { 0, 1, 0, 0 })) return ".ttf";
        if (data.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return ".png";
        if (data.StartsWith(new byte[] { 255, 216, 255 })) return ".jpg";
        if (data.StartsWith("OggS"u8)) return ".ogg";
        if (data.StartsWith("RIFF"u8) && data.Length >= 12 && data[8..12].SequenceEqual("WAVE"u8)) return ".wav";
        if (data.StartsWith("PK\u0003\u0004"u8)) return ".zip";
        try
        {
            string text = new UTF8Encoding(false, true).GetString(bytes);
            if (text.Any(c => char.IsControl(c) && !char.IsWhiteSpace(c))) return ".bin";
            var trimmed = text.AsSpan().TrimStart('\uFEFF').TrimStart();
            if (trimmed.StartsWith("{") || trimmed.StartsWith("["))
            {
                try { using var json = System.Text.Json.JsonDocument.Parse(trimmed.ToString()); return ".json"; }
                catch (System.Text.Json.JsonException) { }
            }
            if (trimmed.StartsWith("<?xml")) return ".xml";
            return ".txt";
        }
        catch (DecoderFallbackException) { return ".bin"; }
    }

    public void Dispose()
    {
        manager.UnloadAll();
        stream.Dispose();
    }
}
