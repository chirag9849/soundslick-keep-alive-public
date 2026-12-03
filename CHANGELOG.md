# Changelog

## v0.1.2 - 2026-12-02

Fixes:
- When the speaker switches off, the app now always logs "Speaker gone" and stops telling Windows that media is playing. Before, this was often skipped, because the audio stream broke before the next device check, and the "keep-alive" media entry stayed "playing" for good.
- An output with "Hands-Free" in its name is skipped unless `--name` asks for it. Windows adds one for speakers with a microphone, and sound sent there switches the speaker to low-quality call mode.
- `--level` now goes up to 0.01. A higher value is lowered to 0.01 and the log says so. Before, values up to 1 (a full-scale 20 Hz tone) were accepted.
- An empty `--name ""` is ignored. Before, it matched every output and kept the first one awake.
- `--name` or `--level` followed straight by another option (`--name --silent`) is now noted as missing its value. Before, the next option was taken as the value and lost.
- Line breaks and other control characters in `--name` become spaces, and a name longer than 200 characters is cut (the log says so), so the name cannot add fake lines to the log or push it past its size limit.
- `--silent` wins over `--level`, in any order.
- An unexpected error is logged once and retried at the next check, instead of closing the app with nothing in the log.
- When Windows cannot list the audio outputs (for example, after its audio service restarts), the app logs it once and asks again with a fresh connection. Before, it could stop finding the speaker until it was restarted.
- A second copy no longer crashes when the first one was started as administrator.
- `--status` prints a clear message when it cannot list the outputs, instead of crashing.
- When the speaker cannot be opened (for example, another app uses it in exclusive mode), the log says so once and then once an hour, instead of every 2 seconds. A media-status error is logged once too.
- A stream that keeps breaking within a minute of starting (a weak Bluetooth link) no longer writes two lines every few seconds, which wiped the log in about an hour. After three such breaks in a row, the log gets one summary line a minute, and a line when the stream holds again. Breaks minutes apart are logged one by one, as before.
- Log time stamps use the same format on every Windows language (no Buddhist or Hijri years, always colons).

New:
- When no output matches the name, the log lists every active output, so you can see which name to give `--name`. It is written again only when the list changes.
- The log names every option it did not use and why (an unknown option, `--name=X` with "=", a comma in `--level`, a missing value), and the start line says the version and which signal it sends.
- A second copy writes to the log why it exits, instead of exiting without a trace.
- New option `--no-media-status`: the app does not tell Windows that media is playing, so the Play/Pause key goes to your music app.
- The exe carries its name and version (shown in Task Manager and in Properties > Details). Before, every version field read 0.0.0.0.
- The release zip also holds `README.md` and `LICENSE`, and is built by GitHub Actions from the release's tag, with its SHA-256 and a signed build record.
- A Windows build check runs on GitHub for every change to the source.
- README: "Windows only" at the very top, how to tell it works, how to find your speaker's name, a shortcut example, a sample log, the side effects of leaving it running (media panel entry, Play/Pause key, sleep, the speaker's auto power-off), how to remove it, and how to get the source. The empty `docs` folder is gone.

## v0.1.1 - 2026-12-02

- README: says what the app really plays (a faint 20 Hz tone by default), lists every option, and explains requirements, how to stop and check it, and limits.
- The log notes when an output cannot take the tone and gets silence instead.
- `build.ps1` builds a 64-bit exe, matching the 64-bit Windows requirement.
- README: the startup shortcut no longer adds `--silent`, which switches to pure digital silence.
- `--level` with an invalid value now keeps the default instead of crashing.
- The media-controls title now uses the `--name` you give, not always "Sound Slick".
- `build.ps1` checks that the compiler and Windows files exist, and `-Console` builds a console version for `--status`.
- Removed unused network code.

## v0.1.0 - 2026-12-02

- Keeps a Bluetooth speaker awake by playing a near-silent signal into its audio output.
- Finds the speaker by name ("Sound Slick" by default, or `--name`).
- `--silent` sends pure digital silence instead of the faint tone.
- Writes a small log file next to the exe.
- `build.ps1` compiles the app with the .NET Framework compiler that ships with Windows.
