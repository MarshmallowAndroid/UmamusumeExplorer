using Microsoft.Win32;
using System.Text.RegularExpressions;

namespace UmamusumeData.DataDirectories;

internal sealed class SteamDataDirectory : DataDirectory
{
    public override string Name { get; }

    private SteamDataDirectory(string name, string path)
    {
        Name = name;
        DataDirectoryPath = path;
    }

    public override bool Exists() => CheckDirectory(DataDirectoryPath);

    public static IEnumerable<DataDirectory> Candidates()
    {
        var defaultRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
        var steamRoot = OperatingSystem.IsWindows()
            ? Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string
            : null;
        var libraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string root in new[] { steamRoot, defaultRoot }.OfType<string>().Where(Path.IsPathFullyQualified))
        {
            libraries.Add(Path.GetFullPath(root));
            string config = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(config)) continue;
            string[] lines;
            try { lines = File.ReadAllLines(config); }
            catch (IOException) { continue; }
            catch (UnauthorizedAccessException) { continue; }
            foreach (string line in lines)
            {
                var match = Regex.Match(line, @"^\s*""path""\s*""([^""]+)""", RegexOptions.IgnoreCase);
                if (!match.Success) continue;
                string path = match.Groups[1].Value.Replace(@"\\", @"\");
                if (Path.IsPathFullyQualified(path)) libraries.Add(Path.GetFullPath(path));
            }
        }

        foreach (string library in libraries)
        {
            foreach (var (name, folder) in new[] { ("Steam (Global)", "UmamusumePrettyDerby"), ("Steam (Japan)", "UmamusumePrettyDerby_Jpn") })
            {
                string path = Path.Combine(library, "steamapps", "common", folder, folder + "_Data", "Persistent");
                yield return new SteamDataDirectory(name, path);
            }
        }
    }
}
