using CSharp_Extension.Common.Utils.Abstractions.Interfaces;
using CSharp_Extension.Errors.Abstractions.Interfaces;

using Spectre.Console;

namespace CSM_DevTools.Common.Utils;

public class CommandConsoleUtils
    : IConsoleUtils {
    public void Announce(string title, Dictionary<string, object?>? details = null) {
        throw new NotImplementedException();
    }

    public void Error(string title, Dictionary<string, object?>? details = null) {
        throw new NotImplementedException();
    }

    public void Error(IError error) {
        throw new NotImplementedException();
    }

    public void Note(string title, Dictionary<string, object?>? details = null) {
        throw new NotImplementedException();
    }

    public void Success(string title, Dictionary<string, object?>? details = null) {
        throw new NotImplementedException();
    }

    public void Warning(string title, Dictionary<string, object?>? details = null) {
        Write("Warning", title, ConsoleColor.DarkYellow, details);
    }

    public void Write(string severity, string title, ConsoleColor color, Dictionary<string, object?>? details = null) {
        AnsiConsole.MarkupLine($"[yeellow]{severity}: {title}[/]");
    }
}
