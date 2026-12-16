# Elbow Steering Study (Quest 3 + eTactileKit)

中文版见 [README.zh-CN.md](README.zh-CN.md)。

A VR study platform that measures how electrotactile discomfort at the elbow changes steering movements. A participant moves a cursor along a 3D tube with the right arm while the eTactileKit board delivers current that depends on elbow flexion. The Unity app runs standalone on a Meta Quest 3. The experimenter drives it from a browser console on a Windows or Mac computer on the same network.

This is a research prototype. It has had no verified output on a human participant. Read [Safety](#safety) before connecting electrodes to anyone.

## Why

Discomfort from an injured or fatigued joint limits how people move, and so which interfaces they can use. The study simulates that discomfort with electrotactile stimulation and asks whether it changes the speed and accuracy of constrained arm movement. Steering (Accot and Zhai, 1997) is the task because it makes difficulty explicit. Movement time grows linearly with the index of difficulty ID = A / W, where A is path length and W is tube width.

## What the participant does

Each block has eight steering paths. A path is an S-curve from a start ball to a target ball, pushed away from the body or pulled back toward it. The participant keeps the white cursor inside a round tube and finishes as fast and as accurately as possible.

| Factor | Levels |
|---|---|
| Stance | Wall (back against a wall), Free (may step) |
| Feedback | Baseline (no output), Tactile (non-painful sensation), Painful (discomfort) |
| Tube width | 3, 4.5, 6, 9 cm (ID about 20, 13, 10, 6.5 for a 0.6 m path) |
| Direction | push, pull |

Stance x Feedback gives six blocks per participant. Block order follows a Williams design (six rows, chosen by participant number) and the starting stance alternates every six participants. Stimulation ramps in at 45 degrees of elbow flexion and holds from 60 degrees. Tactile and Painful blocks end with an unannounced probe path where the board is silent, to separate expectation from stimulation. After each block the participant answers an in-headset questionnaire (pinch or controller ray).

Participant 0 is a pilot and loads stored calibration values.

## Data

Every session writes four CSV files, on the headset and on the console computer (`Study/Mac/Sessions/`, git-ignored).

| File | Content |
|---|---|
| `*_trials.csv` | one row per path, including `path_length_m` and `steering_id` |
| `*_frames.csv` | cursor, elbow angle and stimulation per frame |
| `*_events.csv` | phase changes, stops, reconnects |
| `*_questionnaire.csv` | block questionnaire answers |

Deviation is the 3D distance from the cursor to the path centreline. The cursor is inside the tunnel when deviation is at most W / 2.

## Requirements

- Meta Quest 3 with developer mode and USB debugging
- Unity 6000.0.46f1 with Android Build Support (only to rebuild the app)
- eTactileKit board 604FE0 on the lab Wi-Fi (UDP discovery 8888, control TCP 8080)
- Windows or macOS with Python 3 (standard library only)
- Headset and computer on the same network that allows TCP 47931

## Quick start (Windows)

All scripts are in `Study/Mac/`.

1. `Build.bat` builds `Quest3-SIID.apk` with Unity in batch mode. Skip this if you have an APK.
2. `Install.bat` installs the APK on a connected Quest over adb.
3. Put the headset on and start **Quest 3 Elbow Study**. The start screen shows the headset IP.
4. `Start.bat` starts the console and opens it in the browser.
5. Type the headset IP, press Enter to connect, enter the participant number, and press Enter to start.

On macOS use `Setup.command`, `Build.command`, `Install.command` and `Start.command`.

## Console keys

| Key | Action |
|---|---|
| Esc | Stop everything |
| Enter | Connect, start, or continue |
| Space | Start the next path (manual start mode) |
| A | Toggle manual or automatic path start |
| R | Resume after a stop |
| 1 / 2 / 3 | Calibration steps (arm, range, level) |
| K | Reconnect and re-measure |
| C | Calibrate current level |
| Up / Down | Change current level |
| D | Export data |

## Bench test of the board

`Study/BoardTest.bat` runs `Study/board_test.py`, a standalone terminal tool that talks to board 604FE0 over Wi-Fi. It starts at zero, caps current at 450 and can drive all 32 electrodes or one. `python Study/board_test.py --check` only connects and configures, with no output.

## Safety

- Electrotactile stimulation on people needs ethics approval and informed consent.
- Test the board on the bench before any skin contact. Never place electrodes on the chest, head or neck, or on anyone with an implanted device.
- Current is capped at 450 in the app and in `board_test.py`.
- Stop with Esc in the console or button B on the right controller. The controller stop works without the network. Do not treat the wireless stop as a hardware emergency stop.
- The headset has no pairing code. It accepts only the first computer that connects after launch. Add a code before running on a shared network.
- Levels in the pilot defaults were set in one session and need re-calibration for each participant.

## Layout

```
Study/
  Mac/              console (console.py, index.html), build and install scripts, board status
  board_test.py     bench tool for the board
  baseline.py       per-person baseline comparison of trials CSVs
  Introduction.md   draft Introduction for the paper
5_APIs/2_Unity_API/Assets/2_Scripts/2_ElbowPrototype/
  ElbowStudySession.cs   study flow, blocks, paths, logging
  MacStudyPanel.cs       headset panel and console commands
  QuestStudyLink.cs      signed TCP link to the console
  VrQuestionnaire.cs     in-headset questionnaire
  ElbowHumanoidAvatar.cs arm and controller display
```

## Reference

Accot, J. and Zhai, S. (1997). Beyond Fitts' law: models for trajectory-based HCI tasks. CHI '97, 295-302.
