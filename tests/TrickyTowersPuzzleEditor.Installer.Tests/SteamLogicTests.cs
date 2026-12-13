using System.Collections.Generic;
using TrickyTowersPuzzleEditor.Installer;
using Xunit;

namespace TrickyTowersPuzzleEditor.Installer.Tests
{
    public class SteamLogicTests
    {
        [Fact]
        public void ParseLibraryPaths_reads_path_entries()
        {
            string vdf = @"
""libraryfolders""
{
	""0""
	{
		""path""		""C:\\Program Files (x86)\\Steam""
		""apps"" { ""437920"" ""123"" }
	}
	""1""
	{
		""path""		""E:\\SteamLibrary""
	}
}
";
            List<string> paths = SteamLogic.ParseLibraryPaths(vdf);
            Assert.Equal(2, paths.Count);
            Assert.Contains(@"C:\Program Files (x86)\Steam", paths);
            Assert.Contains(@"E:\SteamLibrary", paths);
        }

        [Fact]
        public void ParseAcfFlat_reads_installdir_and_buildid()
        {
            string acf = @"
""AppState""
{
	""appid""		""437920""
	""installdir""		""Tricky Towers""
	""buildid""		""4284942""
	""StateFlags""		""4""
}
";
            Dictionary<string, string> d = SteamLogic.ParseAcfFlat(acf);
            Assert.Equal("Tricky Towers", d["installdir"]);
            Assert.Equal("4284942", d["buildid"]);
            Assert.Equal("4", d["StateFlags"]);
        }
    }
}
