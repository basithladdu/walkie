# Walkie

Talk to the Claude desktop app's voice call from an iPhone, over a free Google Meet call.
The call in Claude stays Claude's own. Walkie adds a "line open" sign and a cut-off button on the PC.

## Why this route (checked 26 Dec 2026)

- Anthropic documents phone voice calls for cloud sessions only, not for a session running on this PC:
  https://code.claude.com/docs/en/mobile.md and https://code.claude.com/docs/en/desktop.md
- Our own web page: no proof that Safari keeps the microphone on with the iPhone locked. This PC also had no
  IPv6 address, so a direct connection to mobile data would often need a relay, which is ruled out.
- Google Meet: free one-to-one calls up to 24 hours, and it carries the sound without a relay of ours.
  https://support.google.com/meet/answer/7317473

## Trial (nothing to install)

The laptop's speaker plays the phone's voice and its microphone hears it. Claude's voice goes back the same way.
Anyone in the room can also talk to Claude, so use it only in a closed room.

1. Run `build.cmd` once, then `Walkie.exe`.
2. Copy a Google Meet link, click **Paste link**, then **Open line**, and join.
3. Start "Talk to Claude", then join the same Meet from the iPhone with the same Google account.

## With two sound cables (not set up)

Phone voice: Meet speaker -> cable 1 -> Claude microphone. Claude voice: Claude speaker -> cable 2 -> Meet microphone.
One cable would feed each side its own voice back. Put the device names in `walkie.local.txt` (see `walkie.example.txt`).
The Claude app has its own microphone and speaker choice, so the Windows defaults should not need changing.

Cables checked, none installed:

| Cable | Result |
|---|---|
| VB-CABLE Pack46, driver 3.5.2.0, 31 Oct 2026 | Publisher's own server, Windows 10/11 driver signed through Microsoft, Defender clean. Company use needs a paid licence |
| HiFi-Cable v1007, 2014 | Old-style signature that Windows is phasing out. Avoid |
| VAC Lite 4.71 | One cable only; licence bans income-related use |
| Virtual Cables + usbip-win2 | Free for any use, but experimental and recently had blue-screen bugs |

VB-CABLE zip SHA-256: `bc44e8974191a5a2427d6c979e2dab08dbb09925f3f435dfa2f0ba3e45b6eb90`

## Safety

- The Meet link stays in `walkie.local.txt`, which git ignores. Never admit anyone who asks to join.
- Keep the meeting on "Trusted", never "Open".
- Walkie never records sound and never clicks anything in Claude.
- **Cut off** closes the call window. With cables it mutes the phone's cable first.

## Not tested yet

A real call, the delay, 20 minutes without a drop, the iPhone locked, lost signal, lid closed, and the cable mute.
