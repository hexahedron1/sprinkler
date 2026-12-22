using System.Text.RegularExpressions;
using Hexa.NET.ImGui;

namespace Sprinkler;

public class WorldInfo : IContextDependentInfo {
    public OpenFileInfo File { get; set; }
    public string? Name { get; set; }
    public WorldInfo(OpenFileInfo file) {
        File = file;
        if (Regex.Match(file.WindowTitle, @"world_(\w+)\.txt") is { Success: true } match) Name = match.Groups[1].Value.ToUpper();
    }
    public readonly Dictionary<string, RoomInfo> Rooms = [];
    
    public Message[] Refresh() {
        List<Message> msgs = [];
        Rooms.Clear();
        bool inRooms = false;
        bool wasInRooms = false;
        bool inCreatures = false;
        bool wasInCreatures = false;
        int i = 0;
        foreach (string l in File.Contents.Split('\n')) {
            if (string.IsNullOrWhiteSpace(l)) goto Incr;
            string line = Regex.Split(l, "//").First().Trim();
            if (string.IsNullOrWhiteSpace(line)) goto Incr;
            if (line == "ROOMS") {
                if (inRooms) msgs.Add(new Message(Message.MessageSeverity.Error, "Mismatched ROOMS directive", i));
                else if (wasInRooms) msgs.Add(new Message(Message.MessageSeverity.Error, "Only one ROOMS block is allowed", i));
                else inRooms = true;
            } else if (line == "END ROOMS") {
                if (inRooms) {
                    inRooms = false;
                    wasInRooms = true;
                }
                else msgs.Add(new Message(Message.MessageSeverity.Error, "Mismatched END ROOMS directive", i));
            } else if (line == "CREATURES") {
                if (inCreatures) msgs.Add(new Message(Message.MessageSeverity.Error, "Mismatched CREATURES directive", i));
                else if (wasInCreatures) msgs.Add(new Message(Message.MessageSeverity.Error, "Only one ROOMS block is allowed", i));
                else inCreatures = true;
            } else if (line == "END CREATURES") {
                if (inCreatures) {
                    inCreatures = false;
                    wasInCreatures = true;
                }
                else msgs.Add(new Message(Message.MessageSeverity.Error, "Mismatched END CREATURES directive", i));
            } else if (inRooms) {
                msgs.AddRange(RoomInfo.TryParse(line, this, i, out RoomInfo? room));
                if (room == null) continue;
                if(!Rooms.TryAdd(room.Name, room)) 
                    msgs.Add(new Message(Message.MessageSeverity.Error, $"Duplicate room: {room.Name}", i));
            } 
            Incr:
            i++;
        }
        if (inRooms) msgs.Add(new Message(Message.MessageSeverity.Error, "Mismatched ROOMS directive", i));
        if (inCreatures) msgs.Add(new Message(Message.MessageSeverity.Error, "Mismatched CREATURES directive", i));
        if (!wasInRooms) msgs.Add(new Message(Message.MessageSeverity.Error, "Missing ROOMS block", i));
        if (!wasInCreatures) msgs.Add(new Message(Message.MessageSeverity.Error, "Missing CREATURES block", i));
        foreach (var room in Rooms) msgs.AddRange(room.Value.RealizeConnections());
        foreach (var room in Rooms) msgs.AddRange(room.Value.VerifyConnections());
        
        return msgs.ToArray();
    }
    public string[] GetCompletion(int cx, int cy) => [];
    public void DrawCustomUI() {}
    public bool HasCustomUI { get; set; }
    public void DrawInfo() {
        ImGui.Text(Name == null ? "Couldn't detect region acronym" : $"Region: {Name}");
    }
    public class RoomInfo {
        public WorldInfo World { get; set; }
        public string Name { get; set; }
        public string[] ConnectionStrings { get; set; }
        public RoomInfo?[] Connections { get; set; } = [];
        public int Line { get; set; }
        private RoomInfo(string name, string[] connections, WorldInfo world, int line) {
            World = world;
            Name = name;
            ConnectionStrings = connections;
            Line = line;
        }
        public Message[] VerifyConnections() => 
            (from con in Connections.OfType<RoomInfo>() 
                where !con.Connections.Contains(this) 
                select new Message(Message.MessageSeverity.Warning, $"Room does not connect back: {con.Name}", Line)
            ).ToArray();
        public Message[] RealizeConnections() {
            List<Message> msgs = [];
            Connections = new RoomInfo?[ConnectionStrings.Length];
            msgs.AddRange(ConnectionStrings.GroupBy(y => y)
                .Where(y => y.Count() > 1)
                .Select(x => x.First()).Where(x => x != "DISCONNECTED")
                .Select(str => new Message(Message.MessageSeverity.Error, $"Duplicate connection: {str}", Line)));
            for (int i = 0; i < ConnectionStrings.Length; i++) {
                if (ConnectionStrings[i] == "DISCONNECTED")
                    Connections[i] = null;
                else if (World.Rooms.TryGetValue(ConnectionStrings[i], out var other)) {
                    if (other == this)
                        msgs.Add(new Message(Message.MessageSeverity.Error, "Room cannot connect to itself", Line));
                    else Connections[i] = other;
                } else {
                    Connections[i] = null;
                    if (!string.IsNullOrEmpty(ConnectionStrings[i])) msgs.Add(new Message(Message.MessageSeverity.Error, $"Connecting room does not exist in file: {ConnectionStrings[i]}", Line));
                }
            }
            return msgs.ToArray();
        }
        public static Message[] TryParse(string input, WorldInfo world, int line, out RoomInfo? room) {
            List<Message> msgs = [];
            try {
                string[] split = input.Split(':');
                if (!split[0].EndsWith(' ') || !split[1].StartsWith(' '))
                    msgs.Add(new Message(Message.MessageSeverity.Error, "Colon separators must be surrounded by spaces", line));
                string name = split[0].Trim();
                if (string.IsNullOrWhiteSpace(name) || name.Contains(" ")) {
                    room = null;
                    return [new Message(Message.MessageSeverity.Error, string.IsNullOrWhiteSpace(name) ? "Empty room name" : $"Invalid room name: {name}", line)];
                }
                string acr = name.Split('_')[0];
                Console.WriteLine(acr);
                if (world.File.Mod != null) {
                    if (world.File.Mod.Regions.Any(x => x.Key == acr.ToUpper())
                        && world.File.Mod.Regions.FirstOrDefault(x => x.Key == acr.ToUpper())
                            .Value.Rooms.All(x => x.name != name.ToUpper()))
                        msgs.Add(new Message(Message.MessageSeverity.Warning, "Room does not exist in region files", line));
                }
                if (split.Length < 2) {
                    room = null;
                    return [new Message(Message.MessageSeverity.Error, "Missing room connections", line)];
                }
                string[] con = split[1].Split(',', StringSplitOptions.TrimEntries);
                var invalid = con.FirstOrDefault(x => x.Contains(" ") || string.IsNullOrEmpty(x));
                if (invalid != null) {
                    msgs.Add(new Message(Message.MessageSeverity.Error,  string.IsNullOrWhiteSpace(invalid) ? "Empty connection" : $"Invalid room name: {invalid}", line));
                }
                room = new RoomInfo(name, con, world, line);
            } catch (Exception exc) {
                Console.WriteLine(exc);
                room = null;
                msgs.Add(new Message(Message.MessageSeverity.InternalError, $"{exc.GetType().Name}: {exc.Message}", line) { AdditionalInfo = exc.StackTrace });
            }
            return msgs.ToArray();
        }
    }
}