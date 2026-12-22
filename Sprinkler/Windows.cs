using System.Numerics;
using Hexa.NET.ImGui;
using static Hexa.NET.ImGui.ImGui;

namespace Sprinkler;

public static class Windows {
    public static void Preferences(ref bool open) {
        if (Begin("Preferences", ref open)) {
            if (BeginTabBar("prefTabBar")) {
                if (BeginTabItem("General")) {
                    Text("Lorem ipsum");
                    EndTabItem();
                }
                if (BeginTabItem("Not general")) {
                    Text("Lorem ipsum²");
                    EndTabItem();
                }
                EndTabBar();
            }
        }
        End();
    }
    public static void Properties(ref bool open, OpenFileInfo? activeFile) {
        if (Begin("File properties", ref open)) {
            if (activeFile is not null) {
                Text(activeFile.WindowTitle);
                if (BeginCombo("File type", activeFile.FileType.ToString())) {
                    foreach (var type in Enum.GetValues<OpenFileType>().Where(x => x != OpenFileType.None)) {
                        if (!Selectable(type.ToString())) continue;
                        activeFile.FileType = type;
                        activeFile.AddInfo();
                    }
                    EndCombo();
                }
                if (activeFile.Mod != null) {
                    if (activeFile.Mod.FailedToParse && activeFile.Mod.ParseError != null) {
                        Separator();
                        Program.DrawErrorMessage(activeFile.Mod.ParseError, "Mod context");
                    } else {
                        Separator();
                        Text($"Mod: {activeFile.Mod.Name}");
                        TextDisabled(activeFile.Mod.GUID);
                        if (activeFile.Mod.Authors.Length == 1) Text($"By {activeFile.Mod.Authors[0]}");
                        else {
                            Text("By");
                            Indent();
                            foreach (string author in activeFile.Mod.Authors) {
                                Text(author);
                            }
                            Unindent();
                        }
                        if (activeFile.Mod.Regions.Count > 0 && CollapsingHeader("Regions")) {
                            foreach (var region in activeFile.Mod.Regions.Where(region => TreeNode($"{region.Key}: {region.Value.Rooms.Count} rooms / {region.Value.TotalScreens} screens"))) {
                                if (BeginChild($"##{region.Key}roomlist")) {
                                    foreach ((string name, int cams) in region.Value.Rooms) {
                                        Text($"{name}: {cams} screens");
                                    }
                                }
                                EndChild();
                                TreePop();
                            }
                        }
                    }
                }
                if (activeFile.Info != null) {
                    Separator();
                    activeFile.Info.DrawInfo();
                }
            } else {
                Text("No file is focused");
            }
        }
        End();
    }
    #region Help
    private static string helpSearch = "";
    private static string helpSelected = "Home";
    public static void Help(ref bool open) {
        if (Begin("Help", ref open)) {
            if (BeginChild("##tree", ImGuiChildFlags.ResizeX | ImGuiChildFlags.Borders | ImGuiChildFlags.NavFlattened)) {
                SetNextItemWidth(-float.Epsilon);
                InputTextWithHint("##treeSearch", "Search...", ref helpSearch, 256);
                if (Selectable("Home")) helpSelected = "Home";
                if (TreeNode("Formats")) {
                    HelpMenuItem("Overview", "Formats/Overview");
                    HelpMenuItem("World", "Formats/World");
                    HelpMenuItem("Properties", "Formats/Properties");
                    HelpMenuItem("Meta properties", "Formats/Meta properties");
                    HelpMenuItem("Room settings", "Formats/Room settings");
                    HelpMenuItem("Custom pearls and broadcasts", "Formats/Custom pearls and broadcasts");
                    HelpMenuItem("Locks", "Formats/Locks");
                    HelpMenuItem("Dialogue", "Formats/Dialogue");
                    TreePop();
                }
            }
            EndChild();
            SameLine();
            BeginGroup();
            bool hasContent = !string.IsNullOrWhiteSpace(helpSelected);
            Text(hasContent ? helpSelected : "Select a topic on the left");
            if (hasContent) {
                if (HelpPages.TryGetValue(helpSelected, out var page)) {
                    Separator();
                    page();
                } else TextDisabled("Could not find the page contents for this topic");
            }
            EndGroup();
        }
        End();
    }
    private static void HelpMenuItem(string label, string path) {
        if (Selectable(label)) helpSelected = path;
    }
    private static Dictionary<string, Action> HelpPages = new() {
        { "Home", () => {
            TextWrapped("This window should help you through using Sprinkler for all your Rain World modding needs. ^[#0F0]green^[#]");
        } },
        { "Formats/Overview", () => {
            TextWrapped("Sprinkler is built with editing specific file formats in mind, but can edit any plain text file, albeit without any format-specific utilities.");
            TextWrapped("Additionally, some formats have a template that is used when creating a new file.");
            TextWrapped("When you open a file, its format is automatically determined based on its path:");
            HelpMarker("* is a placeholder for any string; xx is a region acronym", true);
            if (TextLink("*/world/xx/world_xx.txt")) helpSelected = "Formats/World";
            if (TextLink("*/world/xx/properties.txt")) helpSelected = "Formats/Properties";
            if (TextLink("*/world/xx/MetaProperties.txt")) helpSelected = "Formats/MetaProperties";
            HelpMarker("Custom Region Support feature", true);
            if (TextLink("*/world/xx-rooms/xx_*_settings.txt")) helpSelected = "Formats/Room settings";
            SameLine(); TextDisabled("/"); SameLine(); 
            if (TextLink("*/world/xx/xx_settingstemplate_*.txt")) helpSelected = "Formats/Room settings";
            if (TextLink("*/CustomPearls.txt")) helpSelected = "Formats/Custom pearls and broadcasts";
            SameLine(); TextDisabled("/"); SameLine(); 
            if (TextLink("*/CustomBroadcasts.txt")) helpSelected = "Formats/Custom pearls and broadcasts";
            HelpMarker("Custom Region Support feature", true);
            if (TextLink("*/world/gates/locks.txt")) helpSelected = "Formats/Locks";
            if (TextLink("*/text/text_*/*.txt")) helpSelected = "Formats/Dialogue";
            HelpMarker("This includes files in at most one subfolder of /text_*/", true);
            TextWrapped("Refer to each individual page for more info");
        } },
        { "Formats/World", () => {
            TextWrapped("The format used to define region rooms, creature spawns, conditional links and some other things.");
            TextWrapped("See the modding wiki page for the format itself:");
            TextLinkOpenURL("https://rainworldmodding.miraheze.org/wiki/World_File_Format", "https://rainworldmodding.miraheze.org/wiki/World_File_Format");
        } },
        { "Formats/Properties", () => {} },
        { "Formats/Meta properties", () => {} },
        { "Formats/Room settings", () => {} },
        { "Formats/Custom pearls and broadcasts", () => {} },
        { "Formats/Locks", () => {} },
        { "Formats/Dialogue", () => {} }
    };
    static void HelpMarker(string text, bool sameLine = false) {
        if (sameLine) SameLine();
        TextDisabled("(?)");
        if (!BeginItemTooltip()) return;
        PushTextWrapPos(GetFontSize() * 35.0f);
        TextUnformatted(text);
        PopTextWrapPos();
        EndTooltip();
    }
    #endregion
#if DEBUG
    public static void Debug(ref bool open) {
        if (Begin("Debug", ref open)) {
            
        }
        End();
    }
#endif
    public static bool warnings = true;
    public static bool errors = true;
    public static void Message(ref bool open, OpenFileInfo? file) {
        if (Begin("Problems", ref open)) {
            if (file is not null) {
                Checkbox($"Warnings: {file.Messages.Count(x => x.Severity == Sprinkler.Message.MessageSeverity.Warning)}", ref warnings);
                SameLine();
                Checkbox($"Errors: {file.Messages.Count(x => x.Severity == Sprinkler.Message.MessageSeverity.Error)}", ref errors);
                if (BeginTable("MessageTable", 3, ImGuiTableFlags.RowBg | ImGuiTableFlags.Resizable | ImGuiTableFlags.Reorderable)) {
                    TableSetupColumn("Severity");
                    TableSetupColumn("Message");
                    TableSetupColumn("Line");
                    TableHeadersRow();
                    foreach (var msg in file.Messages) {
                        if (msg.Severity == Sprinkler.Message.MessageSeverity.Warning && !warnings
                            || msg.Severity == Sprinkler.Message.MessageSeverity.Error && !errors) continue;
                        TableNextRow();
                        TableSetColumnIndex(0);
                        TextColored(msg.Severity switch {
                            Sprinkler.Message.MessageSeverity.Warning => new Vector4(1f, 1f, 0f, 1f),
                            Sprinkler.Message.MessageSeverity.Error => new Vector4(1f, 0f, 0f, 1f),
                            Sprinkler.Message.MessageSeverity.InternalError => new Vector4(1f, 0f, 1f, 1f),
                            _ => new Vector4(1f, 1f, 1f, 1f),
                        }, msg.Severity.ToString());
                        TableSetColumnIndex(1);
                        Text(msg.Text);
                        TableSetColumnIndex(2);
                        Text((msg.Line+1).ToString());
                    }
                    EndTable();
                }
            } else {
                Text("No file is focused");
            }
        }
        End();
    }
}