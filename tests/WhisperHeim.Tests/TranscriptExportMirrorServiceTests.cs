using System.IO;
using WhisperHeim.Services.CallTranscription;
using WhisperHeim.Services.Export;
using WhisperHeim.Services.Settings;

namespace WhisperHeim.Tests;

/// <summary>Covers <see cref="TranscriptExportMirrorService"/> (task main-wkg3x, ADR-0014).</summary>
public class TranscriptExportMirrorServiceTests : IDisposable
{
    private readonly string _testRoot;
    private readonly DataPathService _dataPathService;
    private readonly TranscriptStorageService _storage;
    private readonly TranscriptExportMirrorService _sut;
    private readonly string _exportDir;

    public TranscriptExportMirrorServiceTests()
    {
        _testRoot = Path.Combine(
            Path.GetTempPath(), "WhisperHeimTests", "mirror_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testRoot);
        _exportDir = Path.Combine(_testRoot, "export");
        Directory.CreateDirectory(_exportDir);

        _dataPathService = new DataPathService();
        _dataPathService.Bootstrap.DataPath = Path.Combine(_testRoot, "data");
        _dataPathService.Bootstrap.MachineId = "testmachine";

        _storage = new TranscriptStorageService(_dataPathService);
        _sut = new TranscriptExportMirrorService(_storage);
    }

    public void Dispose()
    {
        try { if (Directory.Exists(_testRoot)) Directory.Delete(_testRoot, true); } catch { }
    }

    private async Task<CallTranscript> CreateAsync(
        string name, string sessionDirName, string? exportFile, string content = "exported", string speaker = "Speaker 1")
    {
        var sessionDir = Path.Combine(_dataPathService.RecordingsPath, sessionDirName);
        Directory.CreateDirectory(sessionDir);
        var t = new CallTranscript
        {
            Id = Guid.NewGuid().ToString(),
            Name = name,
            RecordingStartedUtc = new DateTimeOffset(2026, 7, 9, 12, 0, 0, TimeSpan.Zero),
            RecordingEndedUtc = new DateTimeOffset(2026, 7, 9, 12, 1, 0, TimeSpan.Zero),
            Segments = new List<TranscriptSegment>
            {
                new() { Speaker = speaker, StartTime = TimeSpan.Zero, EndTime = TimeSpan.FromSeconds(1), Text = "Hello", IsLocalSpeaker = false },
            },
        };
        if (exportFile is not null)
        {
            var path = Path.Combine(_exportDir, exportFile);
            File.WriteAllText(path, content);
            t.ExportedMarkdownPath = path;
        }
        await _storage.SaveAsync(t, sessionDir);
        return t;
    }

    private async Task<CallTranscript> ReloadAsync(CallTranscript t) =>
        (await _storage.LoadAsync(t.FilePath!))!;

    [Fact]
    public async Task Rename_MovesFileKeepingContent_AndPersistsPath()
    {
        var t = await CreateAsync("Old", "s1", "Old.md", "body");
        t.Name = "New";
        await _sut.MirrorRenameAsync(t);

        var expected = Path.Combine(_exportDir, "New.md");
        Assert.False(File.Exists(Path.Combine(_exportDir, "Old.md")));
        Assert.Equal("body", File.ReadAllText(expected));
        Assert.Equal(expected, (await ReloadAsync(t)).ExportedMarkdownPath);
    }

    [Fact]
    public async Task Rename_FileMissing_CreatesNothing_PathUnchanged()
    {
        var t = await CreateAsync("Old", "s1", "Old.md");
        var oldPath = t.ExportedMarkdownPath;
        File.Delete(oldPath!);
        t.Name = "New";
        await _sut.MirrorRenameAsync(t);

        Assert.Empty(Directory.GetFiles(_exportDir));
        Assert.Equal(oldPath, (await ReloadAsync(t)).ExportedMarkdownPath);
    }

    [Fact]
    public async Task Rename_NoExportedPath_IsNoOp()
    {
        var t = await CreateAsync("Old", "s1", null);
        t.Name = "New";
        await _sut.MirrorRenameAsync(t);

        Assert.Empty(Directory.GetFiles(_exportDir));
        Assert.Null((await ReloadAsync(t)).ExportedMarkdownPath);
    }

    [Fact]
    public async Task Rename_TargetClaimedBySibling_Disambiguates()
    {
        var sibling = await CreateAsync("Taken", "s2", "Taken.md", "sibling");
        var t = await CreateAsync("Old", "s1", "Old.md", "mine");
        t.Name = "Taken";
        await _sut.MirrorRenameAsync(t);

        Assert.Equal("sibling", File.ReadAllText(sibling.ExportedMarkdownPath!));
        Assert.Equal("mine", File.ReadAllText(Path.Combine(_exportDir, "Taken (2).md")));
    }

    [Fact]
    public async Task Rename_TargetExistsOnDisk_Disambiguates_NeverOverwrites()
    {
        File.WriteAllText(Path.Combine(_exportDir, "Taken.md"), "unrelated");
        var t = await CreateAsync("Old", "s1", "Old.md", "mine");
        t.Name = "Taken";
        await _sut.MirrorRenameAsync(t);

        Assert.Equal("unrelated", File.ReadAllText(Path.Combine(_exportDir, "Taken.md")));
        Assert.Equal("mine", File.ReadAllText(Path.Combine(_exportDir, "Taken (2).md")));
    }

    [Fact]
    public async Task Rename_SanitizesToCurrentName_MovesNothing()
    {
        var t = await CreateAsync("Old", "s1", "Old.md", "body");
        var path = t.ExportedMarkdownPath;
        t.Name = "Old."; // trailing dot is trimmed by sanitization
        await _sut.MirrorRenameAsync(t);

        Assert.Equal("body", File.ReadAllText(path!));
        Assert.Single(Directory.GetFiles(_exportDir));
        Assert.Equal(path, (await ReloadAsync(t)).ExportedMarkdownPath);
    }

    [Fact]
    public async Task SpeakerEdit_RewritesExistingFile()
    {
        var t = await CreateAsync("Old", "s1", "Old.md", "stale", speaker: "Alice");
        await _sut.MirrorContentAsync(t);

        Assert.Equal(TranscriptMarkdownFormatter.Format(t), File.ReadAllText(t.ExportedMarkdownPath!));
        Assert.Contains("Alice", File.ReadAllText(t.ExportedMarkdownPath!));
    }

    [Fact]
    public async Task SpeakerEdit_FileMissing_CreatesNothing()
    {
        var t = await CreateAsync("Old", "s1", "Old.md");
        File.Delete(t.ExportedMarkdownPath!);
        await _sut.MirrorContentAsync(t);

        Assert.Empty(Directory.GetFiles(_exportDir));
    }

    [Fact]
    public async Task MirrorFailure_DoesNotThrow_AndTranscriptStaysPersisted()
    {
        var t = await CreateAsync("Old", "s1", "Old.md");
        t.Name = "New";
        await _storage.UpdateAsync(t);

        using var locked = new FileStream(
            t.ExportedMarkdownPath!, FileMode.Open, FileAccess.Read, FileShare.None);
        await _sut.MirrorRenameAsync(t);
        await _sut.MirrorContentAsync(t);

        Assert.Equal("New", (await ReloadAsync(t)).Name);
    }
}
