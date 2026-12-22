using System.Numerics;
using System.Runtime.CompilerServices;
using Hexa.NET.GLFW;
using Hexa.NET.ImGui;
using Hexa.NET.ImGui.Backends.GLFW;
using Hexa.NET.ImGui.Backends.OpenGL3;
using Hexa.NET.ImGui.Widgets.Dialogs;
using Hexa.NET.OpenGL;
using HexaGen.Runtime;
using Sprinkler;
using GLFWmonitorPtr = Hexa.NET.GLFW.GLFWmonitorPtr;
using GLFWwindowPtr = Hexa.NET.GLFW.GLFWwindowPtr;
using static Hexa.NET.ImGui.ImGui;

NativeCallback<GLFWerrorfun> error;
unsafe {
    error = new NativeCallback<GLFWerrorfun>(static (errorCode, desciption) =>
    {
        Console.WriteLine(Utils.DecodeStringUTF8(desciption));
    });
    GLFW.SetErrorCallback(error);
}

GLFW.Init();
string glslVersion = "#version 150";
GLFW.WindowHint(GLFW.GLFW_CONTEXT_VERSION_MAJOR, 3);
GLFW.WindowHint(GLFW.GLFW_CONTEXT_VERSION_MINOR, 2);
GLFW.WindowHint(GLFW.GLFW_OPENGL_PROFILE, GLFW.GLFW_OPENGL_CORE_PROFILE);  // 3.2+ only
var mon = GLFW.GetPrimaryMonitor();
float mainScale = ImGuiImplGLFW.GetContentScaleForMonitor(Unsafe.BitCast<GLFWmonitorPtr, Hexa.NET.ImGui.Backends.GLFW.GLFWmonitorPtr>(mon));
GLFWwindowPtr window = GLFW.CreateWindow((int)(1280 * mainScale), (int)(800 * mainScale), "Sprinkler", null, null);
if (window.IsNull) {
    Console.WriteLine("Failed to create GLFW window.");
    GLFW.Terminate();
    return;
}

GLFW.MakeContextCurrent(window);

var guiContext = CreateContext();
SetCurrentContext(guiContext);

// Setup ImGui config.
var io = GetIO();
io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;     // Enable Keyboard Controls
io.ConfigFlags |= ImGuiConfigFlags.NavEnableGamepad;      // Enable Gamepad Controls
io.ConfigFlags |= ImGuiConfigFlags.DockingEnable;         // Enable Docking

StyleColorsDark();
var style = GetStyle();
style.ScaleAllSizes(mainScale);
style.FontScaleDpi = mainScale;
io.ConfigDpiScaleFonts = true;
io.ConfigDpiScaleViewports = true;

if ((io.ConfigFlags & ImGuiConfigFlags.ViewportsEnable) != 0)
{
    style.WindowRounding = 0.0f;
    style.Colors[(int)ImGuiCol.WindowBg].W = 1.0f;
}

ImGuiImplGLFW.SetCurrentContext(guiContext);

if (!ImGuiImplGLFW.InitForOpenGL(Unsafe.BitCast<GLFWwindowPtr, Hexa.NET.ImGui.Backends.GLFW.GLFWwindowPtr>(window), true))
{
    Console.WriteLine("Failed to init ImGui Impl GLFW");
    GLFW.Terminate();
    return;
}

ImGuiImplOpenGL3.SetCurrentContext(guiContext);
if (!ImGuiImplOpenGL3.Init(glslVersion))
{
    Console.WriteLine("Failed to init ImGui Impl OpenGL3");
    GLFW.Terminate();
    return;
}

GL GL = new(new BindingsContext(window));
// Persistent data
bool demoW = false;
bool prefW = false;
bool helpW = false;
#if DEBUG
bool debugW = false;
#endif
// Main loop
Exception? lastErr = null;
bool open = true;
openFileDialog = new OpenFileDialog {
    CurrentFolder = Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
    OnlyAllowFilteredExtensions = true
};
saveFileDialog = new SaveFileDialog {
    CurrentFolder = Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
    OnlyAllowFilteredExtensions = true
};
saveFileDialog.AllowedExtensions.Add(".txt");
while (open) {
    // Poll for and process events
    GLFW.PollEvents();
    if (GLFW.GetWindowAttrib(window, GLFW.GLFW_ICONIFIED) != 0) {
        ImGuiImplGLFW.Sleep(10);
        continue;
    }

    GLFW.MakeContextCurrent(window);
    GL.ClearColor(0.8f, 0.8f, 0.8f, 1);
    GL.Clear(GLClearBufferMask.ColorBufferBit);

    ImGuiImplOpenGL3.NewFrame();
    ImGuiImplGLFW.NewFrame();
    NewFrame();
    
    // UI code here
    try {
        BeginDisabled(mbox is { Shown: true } || openFileDialog.Shown || saveFileDialog.Shown);
        if (BeginMainMenuBar()) {
            if (BeginMenu("File")) {
                if (BeginMenu("New")) {
                    foreach (var type in Enum.GetValues<OpenFileType>().Where(x => x != OpenFileType.None))
                        if (MenuItem(type.ToString())) CommonActions.New(type);
                    EndMenu();
                }
                if (MenuItem("Open", "Ctrl+O")) CommonActions.Open();
                BeginDisabled();
                if (BeginMenu("Open recent", false)) {
                    Text("No recent files found");
                    EndMenu();
                }
                EndDisabled();
                BeginDisabled(activeFile?.FInfo == null);
                if (MenuItem("Save", "Ctrl+S")) activeFile!.Save();
                EndDisabled();
                BeginDisabled(activeFile == null);
                if (MenuItem("Save as...", "Ctrl+Shift+S")) activeFile!.SaveAs();
                if (MenuItem("Refresh", "Ctrl+R")) activeFile!.Refresh();
                EndDisabled();
                Separator();
                if (MenuItem("Preferences...")) prefW = true;
                if (MenuItem("Quit", "Ctrl+C")) GLFW.SetWindowShouldClose(window, 1);
                EndMenu();
            }
            if (BeginMenu("Edit")) {
                if (MenuItem("Find", "Ctrl+F"));
                if (MenuItem("Replace", "Ctrl+H"));
                EndMenu();
            }
            if (BeginMenu("Windows")) {
                if (MenuItem("File properties")) filePropertiesW = true;
                if (MenuItem("Problems")) messageW = true;
                if (MenuItem("Help")) helpW = true;
                Separator();
#if DEBUG
                if (MenuItem("Debug")) debugW = true;
#endif
                if (MenuItem("Dear ImGui Demo")) demoW = true;
                EndMenu();
            }
            EndMainMenuBar();
        }
        DockspaceID = DockSpaceOverViewport();
        if (prefW) Windows.Preferences(ref prefW);
        int i = 0;
        foreach (var file in openFiles.ToArray()) {
            PushID($"fileWindow{i}");
            file.DrawWindow(i++);
            PopID();
        }
        if (openFiles.Count == 0) activeFile = null;
        if (filePropertiesW) Windows.Properties(ref filePropertiesW, activeFile);
        if (messageW) Windows.Message(ref messageW, activeFile);
        if (helpW) Windows.Help(ref helpW);
        //openFileDialog.Draw(ImGuiWindowFlags.None);
        if (demoW) ShowDemoWindow(ref demoW);
#if DEBUG
        if (debugW) Windows.Debug(ref debugW);
#endif
        EndDisabled();
        DialogManager.Draw();
    } catch (Exception e) {
        lastErr = e;
        Console.WriteLine("Error!!11!!");
        Console.WriteLine(e);
        OpenPopup("Uncaught exception");
    }
    if (GLFW.WindowShouldClose(window) == 1) open = false;
    
    if (lastErr != null && BeginPopupModal("Uncaught exception")) {
        Text(lastErr.GetType().Name);
        Text(lastErr.Message);
        TextDisabled("The app must close now");
        if (Button("Okay...")) {
            CloseCurrentPopup();
            GLFW.SetWindowShouldClose(window, 1);
        }
        EndPopup();
    }
    // UI code end
    
    Render();

    GLFW.MakeContextCurrent(window);
    ImGuiImplOpenGL3.RenderDrawData(GetDrawData());

    if ((io.ConfigFlags & ImGuiConfigFlags.ViewportsEnable) != 0)
    {
        UpdatePlatformWindows();
        RenderPlatformWindowsDefault();
    }

    GLFW.MakeContextCurrent(window);

    // Swap front and back buffers (double buffering)
    GLFW.SwapBuffers(window);
}

ImGuiImplOpenGL3.Shutdown();
ImGuiImplOpenGL3.SetCurrentContext(null);
ImGuiImplGLFW.Shutdown();
ImGuiImplGLFW.SetCurrentContext(null);
DestroyContext();
GL.Dispose();

// Clean up and terminate GLFW
GLFW.DestroyWindow(window);
GLFW.Terminate();
static class CommonActions {
    public static void New(OpenFileType type) {
        if (Program.openFiles.Count == 0) {
            Program.filePropertiesW = true;
            Program.messageW = true;
        }
        Program.openFiles.Add(new OpenFileInfo(type));
    }
    public static void Open() {
        Program.openFileDialog.AllowedExtensions.Clear();
        Program.openFileDialog.AllowedExtensions.Add(".txt");
        Program.openFileDialog.Show((_, res) => {
            if (res == DialogResult.Ok && Program.openFileDialog.SelectedFile != null)
                Program.OpenFile(Program.openFileDialog.SelectedFile);
        });
    }
}
partial class Program {
    public static List<OpenFileInfo> openFiles = [];
    public static OpenFileInfo? activeFile;
    public static bool filePropertiesW;
    public static bool messageW;
    public static void OpenFile(string path) {
        if (openFiles.Count == 0) {
            filePropertiesW = true;
            messageW = true;
        }
        openFiles.Add(new OpenFileInfo(path));
    }
    public static DialogMessageBox? mbox = null;
    public static uint DockspaceID;
    public static SaveFileDialog saveFileDialog;
    public static OpenFileDialog openFileDialog;
    public static void DrawErrorMessage(Exception e, string cause) {
        PushStyleColor(ImGuiCol.ChildBg, new Vector4(1f, 0.25f, 0.25f, 0.15f));
        PushStyleColor(ImGuiCol.Border, new Vector4(1f, 0.43f, 0.5f, 0.5f));
        if (BeginChild($"##errorMessage{e.GetHashCode()}", ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY)) {
            TextDisabled($"From {cause}");
            Text($"Whoops! There be uncaught {e.GetType().Name}: {e.Message}");
            Text("Report this to the developer pretty please");
        }
        EndChild();
        PopStyleColor(2);
    }
}


unsafe class BindingsContext(GLFWwindowPtr window) : IGLContext {
    public nint Handle => (nint)window.Handle;

    public bool IsCurrent => GLFW.GetCurrentContext() == window;

    public void Dispose() { }

    public nint GetProcAddress(string procName) {
        return (nint)GLFW.GetProcAddress(procName);
    }

    public bool IsExtensionSupported(string extensionName) {
        return GLFW.ExtensionSupported(extensionName) != 0;
    }

    public void MakeCurrent() {
        GLFW.MakeContextCurrent(window);
    }

    public void SwapBuffers() {
        GLFW.SwapBuffers(window);
    }

    public void SwapInterval(int interval) {
        GLFW.SwapInterval(interval);
    }

    public bool TryGetProcAddress(string procName, out nint procAddress) {
        procAddress = (nint)GLFW.GetProcAddress(procName);
        return procAddress != 0;
    }
}