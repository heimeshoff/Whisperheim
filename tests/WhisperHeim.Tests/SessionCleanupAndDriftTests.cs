using System.IO;
using WhisperHeim.Services.CallTranscription;
using WhisperHeim.Services.Settings;

namespace WhisperHeim.Tests;

/// <summary>
/// Regression tests for two defects found on a cloud-synced data path:
/// deleted sessions left empty read-only folder shells behind, and a recording
/// whose loopback capture stopped early was "drift-corrected" by a factor of 25,
/// which fed the recognizer one multi-minute chunk and crashed it natively.
/// </summary>
public class SessionCleanupAndDriftTests : IDisposable
{
    private readonly string _testRoot;
    private readonly DataPathService _dataPathService;
    private readonly TranscriptStorageService _storage;

    public SessionCleanupAndDriftTests()
    {
        _testRoot = Path.Combine(
            Path.GetTempPath(), "WhisperHeimTests", "cleanup_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testRoot);

        _dataPathService = new DataPathService();
        _dataPathService.Bootstrap.DataPath = Path.Combine(_testRoot, "data");
        _dataPathService.Bootstrap.MachineId = "testmachine";

        _storage = new TranscriptStorageService(_dataPathService);
    }

    public void Dispose()
    {
        try
        {
            if (!Directory.Exists(_testRoot))
                return;
            foreach (var entry in new DirectoryInfo(_testRoot)
                         .EnumerateFileSystemInfos("*", SearchOption.AllDirectories))
            {
                entry.Attributes &= ~FileAttributes.ReadOnly;
            }
            Directory.Delete(_testRoot, recursive: true);
        }
        catch
        {
            // best-effort
        }
    }

    private string CreateReadOnlySessionDir(string name)
    {
        var dir = Path.Combine(_dataPathService.RecordingsPath, name);
        Directory.CreateDirectory(dir);
        new DirectoryInfo(dir).Attributes |= FileAttributes.ReadOnly;
        return dir;
    }

    [Fact]
    public void DeleteSession_removes_a_read_only_session_directory()
    {
        var dir = CreateReadOnlySessionDir("20260101_120000_testmachine");
        var transcriptPath = Path.Combine(dir, "transcript.json");
        File.WriteAllText(transcriptPath, "{}");
        File.WriteAllText(Path.Combine(dir, "mic.wav"), "x");
        File.SetAttributes(Path.Combine(dir, "mic.wav"), FileAttributes.ReadOnly);

        _storage.DeleteSession(transcriptPath);

        Assert.False(Directory.Exists(dir));
    }

    [Fact]
    public void ListTranscriptFiles_cleans_up_an_empty_read_only_session_directory()
    {
        var dir = CreateReadOnlySessionDir("20260102_120000_testmachine");

        var files = _storage.ListTranscriptFiles();

        Assert.Empty(files);
        Assert.False(Directory.Exists(dir));
    }

    [Theory]
    [InlineData(1800.0, 1798.2)] // ~0.1% — real hardware clock drift
    [InlineData(1798.2, 1800.0)]
    public void ComputeLoopbackTimeScale_scales_for_real_clock_drift(double mic, double system)
    {
        var scale = CallTranscriptionPipeline.ComputeLoopbackTimeScale(mic, system);

        Assert.Equal(mic / system, scale, precision: 9);
    }

    [Theory]
    [InlineData(12400.8, 493.2)] // loopback capture stopped after 8 minutes
    [InlineData(493.2, 12400.8)]
    [InlineData(100.0, 95.0)]
    [InlineData(100.0, 0.0)]
    public void ComputeLoopbackTimeScale_does_not_scale_when_durations_are_not_drift(double mic, double system)
    {
        var scale = CallTranscriptionPipeline.ComputeLoopbackTimeScale(mic, system);

        Assert.Equal(1.0, scale);
    }
}
