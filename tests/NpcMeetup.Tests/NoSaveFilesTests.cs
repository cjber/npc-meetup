using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

public class NoSaveFilesTests
{
    // A Stardew save slot is a folder named <Farmer>_<id> holding a file of the same name and SaveGameInfo,
    // each with an optional _old backup beside it.
    private static readonly Regex SlotName = new(@"^.+_\d+$");

    [Fact]
    public void NoGameSaveIsTracked()
    {
        string root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, ".git")) && !Directory.Exists(Path.Combine(root, ".git")))
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("repository root not found");

        using Process git = Process.Start(new ProcessStartInfo("git", "-c core.quotePath=false ls-files -z")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        })!;
        string[] tracked = git.StandardOutput.ReadToEnd().Split('\0', StringSplitOptions.RemoveEmptyEntries);
        string error = git.StandardError.ReadToEnd();
        git.WaitForExit();

        Assert.True(git.ExitCode == 0, $"git ls-files failed: {error}");
        Assert.NotEmpty(tracked);
        Assert.DoesNotContain(tracked, IsSaveFile);
        Assert.DoesNotContain(tracked, path => HoldsSaveXml(Path.Combine(root, path)));
    }

    // A save is XML whose root is SaveGame (the slot file) or Farmer (SaveGameInfo), whatever the file is called.
    private static bool HoldsSaveXml(string fullPath)
    {
        var info = new FileInfo(fullPath);
        if (!info.Exists || info.Length > 50L * 1024 * 1024)
            return false;
        var buffer = new byte[512];
        using FileStream stream = info.OpenRead();
        int read = stream.Read(buffer, 0, buffer.Length);
        return StartsWithSaveRoot(System.Text.Encoding.UTF8.GetString(buffer, 0, read));
    }

    private static bool StartsWithSaveRoot(string head)
    {
        string text = head.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
        if (text.StartsWith("<?xml", StringComparison.Ordinal))
        {
            int end = text.IndexOf("?>", StringComparison.Ordinal);
            text = end < 0 ? "" : text[(end + 2)..].TrimStart();
        }
        return text.StartsWith("<SaveGame", StringComparison.Ordinal) || text.StartsWith("<Farmer", StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<SaveGame xmlns:xsi=\"x\">", true)]
    [InlineData("\uFEFF<?xml version=\"1.0\"?><Farmer>", true)]
    [InlineData("<SaveGame>", true)]
    [InlineData("<?xml version=\"1.0\"?>\n<Project Sdk=\"Microsoft.NET.Sdk\">", false)]
    [InlineData("# README mentions <SaveGame> in text", false)]
    public void RecognisesSaveXml(string head, bool expected) => Assert.Equal(expected, StartsWithSaveRoot(head));

    [Theory]
    [InlineData("Saves/Alex_123456789/Alex_123456789", true)]
    [InlineData("Saves/Alex_123456789/Alex_123456789_old", true)]
    [InlineData("x/Alex_1/SaveGameInfo", true)]
    [InlineData("x/Alex_1/SaveGameInfo_old", true)]
    [InlineData("Saves/J\u00f6e_7/J\u00f6e_7", true)]
    [InlineData("tests/fixtures/save/a", true)]
    [InlineData("assets/Factory.png", false)]
    [InlineData("docs/docs", false)]
    [InlineData("README.md", false)]
    public void RecognisesSaveFiles(string path, bool expected) => Assert.Equal(expected, IsSaveFile(path));

    private static bool IsSaveFile(string path)
    {
        string name = StripBackup(Path.GetFileName(path));
        string parent = Path.GetFileName(Path.GetDirectoryName(path) ?? "");
        return path.StartsWith("tests/fixtures/save", StringComparison.Ordinal)
            || name == "SaveGameInfo"
            || (name == parent && SlotName.IsMatch(name));
    }

    private static string StripBackup(string name) => name.EndsWith("_old", StringComparison.Ordinal) ? name[..^4] : name;
}
