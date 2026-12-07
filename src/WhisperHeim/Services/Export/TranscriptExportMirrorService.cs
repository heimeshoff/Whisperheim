using System.Diagnostics;
using System.IO;
using WhisperHeim.Services.CallTranscription;

namespace WhisperHeim.Services.Export;

/// <summary>
/// One-way live mirror WhisperHeim -> auto-exported Markdown (task main-wkg3x,
/// ADR-0014, amends ADR-0008). Called after a transcript rename or a
/// speaker-name edit has been persisted. Acts only while a file still exists at
/// the transcript's <see cref="CallTranscript.ExportedMarkdownPath"/>; otherwise
/// a silent no-op (the file is never recreated). Never throws — a mirror
/// failure is logged and must not affect the edit that triggered it.
/// </summary>
public sealed class TranscriptExportMirrorService
{
    private readonly ITranscriptStorageService _transcriptStorage;

    public TranscriptExportMirrorService(ITranscriptStorageService transcriptStorage)
    {
        _transcriptStorage = transcriptStorage;
    }

    /// <summary>
    /// Moves the exported file to <c>&lt;same dir&gt;/&lt;sanitized new name&gt;.md</c>
    /// (disambiguated, never overwriting) and persists the new
    /// <see cref="CallTranscript.ExportedMarkdownPath"/>. Content is not rewritten.
    /// </summary>
    public async Task MirrorRenameAsync(
        CallTranscript transcript, CancellationToken cancellationToken = default)
    {
        try
        {
            var current = transcript.ExportedMarkdownPath;
            if (string.IsNullOrEmpty(current) || !File.Exists(current))
                return;

            var directory = Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(directory))
                return;

            var sanitized = ExportFileName.Sanitize(transcript.Name, transcript.RecordingStartedUtc);
            var desired = Path.Combine(directory, sanitized + ".md");
            if (IsSamePath(desired, current))
                return;

            var claimed = await TranscriptAutoExportService.LoadSiblingClaimsAsync(
                _transcriptStorage, transcript, cancellationToken);

            bool Taken(string candidate) =>
                !IsSamePath(candidate, current)
                && (claimed.Contains(candidate) || File.Exists(candidate));

            var target = desired;
            var suffix = 2;
            while (Taken(target))
            {
                target = Path.Combine(directory, $"{sanitized} ({suffix}).md");
                suffix++;
            }

            if (IsSamePath(target, current))
                return;

            // Move first, then persist: a failed move must not leave a persisted
            // path that points nowhere.
            File.Move(current, target);

            transcript.ExportedMarkdownPath = target;
            await _transcriptStorage.UpdateAsync(transcript, cancellationToken);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning(
                "[TranscriptExportMirror] Rename mirror failed for '{0}': {1}", transcript.Name, ex.Message);
        }
    }

    /// <summary>
    /// Rewrites the exported file with the transcript's current content (speaker
    /// names changed), if it still exists at <see cref="CallTranscript.ExportedMarkdownPath"/>.
    /// </summary>
    public Task MirrorContentAsync(CallTranscript transcript)
    {
        try
        {
            var current = transcript.ExportedMarkdownPath;
            if (string.IsNullOrEmpty(current) || !File.Exists(current))
                return Task.CompletedTask;

            File.WriteAllText(current, TranscriptMarkdownFormatter.Format(transcript));
        }
        catch (Exception ex)
        {
            Trace.TraceWarning(
                "[TranscriptExportMirror] Content mirror failed for '{0}': {1}", transcript.Name, ex.Message);
        }

        return Task.CompletedTask;
    }

    private static bool IsSamePath(string a, string b) =>
        string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
}
