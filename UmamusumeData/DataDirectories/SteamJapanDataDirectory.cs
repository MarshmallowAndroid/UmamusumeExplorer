using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UmamusumeData.DataDirectories
{
    internal class SteamJapanDataDirectory : SteamDataDirectory
    {
        private static readonly string dataDirectory = Path.Combine("UmamusumePrettyDerby_Jpn",
            "UmamusumePrettyDerby_Jpn_Data", "Persistent");

        public override string Name => "Steam (Japan)";

        public override bool Exists()
        {
            bool exists = ExistsInDirectory(dataDirectory, out string outDataDirectory);
            DataDirectoryPath = outDataDirectory;
            return exists;
        }
    }
}
