using System.Numerics;
using System.Text.RegularExpressions;
using Hexa.NET.ImGui;
using Hexa.NET.ImGui.Widgets.Dialogs;
using static Hexa.NET.ImGui.ImGui;
namespace Sprinkler;

public class OpenFileInfo {
    public OpenFileType FileType { get; set; }
    public ModContext? Mod { get; set; }
    public IContextDependentInfo? Info;
    public string? Path { get; set; }
    public bool Saved { get; set; } = true;
    public FileInfo? FInfo { get; set; }
    public string WindowTitle { get; set; }
    public bool WindowOpen = true;
    public string Contents = "";
    public bool Modify { get; set; }
    private bool justCreated = true;
    public Message[] Messages = [];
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
        Refresh();
    }
    public void Refresh() {
        AddInfo();
        if (FInfo?.Directory == null) return;
        var dir = FInfo.Directory;
        while (dir.Parent != null) {
            if (dir.GetFiles().FirstOrDefault(x => x.Name == "modinfo.json") is { } file) {
                Mod = new ModContext(file);
                break;
            }
            dir = dir.Parent;
        }
    }
    public void AddInfo() {
        Messages = [];
        Info = FileType switch {
            OpenFileType.World => new WorldInfo(this),
            _ => null
        };
        if (Info != null) Messages = Info.Refresh();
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
        AddInfo();
    }
    private int cursorX;
    private int cursorY;
    private Vector2 cursorPos;
    void DrawMessages(Message[] msgs) {
        foreach (var msg in msgs) {
            TextColored(msg.Severity switch {
                Message.MessageSeverity.Warning => new Vector4(1f, 1f, 0f, 1f),
                Message.MessageSeverity.Error => new Vector4(1f, 0f, 0f, 1f),
                Message.MessageSeverity.InternalError => new Vector4(1f, 0f, 1f, 1f),
                _ => new Vector4(1f, 1f, 1f, 1f),
            }, msg.Severity switch {
                Message.MessageSeverity.Warning => "*",
                Message.MessageSeverity.Error => "!",
                Message.MessageSeverity.InternalError => "!",
                _ => ""
            });
            SameLine();
            Text(msg.Text);
            if (msg.AdditionalInfo == null) continue;
            Indent();
            TextDisabled(msg.AdditionalInfo);
            Unindent();
        }
    }
    public void DrawWindow(int i) {
        if (justCreated) {
            SetNextWindowDockID(Program.DockspaceID);
            justCreated = false;
        }
        if (Begin($"{WindowTitle}##{i}", ref WindowOpen)) {
            BeginGroup();
            Text($"({cursorX}, {cursorY})");
            bool prob = false;
            if (Messages.Count(x => x.Severity == Message.MessageSeverity.Warning) is var warns and > 0) {
                SameLine();
                TextColored(new Vector4(1f, 1f, 0f, 1f), warns.ToString());
                prob = true;
            }
            if (Messages.Count(x => x.Severity == Message.MessageSeverity.Error) is var errs and > 0) {
                SameLine();
                TextColored(new Vector4(1f, 0f, 0f, 1f), errs.ToString());
                prob = true;
            }
            if (Messages.Count(x => x.Severity == Message.MessageSeverity.InternalError) is var intErrs and > 0) {
                SameLine();
                TextColored(new Vector4(1f, 0f, 1f, 1f), intErrs.ToString());
                prob = true;
            }
            if (!prob) {
                SameLine();
                Text("All good");
            }
            EndGroup();
            if (prob && BeginItemTooltip()) {
                Text("See the Problems window for details");
                EndTooltip();
            }
            if (!Saved) {
                SameLine();
                TextDisabled("Unsaved");
            }
            int lineCount = Contents.Split('\n').Length;
            BeginChild("##textFieldWithNumbers");
            PushStyleVarY(ImGuiStyleVar.ItemSpacing, 0);
            Spacing();
            PushStyleVarY(ImGuiStyleVar.CellPadding, 0);
            if (BeginTable("LineCountTable", 1, ImGuiTableFlags.RowBg | ImGuiTableFlags.NoHostExtendX, new Vector2(7*((int)Math.Floor(Math.Log10(lineCount))+4), -float.Epsilon))) {
                for (int j = 0; j < lineCount; j++) {
                    TableNextRow();
                    TableSetColumnIndex(0);
                    BeginGroup();
                    Text((j+1).ToString());
                    Message[] msgs = Messages.Where(x => x.Line == j).ToArray();
                    if (msgs.Length > 0) {
                        if (Windows.warnings && msgs.Any(x => x.Severity == Message.MessageSeverity.Warning)) {
                            SameLine(0, 1f);
                            TextColored(new Vector4(1f, 1f, 0f, 1f), "*");
                        }
                        if (Windows.errors && msgs.Any(x => x.Severity == Message.MessageSeverity.Error)) {
                            SameLine(0, 1f);
                            TextColored(new Vector4(1f, 0f, 0f, 1f), "!");
                        }
                        if (msgs.Any(x => x.Severity == Message.MessageSeverity.InternalError)) {
                            SameLine(0, 1f);
                            TextColored(new Vector4(1f, 0f, 1f, 1f), "#");
                        }
                    }
                    EndGroup();
                    if (!BeginItemTooltip()) continue;
                    DrawMessages(msgs);
                    EndTooltip();
                }
                EndTable();
            }
            PopStyleVar(2);
            /*BeginGroup();
            for (int j = 0; j < lineCount; j++) {
                Text((j+1).ToString());
                if (Messages.Where(x => x.Line == j).ToArray() is not { Length: > 0 } msgs) continue;
                if (msgs.Any(x => x.Severity == Message.MessageSeverity.Warning)) {
                    SameLine();
                    TextColored(new Vector4(1f, 1f, 0f, 1f), "*");
                }
                if (msgs.Any(x => x.Severity == Message.MessageSeverity.Error)) {
                    SameLine();
                    TextColored(new Vector4(1f, 0f, 0f, 1f), "!");
                }
                if (msgs.Any(x => x.Severity == Message.MessageSeverity.InternalError)) {
                    SameLine();
                    TextColored(new Vector4(1f, 0f, 1f, 1f), "#");
                }
            }
            EndGroup();*/
            SameLine();
            cursorPos = GetCursorScreenPos();
            unsafe {
                if (InputTextMultiline("##fileContents",
                        ref Contents, 65535, new Vector2(-float.Epsilon, GetItemRectSize().Y + 6), ImGuiInputTextFlags.AllowTabInput | ImGuiInputTextFlags.CallbackAlways,
                        x => { 
                            int cpos = Math.Max(Math.Min(Contents.Length - 1, x->CursorPos), 0);
                            string sub = Contents[..cpos];
                            cursorX = cpos - sub.LastIndexOf('\n') - 1;
                            cursorY = sub.Count(y => y == '\n');
                            return 0;
                        }
                    )) {
                    Saved = false;
                    if (Info != null) Messages = Info.Refresh();
                }
            }
            if (Messages.Where(x => x.Line == cursorY).ToArray() is { Length: > 0 } msgsTheSecondOne) {
                SetNextWindowPos(cursorPos + new Vector2(7*cursorX + 5, GetFontSize()*(cursorY+1)+3));
                if (Begin("##codeOverlay", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoDocking | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav)) {
                    string[] compl = Info?.GetCompletion(cursorX, cursorY) ?? [];
                    if (compl.Length > 0) {
                        if (BeginListBox("##compListBox", new Vector2(compl.MaxBy(x => x.Length)!.Length * 7, GetFontSize() * 5))) {
                            Selectable("Selected", true);
                            Selectable("Not selected", false);
                            EndListBox();
                        }
                        if (Info?.HasCustomUI is true || msgsTheSecondOne.Length > 0)
                            Separator();
                    }
                    if (Info?.HasCustomUI is true) {
                        if (msgsTheSecondOne.Length > 0)
                            Separator();
                    }
                    DrawMessages(msgsTheSecondOne);
                }
                End();
            }
            EndChild();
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
public interface IContextDependentInfo {
    public OpenFileInfo File { get; set; }
    public void DrawInfo();
    public Message[] Refresh();
    public string[] GetCompletion(int cx, int cy);
    public void DrawCustomUI();
    public bool HasCustomUI { get; protected set; }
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