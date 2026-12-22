using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace Sprinkler;

public class ModContext {
    public string GUID { get; set; }
    public string Name { get; set; }
    public string[] Authors { get; set; }
    public bool FailedToParse { get; set; }
    public Exception? ParseError { get; set; }
    public Dictionary<string, Region> Regions { get; } = [];
    public ModContext(FileInfo modinfo) {
        try {
            if (!modinfo.Exists) {
                GUID = "";
                Name = "";
                Authors = [];
                FailedToParse = true;
                return;
            }
            var template = new {
                id = "id",
                name = "name",
                version = "version",
                authors = "",
                description = "",
                tags = Array.Empty<string>(),
                requirements = Array.Empty<string>(),
                requirement_names = Array.Empty<string>(),
                checksum_override_version = false
            };
            var bobject = JsonConvert.DeserializeAnonymousType(File.ReadAllText(modinfo.FullName), template);
            if (bobject == null) {
                GUID = "";
                Name = "";
                Authors = [];
                FailedToParse = true;
            } else {
                GUID = bobject.id;
                Name = bobject.name;
                Authors = Regex.Split(bobject.authors, "<LINE>");
            }
            // the next LINQ expression are brought to you by capitalized world folders
            if (modinfo.Directory?.GetDirectories().FirstOrDefault(x => string.Equals(x.Name, "world", StringComparison.OrdinalIgnoreCase)) is not { } worldfolder) return;
            var world = new DirectoryInfo(worldfolder.FullName).GetDirectories();
            foreach (var dir in world) {
                if (!dir.Name.EndsWith("-rooms") && world.Any(x => x.Name == dir.Name + "-rooms"))
                    Regions.Add(dir.Name.ToUpper(), new Region(dir));
            }
        } catch (Exception e) {
            ParseError = e;
            FailedToParse = true;
            GUID = "";
            Name = "";
            Authors = [];
        }
    }
    public class Region {
        public List<(string name, int cams)> Rooms = [];
        public DirectoryInfo Directory { get; set; }
        public int TotalScreens { get; set; }
        public Region(DirectoryInfo dir) {
            Directory = dir;
            if (dir.Parent == null) return;
            DirectoryInfo rooms = new(Path.Join(dir.Parent.FullName, $"{dir.Name}-rooms"));
            if (!rooms.Exists) return;
            var roomFiles = rooms.GetFiles();
            foreach (var room in roomFiles.Where(x => x.Name.ToUpper().EndsWith(".TXT") && !x.Name.ToUpper().Contains("_SETTINGS"))) {
                string name = room.Name[..^4].ToUpper();
                int cams = roomFiles.Count(x => x.Name.ToUpper().StartsWith(name) && x.Name.ToUpper().EndsWith(".PNG"));
                Rooms.Add((name, cams));
                TotalScreens += cams;
            }
        }
    }
}