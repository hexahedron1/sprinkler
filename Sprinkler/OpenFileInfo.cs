using System.Numerics;
using System.Text.RegularExpressions;
using Hexa.NET.ImGui;
using Hexa.NET.ImGui.Widgets.Dialogs;
using static Hexa.NET.ImGui.ImGui;
namespace Sprinkler;

public class OpenFileInfo {
    public OpenFileType FileType { get; set; }
    public ModContext? Mod { get; set; }
    public string? Path { get; set; }
    public bool Saved { get; set; } = true;
    public FileInfo? FInfo { get; set; }
    public string WindowTitle { get; set; }
    public bool WindowOpen = true;
    public string Contents = "";
    public bool Modify { get; set; }
    private bool justCreated = true;
    public OpenFileInfo(string path) {
        Path = path;
        char s = System.IO.Path.PathSeparator;
        FInfo = new FileInfo(path);
        WindowTitle = FInfo.Name;
        Console.WriteLine($"Opening {FInfo.FullName}");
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
        FileType = type;
        Contents = type switch {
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
        if (justCreated) {
            SetNextWindowDockID(Program.DockspaceID);
            justCreated = false;
        }
        if (Begin($"{WindowTitle}##{i}", ref WindowOpen)) {
            if (!Saved) {
                TextDisabled("Unsaved");
            }
            if (InputTextMultiline("##fileContents", ref Contents, 65535, new Vector2(-float.Epsilon, -float.Epsilon), ImGuiInputTextFlags.AllowTabInput)) {
                Saved = false;
            }
            if (IsWindowFocused()) Program.activeFile = this;
        }
        End();
        if (!WindowOpen) Close();
        else askedConfirm = false;
    }
    private bool askedConfirm;
    public void Close() {
        if (!Saved) {
            if (askedConfirm) return;
            Program.mbox = new DialogMessageBox("Confirm close", "There are unsaved changes. Save before closing?", DialogMessageBoxType.YesNoCancel);
            Program.mbox.Show((_, res) => {
                switch (res) {
                    case DialogResult.Ok:
                        Save();
                        goto case DialogResult.No;
                    case DialogResult.No:
                        Program.openFiles.Remove(this);
                        break;
                    case DialogResult.None:
                    case DialogResult.Cancel:
                    case DialogResult.Failed:
                    default:
                        askedConfirm = false;
                        WindowOpen = true;
                        break;
                }
            });
            askedConfirm = true;
            return;
        }
        Program.openFiles.Remove(this);
    }
    public void SaveAs() {
        if (FInfo is { DirectoryName: not null }) Program.saveFileDialog.CurrentFolder = FInfo.DirectoryName;
        Program.saveFileDialog.Show((_, res) => {
            if (res != DialogResult.Ok) return;
            FInfo = new FileInfo(System.IO.Path.IsPathFullyQualified(Program.saveFileDialog.SelectedFile)
                ? Program.saveFileDialog.SelectedFile
                : System.IO.Path.Join(Program.saveFileDialog.CurrentFolder, Program.saveFileDialog.SelectedFile));
            Save();
        });
    }
    public void Save() {
        if (FInfo == null) {
            SaveAs();  
            return;
        } 
        Console.WriteLine("Saved file");
        File.WriteAllText(FInfo.FullName, Contents);
        Saved = true;
    }
}
public abstract class ContextDependentInfo(OpenFileInfo file) {
    private OpenFileInfo File { get; set; } = file;
};
public class ModContext {
    
}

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