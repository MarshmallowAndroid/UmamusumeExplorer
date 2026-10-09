using Microsoft.Win32;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace UmamusumeData.DataDirectories
{
    internal abstract class SteamDataDirectory : DataDirectory
    {
        private static readonly string steamAppsFolder = Path.Combine("steamapps", "common");

        protected static bool ExistsInDirectory(string directory, out string outDataDirectory)
        {
            outDataDirectory = "";

            if (FindSteamInstall() is string steamPath)
            {
                foreach (var folder in ParseLibraryFolders(steamPath))
                {
                    string checkDataDirectory = Path.Combine(folder, steamAppsFolder, directory);
                    if (CheckDirectory(checkDataDirectory))
                    {
                        outDataDirectory = checkDataDirectory;
                        return true;
                    }
                }
            }

            return false;
        }

        protected static string? FindSteamInstall()
        {
            RegistryKey? steamKey = Registry.LocalMachine.OpenSubKey(@"Software\Valve\Steam");
            if (steamKey is null) return null;
            if (steamKey.GetValue("InstallPath") is not string installPath) return null;
            return installPath;
        }

        protected static string[] ParseLibraryFolders(string steamPath)
        {
            var vdf = new VdfParser(Path.Combine(steamPath, "config", "libraryfolders.vdf"));

            if (!vdf.Data.ContainsKey("libraryfolders")) return [];
            if (vdf.Data["libraryfolders"] is not Dictionary<string, object?> libraryFolders) return [];

            List<string> folderPaths = [];
            foreach (var folder in libraryFolders.Values)
            {
                if (folder is not Dictionary<string, object?> folderInfo) continue;
                if (!folderInfo.ContainsKey("path")) continue;
                if (folderInfo["path"] is not string folderPath) continue;
                folderPaths.Add(folderPath.Replace("\\\\", "\\"));
            }

            return [.. folderPaths];
        }

        private class VdfParser
        {
            private const char CHAR_QUOTE = '"';
            private const char CHAR_ARRAY_BEGIN = '{';
            private const char CHAR_ARRAY_END = '}';

            public VdfParser(string path)
            {
                string text = File.ReadAllText(path);

                Parse(text);
            }

            public Dictionary<string, object?> Data { get; } = [];

            private void Parse(string text)
            {
                int position = 0;

                string key = ParseString(text, ref position);
                object? value = ParseValue(text, ref position);
                Data[key] = value;
            }

            private object? ParseValue(string text, ref int position)
            {
                while (position < text.Length)
                {
                    char c = text[position];
                    if (c == CHAR_QUOTE)
                    {
                        return ParseString(text, ref position);
                    }
                    else if (c == CHAR_ARRAY_BEGIN)
                    {
                        return ParseNested(text, ref position);
                    }
                    position++;
                }

                return null;
            }

            private Dictionary<string, object?> ParseNested(string text, ref int position)
            {
                Dictionary<string, object?> dict = [];
                while (position < text.Length)
                {
                    char c = text[position];
                    if (c == CHAR_QUOTE)
                    {
                        string key = ParseString(text, ref position);
                        object? value = ParseValue(text, ref position);
                        dict[key] = value;
                    }
                    else if (c == CHAR_ARRAY_END) break;
                    position++;
                }
                return dict;
            }

            private string ParseString(string text, ref int position)
            {
                StringBuilder sb = new();
                bool quote = false;
                while (position < text.Length)
                {
                    char c = text[position];
                    if (c == CHAR_QUOTE)
                    {
                        if (quote)
                        {
                            position++;
                            break;
                        }
                        else
                        {
                            quote = true;
                        }
                    }
                    else if (quote)
                    {
                        sb.Append(c);
                    }
                    position++;
                }
                return sb.ToString();
            }
        }
    }
}
