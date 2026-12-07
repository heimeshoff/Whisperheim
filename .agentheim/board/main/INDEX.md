# main -- Index

Catalog of everything in this bounded context: tasks by status, ADRs scoped to this BC,
research touching this BC, and concept synthesis pages.

> Updated by: `model` (tasks), `work` (BC-scoped ADRs, concept page links), `research` (BC-scoped reports).

---

## Tasks by status

<!-- task-counts:start -->
- **Backlog:** 0
- **Todo:** 0
- **Doing:** 0
- **Done:** 135
<!-- task-counts:end -->

### Todo
<!-- todo-list:start -->
<!-- todo-list:end -->

### Doing
<!-- doing-list:start -->
<!-- no tasks in doing -->
<!-- doing-list:end -->

### Done (current-month entries live; older months archived verbatim under `done-archive/` — kept for prior-art search, ADR-0039 convention)
<!-- done-list:start -->
- **main-wkg3x** — Mirror transcript renames and speaker-name edits into the auto-exported Markdown while it is still at its export path (feature) — `done/main-wkg3x-mirror-rename-and-speaker-edits-to-exported-markdown.md`
- **main-p4t7w** — Move the loopback transcribe endpoint's default port from 7777 to 47777 (server, CLI, Claude Code plugin shim, docs, ADR-0001) so it stops clashing with games and dev tools (chore) — `done/main-p4t7w-move-transcribe-endpoint-to-port-47777.md`
- **main-hh6zw** — Peak-normalize audio before decode in TranscriptionService so quiet recordings can no longer collapse to an empty transcript (defense in depth against the sherpa-onnx NemoNormalizePerFeature bug) (bug) — `done/main-hh6zw-peak-normalize-audio-before-decode.md`
- **main-rc541** — Overlay shows a brief "Nothing recognized" state when a real dictation decodes to nothing, instead of silently hiding — so the user knows to speak again rather than hunting for text that never arrived (feature) — `done/main-rc541-overlay-nothing-recognized-state.md`
- **main-ma9j8** — Make an empty dictation result observable — warn with duration/RMS/peak and dump the raw samples as a WAV into a local diagnostics folder (capped ring), so the next lost dictation can be reproduced offline (feature) — `done/main-ma9j8-diagnostics-on-empty-dictation-result.md`
- **main-h7q3z** — Compare WhisperHeim to Handy and Altic Fluid (spike) — `done/main-h7q3z-compare-whisperheim-to-handy-and-altic-fluid.md`
- **main-d8m3p** — Delete unused HighQualityRecorderService / IHighQualityRecorderService (chore) — `done/main-d8m3p-delete-unused-high-quality-recorder-service.md`
- **main-c3x7q** — Call/voice-message recording ignores the saved microphone (always records from system default) (bug) — `done/main-c3x7q-recording-ignores-saved-microphone.md`
- **main-v7k2d** — Hotkey dictation ignores the selected microphone (always captures WaveIn device 0) (bug) — `done/main-v7k2d-dictation-ignores-selected-microphone.md`
- **main-k4t8p** — Speaker name for imported voice messages (feature) — `done/main-k4t8p-speaker-name-for-imported-voice-messages.md`
- **main-m6x4v** — Auto-export transcripts as Markdown to configured default folders (feature) — `done/main-m6x4v-auto-export-md-to-configured-folders.md`
- **main-r8m4q** -- About-page Parakeet link points to v2, app uses v3 -- 2026-06-29 -- `done/main-r8m4q-about-page-parakeet-v3-link.md`
- **main-t9w2k** -- Inline template creation dialog when no template matches -- 2026-06-29 -- `done/main-t9w2k-inline-template-creation-on-no-match.md`
- **main-p3k9d** -- First dictation overlay renders at wrong position (not bottom-center) -- 2026-06-28 -- `done/main-p3k9d-first-overlay-mispositioned.md`
- **main-t6r2k** -- Reduce ASR intra-op threads 4 → 2 -- 2026-06-28 -- `done/main-t6r2k-reduce-asr-threads.md`
- **main-r7n2k** -- Transcode any unsupported audio format via FFmpeg fallback (e.g. .opus) -- 2026-06-19 -- `done/main-r7n2k-ffmpeg-transcode-fallback.md`
- **main-q4m8t** -- whisperheim-transcribe CLI wrapper over POST /transcribe -- 2026-06-19 -- `done/main-q4m8t-whisperheim-transcribe-cli.md`
- **main-h7k2p** -- STT API — POST /transcribe HttpListener server + queue integration -- 2026-06-19 -- `done/main-h7k2p-transcribe-http-endpoint.md`
<!-- done-list:end -->

### Backlog
<!-- backlog-list:start -->
<!-- backlog-list:end -->


## Pointers

- Knowledge half (ADRs / research / concepts / BC README) for this BC: `../../knowledge/contexts/main/INDEX.md`
