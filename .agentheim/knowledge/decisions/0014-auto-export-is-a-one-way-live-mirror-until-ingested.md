---
id: 0014
title: Auto-export is a one-way live mirror (WhisperHeim -> Markdown) until the note leaves its export path
scope: main
status: accepted
date: 2026-12-07
supersedes: []
superseded_by: []
amends: [0008]
related_tasks: [main-wkg3x]
related_research: []
---

# ADR 0014: Auto-export is a one-way live mirror until the note leaves its export path

## Context
ADR-0008 made auto-export a transcription-time snapshot and accepted that
renaming a recording afterwards orphans the old `<old-name>.md`. In practice
the export folder is an Obsidian inbox: notes sit there until the builder
ingests them into their wiki. While a note is still in that inbox, a title or
speaker-name correction made in WhisperHeim should show up in the note —
otherwise the builder ingests a stale name / stale speakers.

A two-way sync (Obsidian rename -> WhisperHeim title) was considered and
explicitly declined by the builder (2026-12-07).

## Decision
Auto-export becomes a **one-way live mirror**, WhisperHeim -> Markdown file,
with a self-terminating lifetime:

- **Liveness test:** the mirror acts only if a file exists at the transcript's
  persisted `ExportedMarkdownPath`. Nothing else is consulted (no folder scan,
  no marker inside the file, no check against the currently configured export
  folder).
- **Rename** of a transcript in WhisperHeim moves the file to
  `<same directory>/<sanitize(new name)>.md` and persists the new
  `ExportedMarkdownPath`. The target is disambiguated with ` (2)`, ` (3)` …
  against sibling transcripts' claims **and** against any other file already
  on disk at the candidate path — a move never overwrites a file.
- **Speaker-name changes** (global rename, per-segment override, speaker-names
  panel) rewrite the file's content via `TranscriptMarkdownFormatter.Format`.
- **End of life:** once the file is no longer at `ExportedMarkdownPath`
  (ingested, moved, renamed or deleted in Obsidian), every mirror operation is
  a silent no-op. The file is **never recreated** and the stale path is left
  as-is. The next re-transcription still exports afresh, as ADR-0008 defines.
- **Failure isolation:** a mirror failure (locked file, unwritable folder) is
  logged and swallowed; the rename / speaker edit in WhisperHeim still
  succeeds.

Everything else in ADR-0008 stands (session-directory identity,
sibling-claim collision rule at transcription time, silent skip on a missing
folder). Only its "a rename without re-transcription does not touch the
export" clause and its rejected alternative "chase renames into the export
folder" are reversed.

## Consequences
### Positive
- An un-ingested note always carries the current title and speaker names.
- No watcher, no background scan, no identity marker in the note — the mirror
  is a synchronous side effect of the two edits that matter.
- Ingesting the note ends the relationship without any explicit step.

### Negative / Neutral
- A speaker-name change rewrites the whole file: edits made in Obsidian to a
  note that is still at its export path are lost. Accepted — the inbox note is
  WhisperHeim's until ingested.
- A rename done by WhisperHeim is an external rename from Obsidian's point of
  view: `[[wikilinks]]` to the old name are not updated.
- `ExportedMarkdownPath` is an absolute path in the synced `transcript.json`,
  while export folders are machine-local. The mirror therefore only acts on a
  machine where that path resolves; elsewhere it is a no-op.
- "Ingested" is inferred purely from the file being gone. A note that was
  copied (not moved) into the wiki keeps being mirrored in the inbox.
- Renaming a file in Obsidian still does not reach WhisperHeim, and ends the
  mirror for that note.

## Alternatives considered
- **Two-way sync** (FileSystemWatcher + frontmatter id + startup reconcile).
  Declined by the builder — more machinery than the inbox workflow needs.
- **Recreate the file when missing.** Rejected — would resurrect notes the
  builder has already ingested or deleted.
- **Follow the note by an id in frontmatter.** Rejected — the builder wants
  the mirror to stop at ingest, not follow the note into the wiki.

## References
- ADR-0008 (amended by this ADR)
- `src/WhisperHeim/Services/Export/TranscriptAutoExportService.cs`
- `src/WhisperHeim/Views/Pages/TranscriptsPage.xaml.cs` —
  `SaveTranscriptNameAsync`, `CommitSpeakerEditAsync`, `SaveSpeakerNames`
