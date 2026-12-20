namespace Sprinkler;

public class Message(Message.MessageSeverity sev, string msg, int line) {
    public int Line { get; set; } = line;
    public string Text { get; set; } = msg;
    public MessageSeverity Severity { get; set; } = sev;
    public string? AdditionalInfo { get; set; }
    public enum MessageSeverity {
        Warning,
        Error,
        InternalError
    }
}