using System.Text.RegularExpressions;
using Hexa.NET.ImGui;

namespace Sprinkler;

public class OpenFileInfo {
    public OpenFileType FileType { get; private set; }
    public string? Path { get; set; }
    public bool Saved { get; set; }
    public FileInfo? FInfo { get; set; }
    public string WindowTitle { get; set; }
    public bool WindowOpen;
    public string Contents = "";
    public bool Modify { get; set; }
    public OpenFileInfo(string path) {
        Path = path;
        char s = System.IO.Path.PathSeparator;
        FInfo = new FileInfo(path);
        WindowTitle = FInfo.Name;
        if (!FInfo.Exists)
            FileType = OpenFileType.None;
        else if (Regex.IsMatch(FInfo.FullName, $@".*{s}world{s}(\w{{2,}}){s}world_\1\.txt"))
            FileType = OpenFileType.World;
        else if (Regex.IsMatch(FInfo.FullName, $@".*{s}world{s}(\w{{2,}}){s}properties(?:-\w+)?\.txt"))
            FileType = OpenFileType.Properties;
        else if (Regex.IsMatch(FInfo.FullName, $@".*{s}world{s}(\w{{2,}}){s}MetaProperties\.txt"))
            FileType = OpenFileType.MetaProperties;
        else if (Regex.IsMatch(FInfo.FullName, $@".*{s}world{s}(\w{{2,}})-rooms{s}\1_\w+_settings(?:-\w+)?\.txt"))
            FileType = OpenFileType.RoomSettings;
        else if (Regex.IsMatch(FInfo.FullName, $@".*{s}world{s}(\w{{2,}}){s}\1_settingstemplate_\w+\.txt"))
            FileType = OpenFileType.RoomSettingsTemplate;
        else if (Regex.IsMatch(FInfo.FullName, $@".*{s}CustomPearls\.txt"))
            FileType = OpenFileType.CustomPearls;
        else if (Regex.IsMatch(FInfo.FullName, $@".*{s}CustomBroadcasts\.txt"))
            FileType = OpenFileType.CustomBroadcasts;
        else if (Regex.IsMatch(FInfo.FullName, $@".*{s}world{s}gates{s}locks\.txt"))
            FileType = OpenFileType.Locks;
        else if (Regex.IsMatch(FInfo.FullName, $@".*{s}text{s}text_\w{{3}}{s}(?:\w+{s})*\w+\.txt"))
            FileType = OpenFileType.Dialogue;
        else FileType = OpenFileType.Plaintext;
        if (FInfo.Exists) {
            Contents = File.ReadAllText(Path);
        }
    }
    public OpenFileInfo(OpenFileType type) {
        FInfo = null;
        WindowTitle = "Untitled";
        Contents = FileType switch {
            OpenFileType.World
                => """
                   ROOMS
                   END ROOMS

                   CREATURES
                   END CREATURES
                   """,
            OpenFileType.Properties
                => """
                   Room Setting Templates: 
                   Subregion: 
                   """,
            OpenFileType.RoomSettings
                or OpenFileType.RoomSettingsTemplate
                => """
                   DangerType: Rain
                   CeilingDrips: 0.5
                   RainIntensity: 1
                   RumbleIntensity: 1
                   WaveSpeed: 0.75
                   WaveLength: 0.5
                   WaveAmplitude: 0
                   SecondWaveLength: 0.1666667
                   SecondWaveAmplitude: 0
                   Clouds: 0
                   Grime: 0.5
                   BkgDroneVolume: 0.3
                   BkgDroneNoThreatVolume: 1
                   RandomItemDensity: 0.5
                   RandomItemSpearChance: 0.2
                   WaterReflectionAlpha: 1
                   Palette: 0
                   EffectColorA: 0
                   EffectColorB: 0
                   """,
            OpenFileType.Dialogue => "0-Untitled",
            _ => ""
        };
    }
    public void DrawWindow(int i) {
        string name = $"{WindowTitle}##{Path ?? i.ToString()}";
        if (ImGui.Begin(name, ref WindowOpen)) {
            ImGui.InputTextMultiline("##fileContents", ref Contents, 65535);
            if (ImGui.IsWindowFocused()) Program.activeFile = this;
        }
        ImGui.End();
    }
}

public abstract class ContextDependentInfo(OpenFileInfo file) {
    private OpenFileInfo File { get; set; } = file;
};

public enum OpenFileType {
    None,
    Plaintext,
    World,
    Properties,
    RoomSettings,
    RoomSettingsTemplate,
    CustomPearls,
    CustomBroadcasts,
    Dialogue,
    MetaProperties,
    Locks
}