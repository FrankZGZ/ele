# Elbow steering study on Quest 3

[中文方案](README.zh-CN.md) · [Introduction and sources](Introduction.md) · [Mac guide](Mac/README.md) · [Mouse preview](Preview.html)

Does freedom to reposition change the performance cost of movement-contingent elbow feedback? The checked-in scene starts in **Dry Run**, with device output locked. Keep the device disconnected for rehearsal. The study reuses eTactileKit hardware. No human or physical output testing is implied by a successful build.

## Session design

Each participant performs 72 formal paths and eight practice paths. Each stance begins with four unscored practice paths that cover all three widths and both directions. Each stance has three feedback blocks. Each block shuffles three clearances × two directions × two repetitions, for 12 paths. There are no extra trials. Practice is logged separately.

| Factor | Definition |
|---|---|
| Stance | Free allows body movement and stepping. Wall requires back contact. |
| Feedback | Baseline (B, no output), Tactile (T), Discomfort (D). T and D share an elbow-flexion mapping with separate individual endpoints. The labels describe intended sensations. |
| Direction | Push away from the body or pull toward the body along the same straight path. |
| Length | 25 cm between entry and exit planes, independent of reach. |
| Order | IDs 1–9999. Six feedback permutations repeat across stances. Starting stance alternates every six IDs. IDs 1–12 cover all order combinations. |

The stance anchor is captured at practice onset. All three blocks within a stance share the same world-fixed path. The axis follows horizontal gaze at anchoring, 10 cm below the shoulder. For shoulder-to-cursor reach L, the far end is placed at horizontal depth sqrt((0.95 L)² − 0.10²) − 0.02 m. This reserves space for the pull staging marker. The near end is 25 cm closer. Check both ends, tracking noise, controller visibility and posture in a disconnected rehearsal. Dry Run uses L = 0.65 m if unset and can fall back to an estimated shoulder.

## Geometry and timing

W is the available diameter for the centre of the 1.6 cm ball, computed as tunnel inner diameter minus ball diameter. The ball must fit entirely within the cross-section. [Amini et al., VRST 2025](https://mrezaamini.github.io/papers/vrst25-tunnels.pdf#page=5) compare ball-and-tunnel and ring-and-wire tasks. [Amini et al., CHI 2026](https://mrezaamini.github.io/papers/chi26-steeringTP.pdf#page=5) use 25 and 40 cm ring-and-wire paths. We adopt the clearances and one length. The task, posture and timing protocol differ.

| W | Centre tolerance | Inner diameter | Nominal A/W |
|---|---|---|---|
| 2 cm | 1 cm | 3.6 cm | 12.5 |
| 4 cm | 2 cm | 5.6 cm | 6.25 |
| 8 cm | 4 cm | 9.6 cm | 3.125 |

1. Return within 15 cm horizontally of the head anchor. In manual mode the experimenter releases the path with Space. Hold the cursor within 1.2 cm of a marker 2 cm before the entrance for 0.30 s.
2. After green, the first forward centre crossing inside the entry aperture starts MT. A missed entry returns to staging. Elapsed time excludes acquisition, hold and waiting. In active device blocks the session requests arming at valid entry. Actual command timing depends on tracking and frame updates.
3. The first forward crossing of the exit plane ends MT, even if the ball is outside. Both gate times use linear interpolation between samples. An off-centre exit counts as a completion with an accuracy error. A 30 s timeout has completed = 0 and a blank exit flag. Leaving and re-entering the tube does not reset the clock.
4. Backward movement beyond the entrance or radial deviation above W/2 counts as outside. Each timed sample contributes the clipped duration since the previous sample. Intervals are classified at their right endpoint. STOP during movement restarts the same trial with a new attempt. STOP during post-trial feedback preserves the recorded result.

## Ratings and time budget

After calibration and before first practice, record current arm fatigue once. After each block present five independent 0–10 numerical ratings, one per page. Ask participants to consider only the paths in that block, excluding calibration and reference checks. If nothing was felt, use zero for sensation, unpleasantness and pain. Worry and fatigue remain independently answerable. These are study-specific ratings. The fatigue item is a single NRS.

| CSV field | Reference period |
|---|---|
| arm_fatigue_now | Current fatigue of the task arm |
| sensation_strength_avg | Mean device sensation during the paths |
| unpleasantness_avg | Mean unpleasantness during the paths |
| pain_peak | Peak pain during the paths |
| movement_worry | Worry that moving the arm might feel uncomfortable |

Allow **45–60 minutes per participant** as a planning estimate. Budget 15–20 min for consent, fitting and individual calibration, 6–10 min for instructions, stance changes, warm-ups and checks, 11–16 min for 80 paths at 8–12 s each including reset, 3–5 min for surveys, five 60 s inter-block rests, and about 3 min for debriefing. The last survey ends the session. Longer rests and interruptions add time. Verify with a pilot.

## Data and planned contrasts

Quest and console keep four study CSVs. Use participant, stance, block, practice, zero-based trial and attempt to align records within a session. The panel shows one-based trial numbers.

- **trials** records the final attempt, gate times, completion, exit accuracy, geometry, MT, outside fraction, flexion and head/shoulder displacement relative to the stance anchor. Backward head motion alone cannot identify a step. Dose integrates commanded units over time, with no direct measurement of electrical charge.
- **frames** includes staging and paused samples. Use timed_dt_s > 0 for timed intervals, including the final crossing frame that transitions to Feedback. Raw poses are sampled per frame. Deviation and progress are clipped at the terminal plane or deadline. Physical near-to-far progress equals progress on pushes and 1 − progress on pulls. Inspect tracking flags and shoulder validity before interpreting motion.
- **questionnaire** has a block 0 fatigue row with four blank responses and six full rows. **events** includes anchors, phase transitions, missed entries and interrupted attempts.

Run `python3 Study/baseline.py Study/Mac/Sessions/*_trials.csv` from the repository root. It creates per-cell baseline comparisons, descriptive block steering fits, and matched contrasts for each participant, width and direction. Separate DRY rehearsals from measured sessions. The primary time contrast is **(D − T)Wall − (D − T)Free**. Positive values mean a larger D versus T time cost at the wall. Keep missing cells blank. Report completion on all formal trials, and MT, outside fraction and exit accuracy on completions. Check the impact of timeouts and interrupted attempts. Inspect perceived strength and unpleasantness before interpreting D versus T. A single length supports comparing precision levels, with no claim of a general steering-law fit or effective throughput.

Run `python3 -m unittest discover -s Study` for the synthetic log test. In Unity use **eTactileKit → Quest 3 → Check steering protocol**. Batch APK builds run the same checks.

## Requirements

- Meta Quest 3 with developer mode and USB debugging
- Unity 6000.0.46f1 with Android Build Support (only to rebuild the app)
- Rehearsals use no board. Device sessions require a separately validated eTactileKit setup.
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
| Space | Release the next path in manual mode |
| A | Toggle manual or automatic path start |
| R | Resume after a stop |
| 1 / 2 / 3 | Straight arm, maximum flexion, reach |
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
- Use separate calibration for each participant. The console rejects ID 0 and never restores pilot values.

## Layout

```
Study/
  Mac/              console (console.py, index.html), build and install scripts, board status
  board_test.py     bench tool for the board
  baseline.py       per-person baseline comparison of trials CSVs
  Introduction.md   draft Introduction for the paper
5_APIs/2_Unity_API/Assets/2_Scripts/2_ElbowPrototype/
  SteeringProtocol.cs   trial generator, geometry and gate timing
  ElbowStudySession.cs   study flow, blocks, paths, logging
  MacStudyPanel.cs       headset panel and console commands
  QuestStudyLink.cs      signed TCP link to the console
  VrQuestionnaire.cs     in-headset questionnaire
  ElbowHumanoidAvatar.cs arm and controller display
```

## Reference

Accot, J. and Zhai, S. (1997). Beyond Fitts' law: models for trajectory-based HCI tasks. CHI '97, 295-302.
