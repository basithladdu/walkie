# Walkie

Talk to the Claude desktop app from your phone while you walk, over a free Google Meet call.
Walkie is a small Windows window that opens the call, shows the line is open, and cuts it off with one button.

![Whiteboard: your voice goes from the iPhone through Google Meet to the laptop speaker, and Claude's mic hears it. Claude's voice goes back the same way.](whiteboard.png)

## Use it

1. Run `build.cmd`, then `Walkie.exe`. Copy a Google Meet link, click **Paste link**, then **Open line**, and join with the mic on.
2. Start a voice call in the Claude desktop app, using the laptop's own speaker and mic.
3. Join the same meeting on your phone with the same Google account, from another room.

Needs Windows, Chrome and the Claude desktop app. Nothing else to install.

## Stay safe

Anyone in the call, or in the room with the laptop, can talk to Claude on your PC.

- Close the door, keep the meeting on "Trusted", and never let in anyone who asks to join.
- Your link stays in `walkie.local.txt`, which git ignores. Never share it.
- Walkie records nothing, but Google Meet can. Turn off its notes and transcript.

## Status

Early. The PC and a second device have joined the same call. The phone's voice reaching Claude, a long walk, a locked phone and
lost signal are not proven yet. Two virtual sound cables can replace the speaker and mic (see `walkie.example.txt`), also untested.

Not made by or linked to Anthropic or Google.
