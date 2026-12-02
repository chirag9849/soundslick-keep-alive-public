# Changelog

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
