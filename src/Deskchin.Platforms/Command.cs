using System.ComponentModel;
using System.Diagnostics;
using System.Text;
namespace Deskchin.Platforms;

/// <summary>Runs one of the system's own tools and waits for it.</summary>
static class Command
{
    public readonly record struct Result(int Code, string Out, string Error) { public bool Ok => Code == 0; }
    /// <summary>The tool is not on this machine.</summary>
    public const int Missing = -1;

    /// <param name="input">Text for the tool to read. Arguments are passed as they are and never go through a shell.</param>
    public static Result Run(string tool, IEnumerable<string> arguments, string? input = null, int seconds = 30)
    {
        var start = new ProcessStartInfo(tool) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, StandardInputEncoding = new UTF8Encoding(false) };
        foreach (var a in arguments) start.ArgumentList.Add(a);
        Process p; try { p = Process.Start(start)!; } catch (Win32Exception e) { return new(Missing, "", e.Message); }
        using (p)
        {
            var text = p.StandardOutput.ReadToEndAsync(); var error = p.StandardError.ReadToEndAsync();
            try { if (input is not null) p.StandardInput.Write(input); p.StandardInput.Close(); } catch (IOException) { }             // it may have quit without reading
            if (!p.WaitForExit(seconds * 1000)) { p.Kill(true); return new(-2, "", $"{tool} did not answer."); }
            return new(p.ExitCode, text.Result, error.Result);
        }
    }
}
