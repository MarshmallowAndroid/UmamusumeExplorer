using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UmamusumeData.DataDirectories
{
    internal class SteamGlobalDataDirectory : SteamDataDirectory
    {
        private static readonly string dataDirectory = Path.Combine("UmamusumePrettyDerby",
            "UmamusumePrettyDerby_Data", "Persistent");

        public override string Name => "Steam (Global)";

        public override bool Exists()
        {
            bool exists = ExistsInDirectory(dataDirectory, out string outDataDirectory);
            DataDirectoryPath = outDataDirectory;
            return exists;
        }
    }
}
