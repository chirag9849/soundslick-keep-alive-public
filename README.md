# SoundSlick Keep-Alive

**Windows only** (64-bit Windows 10 or 11). There is no Mac or Linux version.

A tiny Windows app that stops a Bluetooth speaker from going to sleep. It was made for, and tested with, a Sound Slick IV, but it works with any speaker you name.

Some Bluetooth speakers drop into an idle state when no sound is playing, and then fail to wake up when sound starts again. This app keeps the speaker's audio link busy so it never goes idle. By default it plays a 20 Hz tone at about -66 dBFS (decibels below full scale). That is far too quiet and too low in pitch to hear. It also tells Windows that media is "playing", because some speakers mute themselves otherwise.

The app has no window or tray icon. It runs in the background, makes no network connections, and writes a short `log.txt` next to the exe.

## Who it is for

Windows users whose Bluetooth speaker cuts out, goes silent or needs re-pairing after a pause in playback.

## What it needs

- 64-bit Windows 10 or 11. It uses the Windows audio API and the Windows media controls.
- To build it yourself: nothing extra. It uses the .NET Framework 4.x compiler (`csc.exe`) that is already part of Windows.

## Install and use

1. Download `SoundSlickKeepAlive.zip` from the [Releases page](../../releases/latest). Unzip it into a normal folder you can write to, such as `Documents\SoundSlickKeepAlive`. Or build it yourself (below).
2. Pair your speaker with Windows as usual, and connect it.
3. Run `SoundSlickKeepAlive.exe`. Nothing opens. That is expected. Every 2 seconds it looks for an active audio output whose name contains "Sound Slick", and keeps it awake while it is connected.
   Windows may show a SmartScreen warning, because the exe is not signed. Choose "More info", then "Run anyway".
4. Check that it works. Open `log.txt` in the same folder. You should see a line like `Keeping "Speakers (Sound Slick IV)" awake.` (see [What log.txt shows](#what-logtxt-shows)).
5. To start it with Windows, press Win+R, type `shell:startup`, and put a shortcut to the exe in that folder.

### A speaker that is not a Sound Slick

The app needs part of your speaker's name, as Windows shows it. To find it, open Settings > System > Sound and look at the output devices. Or run the app once and open `log.txt`: when no output matches, it lists every active output.

Then make a shortcut to the exe. Right-click the shortcut, choose Properties, and add `--name` and the name at the end of Target, after the closing quote. For example:

```
"C:\Tools\SoundSlickKeepAlive\SoundSlickKeepAlive.exe" --name "JBL Flip 5"
```

Only one copy runs at a time. If a copy is already running, end it in Task Manager first. Otherwise the new copy exits, its options are not used, and `log.txt` says so.

### Options

Add them to the shortcut's Target, after the exe path. Put a space between an option and its value.

| Option | What it does |
| --- | --- |
| `--name "X"` | Keep awake the first active output whose name contains X, for a speaker other than a Sound Slick. Upper and lower case do not matter. |
| `--silent` | Send pure digital silence instead of the faint tone. Try this only if you can hear the tone. Some speakers still fall asleep on pure silence. |
| `--level 0.001` | Set the tone level, from 0 to 0.01, written with a dot. The default is 0.0005 (about -66 dBFS); 0.001 is about -60 dBFS. Higher values are lowered to 0.01, because a loud nonstop 20 Hz tone can harm a speaker. An invalid value keeps the default. The log says when either happens. |
| `--no-media-status` | Do not tell Windows that media is playing. Your keyboard's Play/Pause key then goes to your music app again (see [Things to know](#things-to-know-before-you-leave-it-running)). Some speakers then mute sound from apps that do not report playing themselves. |
| `--status` | List audio outputs and which apps are playing on them. This prints only from the console build (see below). |

The log names any option it did not use, and why.

## What log.txt shows

An example, with made-up device names:

```
2026-12-02 09:00:01  Started v0.1.2. Watching for outputs named like "Sound Slick". Signal: 20 Hz tone at level 0.0005.
2026-12-02 09:00:01  No active output named like "Sound Slick" yet. Active outputs: Speakers (Realtek(R) Audio).
2026-12-02 09:00:15  Keeping "Speakers (Sound Slick IV)" awake.
2026-12-02 11:30:40  Stream lost 0x88890004
2026-12-02 11:30:41  Speaker gone, releasing stream.
2026-12-02 11:30:41  No active output named like "Sound Slick" yet. Active outputs: Speakers (Realtek(R) Audio).
```

- "No active output named like ..." lists the outputs Windows has right now. It is written again only when that list changes.
- "Cannot keep ... awake yet" means the speaker is there but could not be opened, for example because another app uses it in exclusive mode. It is written once, then once an hour while it lasts.
- "keeps breaking and starting again" means the stream to the speaker broke within a minute of starting, several times in a row (often a weak Bluetooth link). While that lasts, one line a minute counts the breaks, and a line says when the stream holds again.
- When the file passes 256 KB, it is deleted and a new `log.txt` starts.

## Things to know before you leave it running

- Windows lists "Sound Slick keep-alive" as playing media (with `--name`, your name instead of "Sound Slick"). You see it in the media panel that opens from the volume icon, and on the lock screen. Its Play and Pause buttons do nothing.
- Windows can send your keyboard's Play/Pause key to this entry instead of your music or video app, so the key seems to do nothing. Pause from the music app itself, or start the app with `--no-media-status`.
- While the app plays into the speaker, Windows may not go to sleep by itself, because an audio stream is open. To check, run `powercfg /requests` in a Command Prompt opened as administrator.
- The speaker's own auto power-off does not happen while the PC is on and the speaker is connected. Turn the speaker off yourself when you are done.
- If the speaker has a microphone, Windows may also show an output with "Hands-Free" in its name. The app skips that one, because using it switches the speaker to phone-call sound quality. To keep that output awake anyway, put "Hands-Free" in `--name`.

## Stop it, check it or remove it

- To stop it, end "SoundSlick Keep-Alive" (`SoundSlickKeepAlive.exe`) in Task Manager. To stop it starting with Windows, delete the shortcut from `shell:startup`.
- To see what it is doing, open `log.txt` next to the exe. It shows the version, the signal it sends, the speaker it keeps awake, and any option it did not use. If the exe is in a read-only folder (such as Program Files), no log is written, so keep it in a normal folder.
- To remove it, stop it, then delete its folder and the startup shortcut. The app writes nothing else: no registry keys and no settings.

### Check the download (optional)

The release zip is built by GitHub Actions from the release's tag, not on anyone's own PC. The release notes name the commit it was built from and the zip's SHA-256, and `SHA256SUMS.txt` sits next to it. To check the zip in PowerShell, run `Get-FileHash .\SoundSlickKeepAlive.zip` and compare. With the [GitHub CLI](https://cli.github.com/), `gh attestation verify SoundSlickKeepAlive.zip --repo <owner>/<repo>` (the owner and name of this repository) checks GitHub's signed record of that build.

## Build it yourself

Get the source with the green Code button > Download ZIP on GitHub, or with `git clone`. Then, in PowerShell, in that folder:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This compiles `SoundSlickKeepAlive.cs` and writes `dist\SoundSlickKeepAlive.exe`. The `-ExecutionPolicy Bypass` part is needed because Windows blocks downloaded scripts by default.

The release download has only the background version. For the console version, which shows `--status` output, add `-Console`. It writes `dist\SoundSlickKeepAlive-console.exe`. Then run `dist\SoundSlickKeepAlive-console.exe --status`.

## Limits

- Windows only.
- It keeps one speaker awake: the first active output whose name matches.
- It works only while the speaker is connected. When the speaker disconnects, the app lets go of it and waits for it to come back.

## License

MIT, see `LICENSE`.
