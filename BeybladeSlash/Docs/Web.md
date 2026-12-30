# Browser and phone

The web build runs in desktop and phone browsers, and plays against the desktop build with the same join codes.
A finger does what the mouse does.

## Build

Needs the Web Build Support module for the project's Unity version.

In Unity: **Tools > Build Web**. The result is in `Builds/Web`. From a terminal, in the project folder:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.5f2\Editor\Unity.exe" -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod WebBuild.Build -logFile web-build.log | Out-Null
```

## Play it on a phone

Put the phone on the same Wi-Fi as the computer, then in the project folder:

```powershell
python Tools/serve_web.py
```

Open the "On your phone" address it prints. The first time, Windows asks whether Python may accept connections:
allow it on private networks.

The server is for testing on your own network. It serves only `Builds/Web`.

## How it differs from the desktop build

- A browser reaches the relay over a secure web socket (WSS), the desktop build over DTLS. The relay joins the two.
- The page is `Assets/WebGLTemplates/FullWindow`: the game fills the window, and touches don't scroll or zoom.
- Phones and tablets play in landscape only. A tap fills the screen and, on Android, locks it sideways. Where the
  browser can't (iPhone), an upright phone shows "Turn your phone sideways" instead of the game. Leaving full screen
  brings the "Tap to play" cover back. An online match keeps running underneath either cover.
- Browsers slow or stop a hidden tab. A host that switches away stalls the match for both players.
- Two tabs of one browser share the same anonymous player, so they can't join each other. Use two browsers, a
  private window, or two devices.

## Comparing the playback delay

The device that joins draws the match 0.05 s behind what it has received, to even out uneven arrival. To compare,
open its page with `?delay=0` at the end of the address (or another number of seconds). The host is not affected.
This is a test switch: remove it once the delay is settled (to be reviewed with the beast animations in).
