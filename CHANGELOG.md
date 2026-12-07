# Changelog

All notable changes to Whisperheim are documented here.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.6] - 2026-12-07

Export-mirror and call-transcription fix release: the auto-exported Markdown
now follows renames and speaker-name edits until you ingest it, and two
recording-session bugs are gone.

### Added
- **Live mirror for auto-exported Markdown** — renaming a transcript now moves
  its exported `.md` to the new name in the same folder (disambiguated as
  `name (2).md`, never overwriting another file), and speaker-name edits
  (global rename, per-segment override, speaker-names panel) rewrite it. The
  mirror is one-way, WhisperHeim to Markdown, and ends by itself: once the file
  is no longer at its export path (ingested, moved or deleted), nothing is
  recreated. A mirror failure is logged and never blocks the rename or edit.

### Fixed
- Deleting a session on a Google Drive data path left an empty folder shell
  behind, because those folders carry the read-only attribute. The attribute is
  now cleared before deleting, and a cleanup that still fails is logged.
- A call recording whose loopback capture stopped early was mistaken for clock
  drift and its loopback timestamps were scaled, which made the recognizer read
  past the end of the file and crash on every retry. Timestamps are now scaled
  only when the two durations differ by at most 2%, loopback audio is read at
  its real file position, and a range past the end returns nothing.

### Changed
- The loopback transcribe endpoint's default port moved from `7777` to
  `47777` (server, CLI and the Claude Code plugin shim) so it stops clashing
  with games and dev tools. External callers that hard-code the old port
  (hotkeys, OBS, Stream Deck) need updating.

## [0.1.5] - 2026-09-11

Lost-dictation fix release: quiet or long hotkey dictations no longer silently
decode to nothing, and when a dictation genuinely produces no text the overlay
says so instead of just disappearing.

### Added
- **"Nothing recognized" overlay state** — when a dictation decodes to an empty
  transcript (raw, or reduced to nothing by the clean-up pipeline), the overlay
  pill re-shows in grey for ~1.5 s before reverting, instead of vanishing
  without feedback. An error still takes precedence, and a fresh recording
  cancels the hold.
- **Empty-dictation diagnostics** — an empty transcript now raises a single
  `EmptyResult` event carrying sample count, duration, RMS, peak, decode time
  and model residency. Dictations of 3 s or more are logged at Warning with the
  raw audio dumped as WAV to `%LOCALAPPDATA%\WhisperHeim\diagnostics\` (capped
  ring, newest kept); shorter ones log at Information without a dump. Set
  `WHISPERHEIM_DISABLE_DIAG_DUMP=1` to suppress the WAV write.
- The `Final:` dictation log line reports RMS and peak of the recorded audio.

### Fixed
- Long/quiet dictations could silently decode to an empty transcript and get
  dropped (a genuine speech-to-text failure, not a UI bug) — root-caused to a
  float32 catastrophic-cancellation bug in sherpa-onnx's per-feature audio
  normalization (upstream PR #3857) that made the INT8 Parakeet encoder collapse
  on certain quiet recordings. Fixed by upgrading sherpa-onnx to 1.13.8.
- As defense in depth against the same failure, every buffer is peak-normalized
  to 0.5 before decode at the single shared choke point in
  `TranscriptionService` — so hotkey dictation, VAD dictation, the HTTP STT
  API, file/stream transcription and call transcription are all covered. Audio
  is only ever amplified, never attenuated, and buffers below the 1e-4 silence
  floor are left untouched rather than boosted into noise. Peak and applied
  gain are reported in the `Transcribed` log line.

### Changed
- `org.k2fsa.sherpa.onnx` is now pinned to the exact version `1.13.8` instead of
  a floating `1.*`, and the unused `Microsoft.ML.OnnxRuntime` package reference
  was removed (it only served to override sherpa's bundled `onnxruntime.dll`,
  and a stale 1.27 build crashes the recognizer against 1.13.8's required ORT
  API 28).
- A real-model quiet-audio regression test guards the fix (red on sherpa-onnx
  1.13.4, green on 1.13.8), extended with gain-stability and
  pure-silence-stays-empty cases. It self-skips when the Parakeet model files
  are not present locally.

## [0.1.4] - 2026-08-20

Recording and transcript-handling release: recordings finally use the
microphone you picked, transcripts can be named and auto-exported as Markdown,
and the app tells you when a new version is out.

### Added
- **Keep the transcription model loaded** — machine-local toggle (tray menu and
  Settings → General) that pins the Parakeet recognizer in memory instead of
  letting it idle-unload. Off by default; toggling loads or unloads immediately.
- **Markdown auto-export** — recorded conversations and imported voice messages
  export as `<name>.md` into two independently-configurable folders on
  transcription completion. Re-transcription overwrites in place; same-titled
  sibling sessions disambiguate to `name (2).md` (ADR-0008).
- **Speaker name on import** — importing audio files prompts once per file for
  the speaker name, which flows into the transcript segments, the SPEAKER NAMES
  panel, and the Markdown export. Dismissing falls back to `Speaker`.
- **Naming of active recordings** — title and speaker names can be edited while
  a recording is still pending transcription.
- **Startup requeue** — sessions whose transcription was interrupted by an app
  exit are re-enqueued on the next start instead of sitting pending forever.
- **Inline template creation** — when a spoken trigger matches no template, a
  dialog offers to create one on the spot.
- **In-app update notification** — notify-only update check via Velopack against
  the GitHub Release feed, surfaced in the status footer.

### Changed
- The displayed app version is now read from the packed Velopack release rather
  than assembly metadata.
- Call transcription self-heals a missing recognizer by loading it on demand
  (ADR-0005), instead of throwing when the model had been idle-unloaded.

### Fixed
- Hotkey dictation recorded from device 0 regardless of the microphone selected
  in Settings; it now resolves the saved device name on every press, and the
  system-default fallback reaches NAudio's `WAVE_MAPPER`.
- Call and voice-message recording always opened the system default microphone;
  it now resolves the saved Dictation microphone too.
- The "Transcribing" state in the transcripts list is derived from the queue's
  active item, so it clears when the queue drains — previously any clicked
  pending item was marked transcribing and stayed that way.
- The hidden tray host window appeared in the Alt-Tab switcher for the life of
  the process (`WS_EX_TOOLWINDOW` is now applied).
- The About page's Parakeet model card link pointed at v2 while the app runs v3.

### Removed
- `HighQualityRecorderService` / `IHighQualityRecorderService` — a 44.1 kHz
  voice-message recorder that was never invoked — and its DI wiring.

## [0.1.3] - 2026-06-28

RAM-optimization release: the idle footprint of the Parakeet recognizer is now
much smaller, and the first dictation after a cold start behaves correctly.

### Added
- Lazy-load, keep-warm, and idle-unload of the Parakeet recognizer — the model
  loads on first use and unloads after a period of inactivity to reclaim memory.
- "Warming-up" overlay state shown when an utterance arrives before the model
  has finished loading, so a fast first press is no longer silently dropped.
- One-shot LOH-compacting GC after startup, and working-set trimming after model
  load and on idle.

### Changed
- Switched from Server GC to Workstation GC (concurrent) to lower idle memory.
- Reduced Parakeet ASR intra-op threads from 4 to 2.

### Fixed
- First dictation overlay rendered at the wrong position; the overlay is now
  pre-warmed so its first show lands bottom-center.

## [0.1.2] - 2026-06-19

Turns Whisperheim into something other tools can call: a local HTTP
transcription API plus a Claude Code plugin.

### Added
- Local STT API: `POST /transcribe` served by an in-process HttpListener, wired
  into the existing transcription queue (ADR-0001).
- `whisperheim-transcribe` CLI wrapper and Claude Code plugin (`/transcribe`
  command) over the new endpoint.
- Status footer showing the STT API endpoint and health.
- FFmpeg fallback that transcodes any unsupported audio format (e.g. `.opus`)
  before transcription.

### Changed
- Renamed the brand display name from "WhisperHeim" to "Whisperheim".

## [0.1.1] - 2026-05-12

### Fixed
- `FirstRunSetupWindow` binding crash on a clean install (Task 108).

## [0.1.0] - 2026-05-12

First public release. Local-only audio Swiss army knife for Windows 11 — no
cloud, no subscription, no internet at runtime.

### Added
- **Dictation** — hold-to-talk global hotkey (`Ctrl + Win`) that streams speech
  straight into the focused text field via Win32 `SendInput`, with Silero VAD
  for speech-boundary detection and a pill-shaped waveform overlay at the cursor.
- **Call & file transcription** — dual microphone + WASAPI loopback capture with
  speaker diarization (out-of-process, crash-safe), a transcription queue, a
  unified recordings/files page, drag-and-drop file transcription, and a
  transcript viewer with export, search, column sorting, and per-segment speaker
  editing.
- **Streams** — transcription of video/audio links.
- **Templates** — voice-triggered and hotkey-triggered text expansion
  (`Ctrl + Win + Alt`), with grouping and built-in system templates.
- **Transcript analysis** via a local Ollama LLM (opt-in).
- **Speech-to-text** powered by Parakeet TDT via sherpa-onnx, with a model
  manager that auto-downloads Parakeet on first run; Silero VAD and Pyannote
  segmentation models ship bundled in the installer.
- **Deterministic clean-text pipeline** (filler-word removal).
- **Settings & UX** — Fluent window with Mica backdrop, light/dark themes, tray
  icon with context menu, Windows startup auto-launch, remembered window
  size/position, start-minimized, configurable data/config path for cloud sync,
  and hot-reload of settings from disk for multi-machine use.
- **Packaging & release** — Velopack installer, tag-triggered GitHub Actions
  release workflow, bundled VAD/segmentation models, FFmpeg detection with a
  first-use install prompt, first-run model-download dialog, uninstall data
  preservation, and a deferred code-signing hook.

### Removed
- Text-to-Speech (Kyutai Pocket TTS) — built during development and then removed
  before release (Task 103).

[0.1.6]: https://github.com/heimeshoff/WhisperHeim/compare/v0.1.5...v0.1.6
[0.1.5]: https://github.com/heimeshoff/WhisperHeim/compare/v0.1.4...v0.1.5
[0.1.4]: https://github.com/heimeshoff/WhisperHeim/compare/v0.1.3...v0.1.4
[0.1.3]: https://github.com/heimeshoff/WhisperHeim/compare/v0.1.2...v0.1.3
[0.1.2]: https://github.com/heimeshoff/WhisperHeim/compare/v0.1.1...v0.1.2
[0.1.1]: https://github.com/heimeshoff/WhisperHeim/compare/v0.1.0...v0.1.1
[0.1.0]: https://github.com/heimeshoff/WhisperHeim/releases/tag/v0.1.0
