using System.Collections.Immutable;
using System.Numerics;
using Hexa.NET.GLFW;
using Hexa.NET.ImGui;
using Hexa.NET.ImGui.Backends.GLFW;
using Hexa.NET.ImGui.Backends.OpenGL3;
using Hexa.NET.OpenGL;
using HexaGen.Runtime;
using System.Runtime.CompilerServices;
using Hexa.NET.ImGui.Widgets;
using Hexa.NET.ImGui.Widgets.Dialogs;
using Sprinkler;
using GLFWmonitorPtr = Hexa.NET.GLFW.GLFWmonitorPtr;
using GLFWwindowPtr = Hexa.NET.GLFW.GLFWwindowPtr;

NativeCallback<GLFWerrorfun> error;
unsafe {
    error = new(static (errorCode, desciption) =>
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
if (window.IsNull)
{
    Console.WriteLine("Failed to create GLFW window.");
    GLFW.Terminate();
    return;
}

GLFW.MakeContextCurrent(window);

var guiContext = ImGui.CreateContext();
ImGui.SetCurrentContext(guiContext);

// Setup ImGui config.
var io = ImGui.GetIO();
io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;     // Enable Keyboard Controls
io.ConfigFlags |= ImGuiConfigFlags.NavEnableGamepad;      // Enable Gamepad Controls
io.ConfigFlags |= ImGuiConfigFlags.DockingEnable;         // Enable Docking

ImGui.StyleColorsDark();
var style = ImGui.GetStyle();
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
bool filePropertiesW = false;
bool helpW = false;
// Main loop
Exception? lastErr = null;
bool open = true;
OpenFileDialog openFileDialog = new OpenFileDialog {
    CurrentFolder = Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
    OnlyAllowFilteredExtensions = true,
};
openFileDialog.AllowedExtensions.Add(".txt");
while (open) {
    // Poll for and process events
    GLFW.PollEvents();
    if (GLFW.GetWindowAttrib(window, GLFW.GLFW_ICONIFIED) != 0) {
        ImGuiImplGLFW.Sleep(10);
        continue;
    }

    GLFW.MakeContextCurrent(window);
    GL.ClearColor(1, 0.8f, 0.75f, 1);
    GL.Clear(GLClearBufferMask.ColorBufferBit);

    ImGuiImplOpenGL3.NewFrame();
    ImGuiImplGLFW.NewFrame();
    ImGui.NewFrame();
    
    // UI code here
    try {
        if (ImGui.BeginMainMenuBar()) {
            if (ImGui.BeginMenu("File")) {
                if (ImGui.BeginMenu("New")) {
                    foreach (var type in Enum.GetValues<OpenFileType>().Where(x => x != OpenFileType.None)) {
                        if (ImGui.MenuItem(type.ToString())) {
                            if (openFiles.Count == 0) filePropertiesW = true;
                            openFiles.Add(new OpenFileInfo(type));
                        }
                    }
                    ImGui.EndMenu();
                }
                if (ImGui.MenuItem("Open", "Ctrl+O")) {
                    openFileDialog.Show();
                }
                ImGui.BeginDisabled();
                if (ImGui.BeginMenu("Open recent", false)) {
                    ImGui.Text("No recent files found");
                    ImGui.EndMenu();
                }
                ImGui.EndDisabled();
                if (ImGui.MenuItem("Save", "Ctrl+S"));
                if (ImGui.MenuItem("Save as...", "Ctrl+Shift+S"));
                ImGui.Separator();
                if (ImGui.MenuItem("Preferences...")) prefW = true;
                if (ImGui.MenuItem("Quit", "Ctrl+C")) GLFW.SetWindowShouldClose(window, 1);
                ImGui.EndMenu();
            }
            if (ImGui.BeginMenu("Windows")) {
                if (ImGui.MenuItem("File properties")) filePropertiesW = true;
                if (ImGui.MenuItem("Help")) helpW = true;
                ImGui.Separator();
                if (ImGui.MenuItem("Dear ImGui demo")) demoW = true;
                ImGui.EndMenu();
            }
            ImGui.EndMainMenuBar();
        }
        ImGui.DockSpaceOverViewport();
        if (prefW) Windows.Preferences(ref prefW);
        int i = 0;
        foreach (var file in openFiles) file.DrawWindow(i++);
        if (openFiles.Count == 0) activeFile = null;
        if (filePropertiesW) Windows.Properties(ref filePropertiesW, activeFile);
        if (helpW) Windows.Help(ref helpW);
        //openFileDialog.Draw(ImGuiWindowFlags.None);
        DialogManager.Draw();
        if (demoW) ImGui.ShowDemoWindow(ref demoW);
    } catch (Exception e) {
        lastErr = e;
        Console.WriteLine("Error!!11!!");
        Console.WriteLine(e);
        ImGui.OpenPopup("Uncaught exception");
    }
    if (GLFW.WindowShouldClose(window) == 1) open = false;
    
    if (lastErr != null && ImGui.BeginPopupModal("Uncaught exception")) {
        ImGui.Text(lastErr.GetType().Name);
        ImGui.Text(lastErr.Message);
        ImGui.TextDisabled("The app must close now");
        if (ImGui.Button("Okay...")) {
            ImGui.CloseCurrentPopup();
            GLFW.SetWindowShouldClose(window, 1);
        }
        ImGui.EndPopup();
    }
    // UI code end
    
    ImGui.Render();

    GLFW.MakeContextCurrent(window);
    ImGuiImplOpenGL3.RenderDrawData(ImGui.GetDrawData());

    if ((io.ConfigFlags & ImGuiConfigFlags.ViewportsEnable) != 0)
    {
        ImGui.UpdatePlatformWindows();
        ImGui.RenderPlatformWindowsDefault();
    }

    GLFW.MakeContextCurrent(window);

    // Swap front and back buffers (double buffering)
    GLFW.SwapBuffers(window);
}

ImGuiImplOpenGL3.Shutdown();
ImGuiImplOpenGL3.SetCurrentContext(null);
ImGuiImplGLFW.Shutdown();
ImGuiImplGLFW.SetCurrentContext(null);
ImGui.DestroyContext();
GL.Dispose();

// Clean up and terminate GLFW
GLFW.DestroyWindow(window);
GLFW.Terminate();
partial class Program {
    public static List<OpenFileInfo> openFiles = [];
    public static OpenFileInfo? activeFile = null;
}


unsafe class BindingsContext : IGLContext
{
    private GLFWwindowPtr window;

    public BindingsContext(GLFWwindowPtr window) {
        this.window = window;
    }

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