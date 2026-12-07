---
id: main-wkg3x
title: Mirror transcript renames and speaker-name edits into the auto-exported Markdown while it is still at its export path
status: done
type: feature
context: main
created: 2026-12-07
completed:
depends_on: []
blocks: []
tags: [export, markdown, transcription, obsidian]
related_adrs: [0014, 0008]
related_research: []
prior_art: [main-m6x4v, main-037, main-036]
---

## Why
The auto-export folder is an Obsidian inbox: transcripts land there as
`<recording name>.md` and wait until the builder ingests them into their wiki.
Today the export is a one-time snapshot (ADR-0008): fixing a title or a
speaker name in WhisperHeim afterwards leaves the inbox note stale, so the
builder ingests the wrong name or the wrong speakers.

## What
Make auto-export a **one-way live mirror**, WhisperHeim -> Markdown, that ends
by itself once the note has left its export path (ADR-0014). No
Obsidian -> WhisperHeim direction — explicitly out of scope.

A mirror operation on the export side (extend `TranscriptAutoExportService`
or add a sibling service in `Services/Export/`; unit-testable without WPF),
called from `TranscriptsPage` after the existing `UpdateAsync` writes:

- **Liveness:** act only if `transcript.ExportedMarkdownPath` is set and a
  file exists at exactly that path. Otherwise silent no-op: never recreate
  the file, leave `ExportedMarkdownPath` untouched.
- **Rename** (`SaveTranscriptNameAsync`): move the file to
  `<same directory as the current file>/<ExportFileName.Sanitize(new name)>.md`,
  then persist the new `ExportedMarkdownPath`. The directory comes from the
  existing path, not from the currently configured export folder.
  - If the sanitized target equals the current path (e.g. the names differ
    only in characters that sanitize identically), do nothing.
  - Disambiguate with ` (2)`, ` (3)` … when the candidate is claimed by a
    sibling transcript's `ExportedMarkdownPath` **or** another file already
    exists on disk there. Never overwrite a file on move.
  - A rename does not rewrite the file's content.
- **Speaker-name edits** (`CommitSpeakerEditAsync` — global rename and
  per-segment override — and `SaveSpeakerNames`): rewrite the file at
  `ExportedMarkdownPath` with `TranscriptMarkdownFormatter.Format`.
- **Failure isolation:** any mirror failure is logged (`Trace.TraceWarning`)
  and swallowed; the rename / speaker edit in WhisperHeim still succeeds and
  the UI behaves as before.

Out of scope: deleting the `.md` when a transcript is deleted; Streams; a
file watcher or any reaction to changes made in Obsidian; changing what
transcription-time export does.

## Acceptance criteria
- [ ] Renaming a transcript whose exported file exists at
      `ExportedMarkdownPath` moves that file to `<sanitized new name>.md` in
      the same directory, with identical content, and the persisted
      `ExportedMarkdownPath` points at the new file. *(unit)*
- [ ] Renaming when the file is missing at `ExportedMarkdownPath` creates no
      file, moves nothing, and leaves `ExportedMarkdownPath` unchanged.
      *(unit)*
- [ ] Renaming a transcript with no `ExportedMarkdownPath` is a no-op on the
      export side. *(unit)*
- [ ] Renaming to a name whose target path is claimed by a sibling
      transcript yields `<name> (2).md`; the sibling's file is untouched.
      *(unit)*
- [ ] Renaming to a name where an unrelated file already exists at the target
      path yields `<name> (2).md`; the unrelated file's content is unchanged.
      *(unit)*
- [ ] Renaming to a name that sanitizes to the current file name moves
      nothing and keeps `ExportedMarkdownPath`. *(unit)*
- [ ] A global speaker rename, a per-segment speaker override, and a
      speaker-names-panel rename each rewrite the existing exported file so
      it equals `TranscriptMarkdownFormatter.Format` of the updated
      transcript. *(unit for the mirror operation; the three call sites wired
      in `TranscriptsPage`)*
- [ ] A speaker-name edit when the file is missing at `ExportedMarkdownPath`
      creates no file. *(unit)*
- [ ] A mirror failure (e.g. target directory not writable / file locked)
      does not throw out of the mirror operation and the transcript's own
      rename / speaker change is still persisted. *(unit)*
- [ ] Existing auto-export behaviour at transcription time is unchanged
      (existing `TranscriptAutoExportServiceTests` still pass).
- [ ] The `main` README's Auto-export entry describes the live mirror and
      its end-of-life rule, citing ADR-0014.

## Notes
- ADR-0014 is already written and amends ADR-0008 — do not edit either ADR;
  implement against 0014.
- Call sites, `src/WhisperHeim/Views/Pages/TranscriptsPage.xaml.cs`:
  `SaveTranscriptNameAsync` (~1483, `UpdateAsync` ~1515),
  `CommitSpeakerEditAsync` (~2065, `UpdateAsync` ~2135), `SaveSpeakerNames`
  (~2219, `UpdateAsync` ~2269). The `UpdateAsync` at ~1641 is audio deletion —
  not a mirror trigger.
- `TranscriptsPage` currently gets no export service; it will need one
  injected (constructed in `App.xaml.cs` next to the existing
  `TranscriptAutoExportService`).
- Reuse: `ExportFileName.Sanitize(name, recordingStartedUtc)`,
  `TranscriptMarkdownFormatter.Format`, and the sibling-claim scan in
  `TranscriptAutoExportService.LoadSiblingClaimsAsync`. Note the difference
  from transcription-time `ResolveExportPath`: that one deliberately ignores
  files on disk (the file may be this session's own earlier export); the
  rename-move must additionally treat any *other* existing file as taken.
- Keep the two writes ordered so a failure can't leave a persisted path that
  points nowhere new: move the file first, then persist the new
  `ExportedMarkdownPath`.
- Known, accepted consequences (in ADR-0014): Obsidian wikilinks are not
  updated by an external rename; Obsidian-side edits to an un-ingested note
  are overwritten by a speaker-name re-export; the mirror only acts on the
  machine where the absolute `ExportedMarkdownPath` resolves.
- Tests: extend `tests/WhisperHeim.Tests/TranscriptAutoExportServiceTests.cs`
  (or a sibling test file) using real temp directories, as the existing
  tests do.

## Outcome

Implemented ADR-0014's one-way live mirror. New `TranscriptExportMirrorService` (Services/Export) with `MirrorRenameAsync` (liveness = file exists at `ExportedMarkdownPath`; moves file in the same directory to the sanitized new name, disambiguating with ` (2)`... against sibling claims and on-disk files, never overwriting; no-op when target equals current path; move first, then persist new path) and `MirrorContentAsync` (rewrites via `TranscriptMarkdownFormatter.Format` when the file exists). Both never throw (Trace.TraceWarning). `TranscriptAutoExportService.LoadSiblingClaimsAsync` was made `internal static` (takes the storage service) for reuse. `TranscriptsPage` gets the mirror (optional ctor param, defaulting to one built from its storage service, so no App/MainWindow wiring change was needed) and calls it after `UpdateAsync` in `SaveTranscriptNameAsync`, `CommitSpeakerEditAsync` and `SaveSpeakerNames`. Nine new tests in `tests/WhisperHeim.Tests/TranscriptExportMirrorServiceTests.cs`; full suite 305/305 green, existing auto-export tests unchanged. The README Auto-export entry update is carried in README_DELTA.