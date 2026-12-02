# SoundSlick Keep-Alive

A tiny Windows app that stops a Bluetooth speaker from going to sleep. It was made for, and tested with, a Sound Slick IV, but it works with any speaker you name.

Some Bluetooth speakers drop into an idle state when no sound is playing, and then fail to wake up when sound starts again. This app keeps the speaker's audio link busy so it never goes idle. By default it plays a 20 Hz tone at about -66 dBFS (decibels below full scale). That is far too quiet and too low in pitch to hear. It also tells Windows that media is "playing", because some speakers mute themselves otherwise.

The app has no window or tray icon. It runs in the background and writes a short `log.txt` next to the exe.

## Who it is for

Windows users whose Bluetooth speaker cuts out, goes silent or needs re-pairing after a pause in playback.

## What it needs

- 64-bit Windows 10 or 11. It uses the Windows audio API and the Windows media controls.
- To build it yourself: nothing extra. It uses the .NET Framework 4.x compiler (`csc.exe`) that is already part of Windows.

## Install and use

1. Download `SoundSlickKeepAlive.zip` from the [Releases page](../../releases/latest) and unzip it, or build it yourself (below).
2. Pair your speaker with Windows as usual.
3. Run `SoundSlickKeepAlive.exe`. It looks every 2 seconds for an active audio output whose name contains "Sound Slick", and keeps it awake while it is connected.
   Windows may show a SmartScreen warning, because the exe is not signed. Choose "More info", then "Run anyway".
4. To start it with Windows, press Win+R, type `shell:startup`, and put a shortcut to the exe in that folder.

Options (add them to the shortcut's target, after the exe path):

| Option | What it does |
| --- | --- |
| `--name "X"` | Keep awake any active output whose name contains X, for a speaker other than a Sound Slick. |
| `--silent` | Send pure digital silence instead of the faint tone. Try this only if you can hear the tone. Some speakers still fall asleep on pure silence. |
| `--level 0.001` | Set the tone level, from 0 to 1. The default is 0.0005. An invalid value keeps the default. |
| `--status` | List audio outputs and which apps are playing on them. This prints only from the console build (see below). |

## Stop it or check it

- To stop it, end `SoundSlickKeepAlive.exe` in Task Manager. To stop it starting with Windows, delete the shortcut from `shell:startup`.
- Only one copy runs at a time. Starting it again does nothing.
- To see what it is doing, open `log.txt` next to the exe. If the exe is in a read-only folder (such as Program Files), no log is written, so keep it in a normal folder.

## Build it yourself

In PowerShell, in this folder:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This compiles `SoundSlickKeepAlive.cs` and writes `dist\SoundSlickKeepAlive.exe`. The `-ExecutionPolicy Bypass` part is needed because Windows blocks downloaded scripts by default.

For the console version, which shows `--status` output, add `-Console`. It writes `dist\SoundSlickKeepAlive-console.exe`. Then run `dist\SoundSlickKeepAlive-console.exe --status`.

## Limits

- Windows only.
- It keeps one speaker awake: the first active output whose name matches.
- It works only while the speaker is connected. When the speaker disconnects, the app lets go of it and waits for it to come back.

## License

MIT, see `LICENSE`.
