using AssetsTools.NET.Extra;
using UmamusumeData;

namespace UmamusumeExplorer.Assets;

internal sealed class QueueExporter
{
    public int Written { get; private set; }
    public int Existing { get; private set; }
    public int Failed { get; private set; }
    public string? FirstError { get; private set; }

    public void Export(ManifestEntry entry, string source, string root, bool raw)
    {
        try
        {
            if (!File.Exists(source)) throw new FileNotFoundException("File is missing locally.");
            string relative = entry.Name.TrimStart('/');
            if (entry.Manifest.StartsWith("manifest")) relative += ".manifest";
            string path = Path.GetFullPath(Path.Combine(root, relative));
            string checkedRelative = Path.GetRelativePath(root, path);
            if (Path.IsPathRooted(checkedRelative) || checkedRelative.Split(Path.DirectorySeparatorChar)[0] == "..")
                throw new InvalidDataException("Invalid manifest path.");
            string directory = Path.GetDirectoryName(path)!;
            Directory.CreateDirectory(directory);
            using var input = entry.EncryptionKey == 0 ? File.OpenRead(source) : new EncryptedAssetStream(source, entry.EncryptionKey);
            byte[] signature = new byte[8];
            if (!raw && input.Read(signature, 0, signature.Length) == 8 && signature.AsSpan().SequenceEqual("UnityFS\0"u8))
            {
                using var bundle = new CatalogBundle(source, entry.EncryptionKey);
                var objects = bundle.List(entry).Where(a => a.Type != AssetClassID.AssetBundle).ToList();
                if (objects.Count == 0) throw new InvalidDataException("Bundle contains no exportable objects.");
                foreach (var asset in objects)
                {
                    try
                    {
                        string stem = Path.GetFileName(path);
                        if (objects.Count > 1)
                        {
                            string name = string.Concat(asset.Name.Take(64).Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
                            stem += $"_{name}_{asset.FileIndex}_{asset.Id}";
                        }
                        Count(bundle.Export(asset, directory, stem));
                    }
                    catch (Exception ex) { RecordError($"{entry.Name} / {asset.Name}", ex); }
                }
                return;
            }
            if (File.Exists(path)) { Existing++; return; }
            input.Position = 0;
            string temp = Path.Combine(directory, Path.GetRandomFileName());
            using var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write);
            try
            {
                input.CopyTo(output);
                output.Close();
                File.Move(temp, path);
                Written++;
            }
            finally { output.Dispose(); File.Delete(temp); }
        }
        catch (Exception ex) { RecordError(entry.Name, ex); }
    }

    private void Count(bool written)
    {
        if (written) Written++;
        else Existing++;
    }

    private void RecordError(string name, Exception ex)
    {
        Failed++;
        FirstError ??= $"{name}: {ex.Message}";
    }
}
