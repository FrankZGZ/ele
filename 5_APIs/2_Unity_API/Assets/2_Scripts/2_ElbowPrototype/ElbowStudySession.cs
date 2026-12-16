using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

/// <summary>
/// Two stances, three feedback conditions, two widths and push/pull paths.
/// Both active conditions end with suppressed-output probe trials.
/// The experimenter drives it from the PC panel (Quest Link / Editor Play mode). The participant sees
/// only instructions, the tube and the cursor; nothing shows when or why stimulation happens.
/// </summary>
[DefaultExecutionOrder(200)] // after QuestProElbowPrototype (100) has read the body this frame
public partial class ElbowStudySession : MonoBehaviour
{
    public enum Condition { Baseline, Tactile, Painful }
    public enum Stance { Wall, Free }
    public enum Phase { Idle, Calibration, StanceIntro, Practice, Announce, WarmUp, DriftCheck, Task, Questionnaire, Rest, StanceBreak, Done }
    private enum TrialState { Home, Ready, Go, Running, Feedback }

    [Header("References")]
    public QuestProElbowPrototype proto;
    public OVRCameraRig rig;
    [Tooltip("Transparent, double-sided material for the tube (the setup menu creates one). Empty = made at runtime.")]
    public Material tubeMaterial;

    [Header("Participant")]
    [Min(1)] public int participantNumber = 1;
    public QuestProElbowPrototype.TrackedArm stimulatedArm = QuestProElbowPrototype.TrackedArm.Right;
    [Tooltip("Clear current levels, elbow zero and ROM when Play starts, so nothing carries over from the last participant.")]
    public bool clearCalibrationAtStart = true;

    [Header("Stimulation zones (flexion deg, 0 = straight)")]
    public float sharedOnset = 45, sharedPlateau = 60;
    [Tooltip("Rehearse without kit output. Read once on entering Play.")]
    public bool dryRun = true;
    private bool preview;

    [Header("Steering task")]
    public float[] widths = { 0.03f, 0.045f, 0.06f, 0.09f };
    [Min(1)] public int repsPerCell = 1;          // 4 widths x 2 directions x 1 = 8 paths per block
    [Min(0)] public int probeTrials = 2;          // extra unannounced no-stimulation paths (Tactile, Painful)
    [Min(0)] public int practiceTrials = 4;
    [Tooltip("Path depth range as fractions of arm length L, measured forward from the shoulder.")]
    [Range(0.2f, 1.2f)] public float nearDepth = 0.5f, farDepth = 0.95f;
    [Tooltip("Side-to-side swing of the S-curve (m).")]
    public float lateralAmplitude = 0.08f;
    public float cycles = 1.5f;
    [Tooltip("Path height below the shoulder (m).")]
    public float heightBelowShoulder = 0.10f;
    [Tooltip("Cursor offset from the controller anchor, in the controller's local space (m).")]
    public Vector3 cursorOffset = new Vector3(0f, 0f, 0.05f);
    [Tooltip("Before each path the head must be within this distance of the block's start spot (m, horizontal).")]
    public float homeRadius = 0.15f;
    public float startHoldSeconds = 0.3f;
    public float trialTimeoutSeconds = 30f;
    public string taskInstruction = "Move the white ball through the tube, from the start ball to the blue ball,\n" +
                                    "as quickly and as accurately as you can.";

    [Header("Block timing")]
    public int warmUpReps = 4;
    public float restSeconds = 60f;
    public float referencePulseSeconds = 1f;

    [Header("Calibration results (set during the session)")]
    [Tooltip("Arm length L (m): shoulder to cursor with the arm held straight forward.")]
    public float armLength = 0f;

    [Header("Questionnaire")]
    public VrQuestionnaire questionnaire = new VrQuestionnaire();

    // Six permutations balance position and first-order carryover within each stance.
    private static readonly Condition[][] Williams =
    {
        new[] { Condition.Baseline, Condition.Tactile, Condition.Painful },
        new[] { Condition.Baseline, Condition.Painful, Condition.Tactile },
        new[] { Condition.Tactile, Condition.Baseline, Condition.Painful },
        new[] { Condition.Tactile, Condition.Painful, Condition.Baseline },
        new[] { Condition.Painful, Condition.Baseline, Condition.Tactile },
        new[] { Condition.Painful, Condition.Tactile, Condition.Baseline },
    };

    public Phase CurrentPhase { get; private set; } = Phase.Idle;
    public string ParticipantId => "P" + participantNumber.ToString("00");
    public int WilliamsRow => Mathf.Max(0, participantNumber - 1) % Williams.Length;
    public bool WallFirst => ((participantNumber - 1) / Williams.Length) % 2 == 0;

    private Condition[] order;
    private Stance[] stanceOrder;
    private int stanceIdx, condIdx, blockNumber;
    private Stance CurStance => stanceOrder[stanceIdx];
    private Condition CurCondition => order[condIdx];

    private struct Trial { public float width; public bool push; public bool probe; public bool practice; }
    private readonly List<Trial> trials = new List<Trial>();
    private int trialIdx;
    private TrialState trialState;
    private float stateTime, holdTime;
    private int trialSegment;
    private bool inTunnel;
    private bool paused;
    private bool manualStart = true;   // the experimenter releases each path with Space
    private bool goRequested;
    private float phaseStart, restUntil;
    private string panelMessage = "";

    // Block anchor (world-fixed for the whole block)
    private Vector3 anchorHead, anchorShoulder, anchorFwd, anchorRight;

    // Per-trial metrics
    private float mt, devSum, devMax, timeOutside, nearDevSum, nearTime, farDevSum, farTime;
    private float flexSum, flexMax, flexMin, timeInZone, dose, headTravel, maxStepBack, maxForward, maxShoulderRise, runTime;
    private int crossings, zoneEntries, maxTarget;
    private bool prevInZone;
    private Vector3 prevHead;

    // Visuals
    private SteeringTrack track;
    private Transform cursor, homeMarker;
    private Renderer cursorRenderer, homeRenderer;
    private Canvas panelCanvas;
    private Text panelText;

    // Logs
    private StreamWriter framesLog, trialsLog, questLog, eventsLog;
    private float nextFlush;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    //--------------------------------------------------------------------------------------//
    // Setup
    //--------------------------------------------------------------------------------------//
    private void Awake()
    {
        if (proto == null) proto = FindFirstObjectByType<QuestProElbowPrototype>();
        if (rig == null && proto != null) rig = proto.rig;
        if (proto == null || proto.manager == null || rig == null) { Debug.LogError("[Study] Needs QuestProElbowPrototype and OVRCameraRig.", this); enabled = false; return; }
        // Runs before the prototype's Start, so its own log already carries the right id and arm.
        proto.participantId = ParticipantId;
        proto.arm = stimulatedArm;
        proto.studyMode = true;
        preview = dryRun;
        proto.OutputLocked = preview;
        if (preview) proto.manager.enabled = false;
        proto.allElectrodes = true; // one pad alone was not perceptible at the elbow
        proto.stimMode = QuestProElbowPrototype.StimMode.Off;
        proto.showPcPanel = false;
        if (preview || clearCalibrationAtStart || Application.platform==RuntimePlatform.Android)
        {
            proto.tactileLow = proto.cueIntensity = proto.minIntensity = proto.maxIntensity = 0;
            proto.zeroOffsetDeg = 0;
            proto.romMaxDeg = 0;
            armLength = 0;
        }
        order = Williams[WilliamsRow];
        stanceOrder = WallFirst ? new[] { Stance.Wall, Stance.Free } : new[] { Stance.Free, Stance.Wall };
    }

    private void Start()
    {
        proto.StopPressed += OnStopPressed;
        var go = new GameObject("Steering track");
        track = go.AddComponent<SteeringTrack>();
        track.Init(tubeMaterial != null ? tubeMaterial : MakeMaterial(new Color(0.55f, 0.8f, 1f, 0.28f), true),
                   MakeMaterial(Color.white, false));
        cursor = MakePrimitive(PrimitiveType.Sphere, "Cursor", Vector3.one * 0.016f, Color.white, out cursorRenderer);
        homeMarker = MakePrimitive(PrimitiveType.Cylinder, "Start spot", new Vector3(homeRadius * 2f, 0.003f, homeRadius * 2f),
                                   new Color(0.2f, 0.9f, 0.4f), out homeRenderer);
        cursor.gameObject.SetActive(false);
        homeMarker.gameObject.SetActive(false);
        CreatePanel();
#if UNITY_ANDROID && !UNITY_EDITOR
        StartMacPanel();
#else
        OpenLogs();
        LogEvent($"session ready participant={ParticipantId} williams_row={WilliamsRow} order={string.Join(">", order)} " +
                 $"stances={string.Join(">", stanceOrder)} arm={stimulatedArm} fidelity=\"{proto.FidelityRequestResult}\"");
#endif
        SetPhase(Phase.Idle);
    }

    private void OnDestroy()
    {
        if (proto != null) { proto.Disarm(); proto.StopPressed -= OnStopPressed; }
        link?.Dispose();
        CloseLogs();
    }

    private void OnApplicationQuit() => CloseLogs();

    //--------------------------------------------------------------------------------------//
    // Main loop
    //--------------------------------------------------------------------------------------//
    private void LateUpdate()
    {
        if (proto == null) return;
        Vector3 head = rig.centerEyeAnchor.position;
        Transform hand = stimulatedArm == QuestProElbowPrototype.TrackedArm.Right ? rig.rightHandAnchor : rig.leftHandAnchor;
        Vector3 cursorPos = hand.TransformPoint(cursorOffset);
        bool cursorShown = CurrentPhase == Phase.Practice || CurrentPhase == Phase.Task || CurrentPhase == Phase.Calibration;
        cursor.gameObject.SetActive(cursorShown);
        cursor.position = cursorPos;
        UpdateMac(cursorPos,head);

        float dev = float.NaN, progress = float.NaN;
        Phase framePhase = CurrentPhase; // so the Return that submits the questionnaire does not also skip the rest
        if (!paused)
        {
            switch (CurrentPhase)
            {
                case Phase.Practice:
                case Phase.Task:
                    if (CurrentPhase == Phase.Task && !CheckOutput()) break;
                    StepTrial(head, cursorPos, out dev, out progress);
                    break;
                case Phase.Questionnaire:
                    questionnaire.Tick(rig.centerEyeAnchor, rig.leftHandAnchor, rig.rightHandAnchor, stimulatedArm == QuestProElbowPrototype.TrackedArm.Right);
                    if (questionnaire.Done) { WriteQuestionnaire(); SetPhase(Phase.Rest); }
                    break;
                case Phase.Rest:
                    if (Time.unscaledTime >= restUntil) AdvanceAfterRest();
                    break;
            }
        }
#if UNITY_EDITOR || UNITY_STANDALONE
        if (Input.GetKeyDown(KeyCode.Return) && framePhase != Phase.Questionnaire && CurrentPhase == framePhase)
        { if (paused) Resume(); else Continue(); }
        if (!preview && !paused && Input.GetKeyDown(KeyCode.F)) ReferencePulse();
        if (Input.GetKeyDown(KeyCode.L)) SetArmLength(cursorPos);
#endif
        questionnaire.SetVisible(CurrentPhase == Phase.Questionnaire && !paused);
        UpdatePanel(head);
        WriteFrame(head, cursorPos, dev, progress);
    }

    private bool CheckOutput()
    {
        if (preview || CurCondition == Condition.Baseline || proto.SuppressOutput ||
            trialState == TrialState.Home || trialState == TrialState.Feedback) return true;
        if (trialState == TrialState.Ready && !proto.Armed) proto.Arm();
        if (proto.Armed && proto.TrackingValid && proto.manager.IsConnected) return true;
        proto.Disarm();
        OnStopPressed();
        panelMessage = "Output unavailable. Check tracking and connection before Resume.";
        return false;
    }

    private void OnDisable()
    {
        link?.Dispose();
        if (proto == null) return;
        proto.StopCalibration();
        proto.EndReferencePulse();
        proto.Disarm();
        paused = true;
    }

    private void OnStopPressed()
    {
        if (CurrentPhase == Phase.Idle || CurrentPhase == Phase.Done) return;
        paused = true;
        track.Show(false);
        LogEvent($"STOP pressed in phase {CurrentPhase} (trial {trialIdx}); session paused");
    }

    private void Resume()
    {
        if (!paused) return;
        paused = false;
        LogEvent("resumed");
        if (CurrentPhase == Phase.Practice || CurrentPhase == Phase.Task)
        {
            LogEvent($"trial {trialIdx} restarted after stop");
            BeginTrial(); // the interrupted path is run again from the start spot
        }
    }

    //--------------------------------------------------------------------------------------//
    // Phases
    //--------------------------------------------------------------------------------------//
    private void SetPhase(Phase p)
    {
        CurrentPhase = p;
        phaseStart = Time.unscaledTime;
        panelMessage = "";
        track.Show(false);
        homeMarker.gameObject.SetActive(false);
        if (p != Phase.Task) { proto.Disarm(); proto.SuppressOutput = false; }
        switch (p)
        {
            case Phase.Calibration:
                proto.Configure(QuestProElbowPrototype.StimMode.Off, sharedOnset, sharedPlateau);
                break;
            case Phase.Practice:
                proto.Configure(QuestProElbowPrototype.StimMode.Off, sharedOnset, sharedPlateau);
                StartTrials(true);
                break;
            case Phase.Announce:
                blockNumber++;
                ConfigureCondition(CurCondition);
                break;
            case Phase.Task:
                StartTrials(false);
                break;
            case Phase.Questionnaire:
                questionnaire.Begin();
                break;
            case Phase.Rest:
                restUntil = Time.unscaledTime + restSeconds;
                break;
        }
        LogEvent($"phase {p}" + (p == Phase.Announce || p == Phase.Task || p == Phase.Questionnaire
            ? $" stance={CurStance} condition={CurCondition} block={blockNumber}" : p == Phase.StanceIntro || p == Phase.Practice ? $" stance={CurStance}" : ""));
        if (p==Phase.Done) FlushAll();
    }

    private void ConfigureCondition(Condition c)
    {
        switch (c)
        {
            case Condition.Baseline: proto.Configure(QuestProElbowPrototype.StimMode.Off, sharedOnset, sharedPlateau); break;
            case Condition.Tactile:  proto.Configure(QuestProElbowPrototype.StimMode.Cue, sharedOnset, sharedPlateau); break;
            case Condition.Painful:   proto.Configure(QuestProElbowPrototype.StimMode.Graded, sharedOnset, sharedPlateau); break;
        }
    }

    /// <summary>Experimenter's "Continue" for phases that wait on them.</summary>
    public void Continue()
    {
        if (link!=null && !link.Connected) { panelMessage="Mac disconnected"; return; }
        if (paused) { panelMessage = "Paused after STOP: press Resume first."; return; }
        switch (CurrentPhase)
        {
            case Phase.Idle: SetPhase(Phase.Calibration); break;
            case Phase.Calibration:
                string missing = MissingCalibration();
                if (missing.Length > 0) { panelMessage = "Calibration incomplete: " + missing; return; }
                LogEvent($"calibration done zero={proto.zeroOffsetDeg:F2} rom={proto.romMaxDeg:F1} L={armLength:F3} " +
                         $"tLow={proto.tactileLow} tHigh={proto.cueIntensity} min={proto.minIntensity} max={proto.maxIntensity}");
                stanceIdx = 0;
                SetPhase(Phase.StanceIntro);
                break;
            case Phase.StanceIntro: SetPhase(practiceTrials > 0 ? Phase.Practice : Phase.Announce); break;
            case Phase.Announce: SetPhase(Phase.WarmUp); break;
            case Phase.WarmUp: SetPhase(preview || CurCondition == Condition.Baseline ? Phase.Task : Phase.DriftCheck); break;
            case Phase.DriftCheck:
                if (proto.ReferencePulseActive || !proto.LevelsValid(proto.stimMode) || proto.cueIntensity >= proto.minIntensity)
                { panelMessage = "Check calibration or wait for pulse to finish."; return; }
                SetPhase(Phase.Task); break;
            case Phase.Rest: AdvanceAfterRest(); break;
            case Phase.StanceBreak: stanceIdx = 1; condIdx = 0; SetPhase(Phase.StanceIntro); break;
            default: panelMessage = $"Nothing to continue in {CurrentPhase}."; break;
        }
    }

    private void AdvanceAfterRest()
    {
        if (condIdx < order.Length - 1) { condIdx++; SetPhase(Phase.Announce); }
        else if (stanceIdx == 0) SetPhase(Phase.StanceBreak);
        else SetPhase(Phase.Done);
    }

    private string MissingCalibration()
    {
        var m = new List<string>();
        if (widths == null || widths.Length < 2 || Array.Exists(widths, w => !(w > 0)) || repsPerCell < 1) m.Add("check widths and repetitions");
        if (sharedOnset < 0 || sharedPlateau < sharedOnset + 1) m.Add("invalid angle range");
        if (preview)
        {
            if (armLength <= 0.2f) armLength = 0.65f;
            return string.Join(", ", m);
        }
        if (!proto.ZeroSet) m.Add("elbow zero");
        if (!proto.RomSet) m.Add("ROM max");
        else if (participantNumber != 0 && proto.romMaxDeg <= 110f) m.Add($"ROM {proto.romMaxDeg:F0} deg is not above 110 (screening)");
        if (armLength <= 0.2f) m.Add("arm length L");
        if (!proto.LevelsValid(QuestProElbowPrototype.StimMode.Cue)) m.Add("T low / T high");
        if (!proto.LevelsValid(QuestProElbowPrototype.StimMode.Graded)) m.Add("I_min / I_max");
        if (proto.cueIntensity >= proto.minIntensity) m.Add("T high must be below P low");
        if (proto.Calibrating) m.Add("end current calibration first");
        return string.Join(", ", m);
    }

    //--------------------------------------------------------------------------------------//
    // Calibration helpers
    //--------------------------------------------------------------------------------------//
    private void SetArmLength(Vector3 cursorPos)
    {
        if (CurrentPhase != Phase.Calibration) return;
        if (!proto.ShoulderValid) { panelMessage = "Arm length not set: shoulder not tracked."; return; }
        armLength = Vector3.Distance(proto.ShoulderPosition, cursorPos);
        LogEvent($"set arm length L={armLength:F3} m");
    }

    private void SetZero() { if (proto.SetZeroFromCurrent()) LogEvent($"set zero offset={proto.zeroOffsetDeg:F2}"); }
    private void SetRom() { if (proto.SetRomMaxFromCurrent()) LogEvent($"set ROM max={proto.romMaxDeg:F1}"); }

    private int DriftLevel() => CurCondition == Condition.Tactile ? proto.cueIntensity
                              : CurCondition == Condition.Baseline ? 0 : proto.maxIntensity;

    public void ReferencePulse()
    {
        if (preview || paused || proto.ReferencePulseActive || CurrentPhase != Phase.DriftCheck) { panelMessage = "Reference pulse only in the drift check."; return; }
        int level = DriftLevel();
        if (!proto.StartReferencePulse(level, referencePulseSeconds)) { panelMessage = "Reference pulse refused (kit offline?)."; return; }
        LogEvent($"drift check pulse condition={CurCondition} level={level}");
    }

    private void LogDriftRating(int nrs) => LogEvent($"drift check NRS={nrs} condition={CurCondition} level={DriftLevel()}");

    //--------------------------------------------------------------------------------------//
    // Steering trials
    //--------------------------------------------------------------------------------------//
    private void StartTrials(bool practice)
    {
        try { BuildTrials(practice); AnchorTrials(); }
        catch (Exception e)
        {
            Debug.LogError("[Study] Could not start the paths: " + e);
            LogEvent("ERROR starting paths: " + e.Message);
            panelMessage = "Could not start the paths: " + e.Message;
            paused = true;
        }
    }

    private void BuildTrials(bool practice)
    {
        var rng = new System.Random(participantNumber * 1000 + (practice ? 900 + stanceIdx : blockNumber));
        trials.Clear();
        var cells = new List<Trial>();
        foreach (float w in widths)
            foreach (bool push in new[] { true, false })
                cells.Add(new Trial { width = w, push = push, practice = practice });
        if (practice)
        {
            for (int i = 0; i < practiceTrials; i++) trials.Add(cells[(i * 3) % cells.Count]); // spread over the widths
            Shuffle(trials, rng);
        }
        else
        {
            for (int r = 0; r < repsPerCell; r++) trials.AddRange(cells);
            Shuffle(trials, rng);
            if (CurCondition == Condition.Tactile || CurCondition == Condition.Painful)
            {
                int half = trials.Count / 2;
                for (int i = 0; i < probeTrials; i++)
                {
                    int offset = Mathf.Max(0, participantNumber - 1) + stanceIdx; // participant 0 (pilot) behaves like 1
                    int widthIndex = (i + offset) % widths.Length;
                    if (widthIndex < 0) widthIndex += widths.Length;
                    var t = cells[2 * widthIndex + ((i + offset / 2) % 2)];
                    t.probe = true;
                    // Insert probes randomly in the second half (after initial exposure) to avoid fixed-end fatigue/order confounds.
                    int insertAt = rng.Next(half, trials.Count + 1);
                    trials.Insert(insertAt, t);
                }
            }
        }
    }

    private void AnchorTrials()
    {
        // Anchor the block at the participant's current position: the path stays world-fixed for the whole
        // block, so stepping back during a path moves the participant away from it.
        anchorHead = rig.centerEyeAnchor.position;
        Vector3 f = rig.centerEyeAnchor.forward; f.y = 0;
        anchorFwd = f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.forward;
        anchorRight = Vector3.Cross(Vector3.up, anchorFwd);
        float side = stimulatedArm == QuestProElbowPrototype.TrackedArm.Right ? 1f : -1f;
        anchorShoulder = proto.ShoulderValid ? proto.ShoulderPosition
                       : anchorHead + Vector3.down * 0.25f + anchorRight * (0.18f * side);
        LogEvent($"block anchor head={V(anchorHead)} shoulder={V(anchorShoulder)} fwd={V(anchorFwd)} shoulder_tracked={proto.ShoulderValid}");
        // With an eye-level tracking origin the head sits near y = 0 (not 1.6 m above it), so the floor is below it.
        float originY = rig.trackingSpace.position.y;
        float floorY = anchorHead.y - originY < 0.9f ? anchorHead.y - 1.6f : originY;
        homeMarker.position = new Vector3(anchorHead.x, floorY + 0.002f, anchorHead.z);
        LogEvent($"floor y={floorY:F2} (head y={anchorHead.y:F2}, origin y={originY:F2})");
        trialIdx = 0;
        BeginTrial();
    }

    private static void Shuffle<T>(List<T> list, System.Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
    }

    private Vector3[] MakePath(float L, bool push)
    {
        const int n = 120;
        var pts = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float s = i / (float)(n - 1);
            float depth = Mathf.Lerp(nearDepth, farDepth, s) * L;
            float lateral = lateralAmplitude * Mathf.Sin(2f * Mathf.PI * cycles * s);
            pts[i] = anchorShoulder + anchorFwd * depth + anchorRight * lateral + Vector3.down * heightBelowShoulder;
        }
        if (!push) Array.Reverse(pts); // same geometry, run from far to near
        return pts;
    }

    private void BeginTrial()
    {
        if (trialIdx >= trials.Count)
        {
            proto.SuppressOutput = false;
            track.Show(false);
            homeMarker.gameObject.SetActive(false);
            if (CurrentPhase == Phase.Practice) SetPhase(Phase.Announce);
            else SetPhase(Phase.Questionnaire);
            return;
        }
        Trial t = trials[trialIdx];
        if (t.probe) proto.Disarm();
        proto.SuppressOutput = t.probe;
        track.Build(MakePath(armLength > 0.2f ? armLength : 0.65f, t.push), t.width);
        pathLength = track.Length;
        trialState = TrialState.Home;
        goRequested = false;
        stateTime = Time.unscaledTime;
        holdTime = 0;
        trialSegment = 0;
        ResetMetrics();
        LogEvent($"trial {trialIdx} begin width={t.width:F3} dir={(t.push ? "push" : "pull")} probe={t.probe} practice={t.practice}");
    }

    private float pathLength;
    private float validTrackingTime;
    private void ResetMetrics()
    {
        mt = devSum = devMax = timeOutside = nearDevSum = nearTime = farDevSum = farTime = 0;
        validTrackingTime = 0;
        flexSum = timeInZone = dose = headTravel = maxStepBack = maxForward = maxShoulderRise = runTime = 0;
        flexMax = float.NegativeInfinity; flexMin = float.PositiveInfinity;
        crossings = zoneEntries = maxTarget = 0;
        prevInZone = false; inTunnel = true;
        prevHead = rig.centerEyeAnchor.position;
    }

    private void StepTrial(Vector3 head, Vector3 cursorPos, out float dev, out float progress)
    {
        dev = float.NaN; progress = float.NaN;
        if (trials.Count == 0 || trialIdx >= trials.Count) return;
        Trial t = trials[trialIdx];
        float dt = Time.unscaledDeltaTime;
        Vector3 rel = head - anchorHead;
        float horiz = new Vector2(rel.x, rel.z).magnitude;

        switch (trialState)
        {
            case TrialState.Home:
                homeMarker.gameObject.SetActive(true);
                track.Show(false);
                if (goRequested) { goRequested = false; trialState = TrialState.Ready; holdTime = 0; LogEvent($"trial {trialIdx} released by experimenter"); }
                else if (!manualStart && horiz <= homeRadius) { trialState = TrialState.Ready; holdTime = 0; }
                break;
            case TrialState.Ready:
            case TrialState.Go:
                homeMarker.gameObject.SetActive(true);
                track.Show(true);
                bool inStart = Vector3.Distance(cursorPos, track.StartPoint) <= track.BallRadius;
                if (trialState == TrialState.Ready)
                {
                    holdTime = inStart ? holdTime + dt : 0;
                    track.SetBallColors(inStart ? new Color(1f, 0.85f, 0.2f) : Color.white, new Color(0.3f, 0.5f, 1f));
                    if (holdTime >= startHoldSeconds) { trialState = TrialState.Go; LogEvent($"trial {trialIdx} go"); }
                }
                else
                {
                    track.SetBallColors(new Color(0.2f, 0.9f, 0.3f), new Color(0.3f, 0.5f, 1f));
                    if (!inStart) { trialState = TrialState.Running; stateTime = Time.unscaledTime; prevHead = head; }
                }
                break;
            case TrialState.Running:
                homeMarker.gameObject.SetActive(false);
                runTime += dt;
                dev = track.Project(cursorPos, trialSegment, 2, 12, out int seg, out progress);
                trialSegment = Mathf.Max(trialSegment, seg); // progress only moves forward
                bool nowIn = dev <= t.width * 0.5f;
                if (inTunnel && !nowIn) crossings++;
                inTunnel = nowIn;
                if (!nowIn) timeOutside += dt;
                devSum += dev * dt;
                devMax = Mathf.Max(devMax, dev);
                float depthFrac = t.push ? progress : 1f - progress;
                if (depthFrac < 0.5f) { nearDevSum += dev * dt; nearTime += dt; } else { farDevSum += dev * dt; farTime += dt; }
                if (proto.TrackingValid)
                {
                    validTrackingTime += dt;
                    flexSum += proto.Flexion * dt;
                    flexMax = Mathf.Max(flexMax, proto.Flexion);
                    flexMin = Mathf.Min(flexMin, proto.Flexion);
                }
                if (proto.InZone) { timeInZone += dt; if (!prevInZone) zoneEntries++; }
                prevInZone = proto.InZone;
                maxTarget = Mathf.Max(maxTarget, proto.TargetIntensity);
                dose += proto.OutputIntensity * dt;
                Vector3 step = head - prevHead; step.y = 0;
                headTravel += step.magnitude;
                prevHead = head;
                float fwd = Vector3.Dot(rel, anchorFwd);
                maxStepBack = Mathf.Max(maxStepBack, -fwd);
                maxForward = Mathf.Max(maxForward, fwd);
                if (proto.ShoulderValid) maxShoulderRise = Mathf.Max(maxShoulderRise, proto.ShoulderPosition.y - anchorShoulder.y);
                cursorRenderer.enabled = true;
                SteeringTrack.SetColor(cursorRenderer, nowIn ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.3f, 0.3f));
                bool atEnd = trialSegment >= track.SegmentCount - 2 && Vector3.Distance(cursorPos, track.EndPoint) <= track.BallRadius;
                bool timeout = runTime >= trialTimeoutSeconds;
                if (atEnd || timeout) FinishTrial(t, !timeout);
                break;
            case TrialState.Feedback:
                if (Time.unscaledTime - stateTime >= 0.6f) { trialIdx++; BeginTrial(); }
                break;
        }
        if (trialState != TrialState.Running) SteeringTrack.SetColor(cursorRenderer, Color.white);
    }

    private void FinishTrial(Trial t, bool completed)
    {
        proto.Disarm();
        mt = runTime;
        WriteTrial(t, completed);
        trialState = TrialState.Feedback;
        stateTime = Time.unscaledTime;
        track.Show(false);
    }

    //--------------------------------------------------------------------------------------//
    // Participant panel (head-locked text only)
    //--------------------------------------------------------------------------------------//
    private void CreatePanel()
    {
        var canvasGo = new GameObject("Participant instructions", typeof(RectTransform), typeof(Canvas));
        canvasGo.transform.SetParent(rig.centerEyeAnchor, false);
        panelCanvas = canvasGo.GetComponent<Canvas>();
        panelCanvas.renderMode = RenderMode.WorldSpace;
        panelCanvas.sortingOrder = 90;
        var rt = (RectTransform)canvasGo.transform;
        rt.sizeDelta = new Vector2(1000, 520);
        rt.localPosition = new Vector3(0f, 0.12f, 1.4f);
        rt.localScale = Vector3.one * 0.0011f;
        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasGo.transform, false);
        Fill((RectTransform)bg.transform, 0);
        bg.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(canvasGo.transform, false);
        Fill((RectTransform)textGo.transform, 24);
        panelText = textGo.GetComponent<Text>();
        panelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        panelText.fontSize = 30;
        panelText.color = Color.white;
        panelText.alignment = TextAnchor.MiddleCenter;
        panelText.horizontalOverflow = HorizontalWrapMode.Wrap;
        panelText.verticalOverflow = VerticalWrapMode.Overflow;
    }

    private static void Fill(RectTransform r, float pad)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(pad, pad); r.offsetMax = new Vector2(-pad, -pad);
    }

    private string StanceText(Stance s) => s == Stance.Wall
        ? "Keep your back against the wall for this part."
        : "In this part you can move your body and step however you like.";

    private string TrialHint(Vector3 head)
    {
        if (trials.Count == 0 || trialIdx >= trials.Count) return "";
        string count = (CurrentPhase == Phase.Practice ? "Practice " : "") + $"{trialIdx + 1} / {trials.Count}";
        switch (trialState)
        {
            case TrialState.Home:
            {
                if (manualStart) return $"{count}\nGet ready.\nThe experimenter will start this path.";
                Vector3 rel = head - anchorHead;
                float ahead = Vector3.Dot(rel, anchorFwd), side = Vector3.Dot(rel, anchorRight);
                var move = new List<string>();
                if (Mathf.Abs(ahead) > 0.04f) move.Add($"{Mathf.Abs(ahead) * 100f:F0} cm {(ahead > 0 ? "back" : "forward")}");
                if (Mathf.Abs(side) > 0.04f) move.Add($"{Mathf.Abs(side) * 100f:F0} cm {(side > 0 ? "left" : "right")}");
                return $"{count}\nReturn to the green circle on the floor.\n" + (move.Count > 0 ? "Move " + string.Join(", ", move) : "");
            }
            case TrialState.Ready: return $"{count}\nHold the white ball on the start ball.";
            case TrialState.Go: return "Go!  Move through the tube to the blue ball.";
            default: return "";
        }
    }

    private string CalibrationText()
    {
        if (preview) return "Calibration.\nPlease follow the experimenter's instructions.";
        string Mark(bool done) => done ? "done" : "--";
        string body = $"1 Arm straight: {Mark(proto.ZeroSet)}\n2 Bend fully: {Mark(proto.RomSet)}\n3 Arm forward: {Mark(armLength > 0.2f)}";
        string kit = !proto.manager.IsConnected ? "Stimulator NOT connected"
                   : proto.Calibrating ? $"STIMULATION ON   level {proto.CalibrationIntensity}" : "Stimulator connected, no current";
        return $"Calibration      elbow {proto.Flexion:F0} deg\n\n{body}\n\n{kit}\n" +
               $"T {proto.tactileLow} / {proto.cueIntensity}    P {proto.minIntensity} / {proto.maxIntensity}";
    }

    private void UpdatePanel(Vector3 head)
    {
        string text;
        if (paused && link!=null && !link.Connected) text = "Paused.\n"+PairingText();
        else if (paused) text = "Paused.\nThe experimenter will check in with you.";
        else switch (CurrentPhase)
        {
            case Phase.Idle: text = link!=null || linkError!=null ? PairingText() : "Welcome. Please wait for the experimenter."; break;
            case Phase.Calibration: text = CalibrationText(); break;
            case Phase.StanceIntro: text = StanceText(CurStance) + "\n\n" + taskInstruction +
                "\n\nFor each path:\n1  Stand on the green circle on the floor.\n2  Hold the white ball on the start ball until it turns green.\n3  Move through the tube to the blue ball." +
                (practiceTrials > 0 ? "\n\nFirst, some practice." : ""); break;
            case Phase.Announce:
                text = (preview || CurCondition == Condition.Baseline
                        ? "There will be no stimulation in this part."
                        : "In this part you may feel stimulation at your elbow.") + "\n\n" + StanceText(CurStance);
                break;
            case Phase.WarmUp: text = $"Slowly straighten and fully bend your arm {warmUpReps} times,\nthen wait."; break;
            case Phase.DriftCheck: text = "Hold your elbow at about 90 degrees and keep still.\nTell the experimenter how strong it feels, from 0 to 10."; break;
            case Phase.Practice:
            case Phase.Task:
                text = TrialHint(head);
                break;
            case Phase.Questionnaire: text = ""; break;
            case Phase.Rest: text = $"Rest your arm.\nThe next part starts in {Mathf.CeilToInt(Mathf.Max(0, restUntil - Time.unscaledTime))} s."; break;
            case Phase.StanceBreak: text = "Break.\nThe experimenter will help you take off the headset."; break;
            case Phase.Done: text = "Thank you. The VR part is finished."; break;
            default: text = ""; break;
        }
        panelText.text = text;
        bool hint = CurrentPhase == Phase.Practice || CurrentPhase == Phase.Task;
        var panelRt = (RectTransform)panelCanvas.transform;
        panelRt.sizeDelta = hint ? new Vector2(900, 190) : new Vector2(1000, CurrentPhase == Phase.Questionnaire ? 700 : 520);
        panelRt.localPosition = hint ? new Vector3(0f, 0.30f, 1.4f) : new Vector3(0f, 0.12f, 1.4f);
        panelText.fontSize = CurrentPhase == Phase.Questionnaire ? 20 : 30;
        panelText.alignment = CurrentPhase == Phase.Questionnaire ? TextAnchor.UpperLeft : TextAnchor.MiddleCenter;
        panelCanvas.enabled = text.Length > 0;
    }

    //--------------------------------------------------------------------------------------//
    // Experimenter panel (PC game view over Quest Link)
    //--------------------------------------------------------------------------------------//
#if UNITY_EDITOR || UNITY_STANDALONE
    private GUIStyle box, btn;
    private void OnGUI()
    {
        if (proto == null || proto.manager == null) return;
        if (box == null)
        {
            box = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.UpperLeft, wordWrap = false };
            box.normal.textColor = Color.white;
            btn = new GUIStyle(GUI.skin.button) { fontSize = 15 };
        }
        string block = CurrentPhase >= Phase.StanceIntro && CurrentPhase <= Phase.StanceBreak
            ? $"stance {stanceIdx + 1}/2 {CurStance}   condition {condIdx + 1}/{order.Length} {CurCondition}   block {blockNumber}" : "";
        string trial = CurrentPhase == Phase.Task || CurrentPhase == Phase.Practice
            ? $"trial {Mathf.Min(trialIdx + 1, trials.Count)}/{trials.Count} {trialState}" +
              (trialIdx < trials.Count && trials[trialIdx].probe ? "  PROBE (no output)" : "") : "";
        Color old = GUI.backgroundColor;
        GUI.backgroundColor = paused ? new Color(0.8f, 0.2f, 0.2f) : proto.Armed && proto.InZone && !proto.SuppressOutput ? Color.red : Color.gray;
        GUI.Box(new Rect(10, 10, 760, 230),
            $"{ParticipantId}   {(preview ? "DRY RUN" : "LIVE")} {WilliamsRow + 1} ({string.Join(" > ", order)})   stances {string.Join(" > ", stanceOrder)}\n" +
            $"PHASE: {CurrentPhase}{(paused ? "   *** PAUSED (STOP) ***" : "")}\n{block}\n{trial}\n" +
            $"Kit: {proto.ModeName}   tracking {(proto.TrackingValid ? "ok" : "LOST")}   angle {proto.Flexion:F1}   zone {proto.onsetAngle:F0}->{proto.plateauAngle:F0} {proto.stimMode}\n" +
            $"target {proto.TargetIntensity}  out {proto.OutputIntensity}   T {proto.tactileLow}-{proto.cueIntensity}  P {proto.minIntensity}-{proto.maxIntensity}  cap {proto.hardCap}\n" +
            $"zero {proto.zeroOffsetDeg:F1}  ROM {proto.romMaxDeg:F0}  L {armLength:F3} m   fidelity: {proto.FidelityRequestResult}\n" +
            $"{proto.Status}\n{panelMessage}", box);
        GUI.backgroundColor = old;

        float x = 10, y = 248, w = 104, h = 32;
        if (Button(ref x, y, w, h, paused ? "Resume" : "Continue")) { if (paused) Resume(); else Continue(); }
        if (Button(ref x, y, w, h, "STOP")) proto.RequestStop();
        if (!preview && !paused && Button(ref x, y, w, h, "Reconnect kit")) proto.RequestReconnect();
        if (CurrentPhase == Phase.Calibration)
        {
            x = 10; y += h + 6;
            if (Button(ref x, y, w, h, "Set 0 deg")) SetZero();
            if (Button(ref x, y, w, h, "Set ROM max")) SetRom();
            if (Button(ref x, y, w, h, "Set L (arm fwd)")) SetArmLength(cursor.position);
            if (preview)
            {
                GUI.Label(new Rect(10, y + 40, 760, 50), "DRY RUN: no stimulation. Continue uses L = 0.65 m if unset.", box);
                return;
            }
            if (paused) return;
            if (Button(ref x, y, w, h, proto.Calibrating ? "End currents" : "Calibrate currents")) proto.RequestCalibrationToggle();
            x = 10; y += h + 6;
            GUI.enabled = proto.Calibrating;
            if (Button(ref x, y, w, h, "+" + proto.calibrationStep)) proto.RequestStep(1);
            if (Button(ref x, y, w, h, "-" + proto.calibrationStep)) proto.RequestStep(-1);
            if (Button(ref x, y, w, h, "T low")) proto.RequestSetLevel(3);
            if (Button(ref x, y, w, h, "T high")) proto.RequestSetLevel(0);
            if (Button(ref x, y, w, h, "P low")) proto.RequestSetLevel(1);
            if (Button(ref x, y, w, h, "P high")) proto.RequestSetLevel(2);
            if (Button(ref x, y, w, h, "Drop to 0")) proto.RequestDrop();
            GUI.enabled = true;
            x = 10; y += h + 6;
            GUI.Label(new Rect(x, y, 760, 60),
                "Order: arm straight -> Set 0 deg; bend fully -> Set ROM max; arm straight forward -> Set L;\n" +
                "Use approved calibration: T low < T high < P low < P high. End currents before continuing.", box);
        }
        if (CurrentPhase == Phase.DriftCheck)
        {
            x = 10; y += h + 6;
            if (Button(ref x, y, w, h, "Reference pulse")) ReferencePulse();
            x = 10; y += h + 6;
            GUI.Label(new Rect(x, y, 80, h), "NRS:", box);
            x += 84;
            for (int i = 0; i <= 10; i++) if (Button(ref x, y, 40, h, i.ToString())) LogDriftRating(i);
        }
        if (CurrentPhase == Phase.Rest)
        {
            x = 10; y += h + 6;
            if (Button(ref x, y, w, h, "Skip rest")) AdvanceAfterRest();
        }
    }

    private bool Button(ref float x, float y, float w, float h, string label)
    {
        bool hit = GUI.Button(new Rect(x, y, w, h), label, btn);
        x += w + 4;
        return hit;
    }
#endif

    //--------------------------------------------------------------------------------------//
    // Logs: frames (every frame), trials (one row per path), questionnaire, events
    //--------------------------------------------------------------------------------------//
    private void OpenLogs()
    {
        try
        {
            string folder = Application.isEditor
                ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ElbowLogs"))
                : Path.Combine(Application.persistentDataPath, "ElbowLogs");
            Directory.CreateDirectory(folder);
            string stem = Path.Combine(folder, $"study_{(preview ? "DRY_" : "")}{QuestProElbowPrototype.SafeId(ParticipantId)}_{DateTime.Now:yyyyMMdd_HHmmss_fff}");
            framesLog = Open(stem + "_frames.csv",
                "t_unity_s,phase,stance,condition,block,trial,trial_state,practice,probe,width_m,direction," +
                "head_x,head_y,head_z,head_fwd_m,head_side_m,cursor_x,cursor_y,cursor_z,shoulder_x,shoulder_y,shoulder_z,shoulder_valid," +
                "flexion_deg,tracking_valid,armed,in_zone,target_intensity,output_intensity,deviation_m,progress,paused");
            trialsLog = Open(stem + "_trials.csv",
                "participant,williams_row,stance,stance_order,condition,condition_order,block,trial,practice,probe,width_m,direction," +
                "completed,mt_s,mean_dev_m,max_dev_m,crossings,time_outside_s,near_mean_dev_m,far_mean_dev_m," +
                "mean_flexion_deg,max_flexion_deg,min_flexion_deg,time_in_zone_s,zone_entries,max_target_intensity,dose_intensity_s," +
                "max_step_back_m,max_head_forward_m,head_travel_m,max_shoulder_rise_m,arm_length_m,rom_max_deg,tactile_low,tactile_high,painful_low,painful_high,dry_run," +
                "path_length_m,steering_id");
            questLog = Open(stem + "_questionnaire.csv",
                "participant,stance,condition,block," + string.Join(",", Array.ConvertAll(questionnaire.items, i => i.key)) + ",duration_s");
            eventsLog = Open(stem + "_events.csv", "t_unity_s,event");
            FlushAll();
            if (link!=null) link.LogStem=stem;
        }
        catch (Exception e) { CloseLogs(); Debug.LogError("[Study] Could not open logs: " + e.Message, this); }
    }

    private static StreamWriter Open(string path, string header)
    {
        var w = new StreamWriter(path, false, new UTF8Encoding(false));
        w.WriteLine(header);
        return w;
    }

    private void WriteFrame(Vector3 head, Vector3 cursorPos, float dev, float progress)
    {
        if (framesLog == null || CurrentPhase == Phase.Idle || CurrentPhase == Phase.Done) return;
        bool inTrial = CurrentPhase == Phase.Task || CurrentPhase == Phase.Practice;
        Trial t = inTrial && trialIdx < trials.Count ? trials[trialIdx] : default;
        Vector3 rel = head - anchorHead;
        Vector3 sh = proto.ShoulderPosition;
        framesLog.WriteLine(string.Format(Inv,
            "{0:F6},{1},{2},{3},{4},{5},{6},{7},{8},{9:F3},{10},{11:F4},{12:F4},{13:F4},{14:F4},{15:F4},{16:F4},{17:F4},{18:F4},{19:F4},{20:F4},{21:F4},{22},{23:F2},{24},{25},{26},{27},{28},{29:F4},{30:F4},{31}",
            Time.realtimeSinceStartupAsDouble, CurrentPhase, StanceName(), ConditionName(), blockNumber,
            inTrial ? trialIdx : -1, inTrial ? trialState.ToString() : "", t.practice ? 1 : 0, t.probe ? 1 : 0, t.width,
            inTrial ? (t.push ? "push" : "pull") : "",
            head.x, head.y, head.z, Vector3.Dot(rel, anchorFwd), Vector3.Dot(rel, anchorRight),
            cursorPos.x, cursorPos.y, cursorPos.z, sh.x, sh.y, sh.z, proto.ShoulderValid ? 1 : 0,
            proto.Flexion, proto.TrackingValid ? 1 : 0, proto.Armed ? 1 : 0, proto.InZone ? 1 : 0,
            proto.TargetIntensity, proto.OutputIntensity, dev, progress, paused ? 1 : 0));
        if (Time.unscaledTime >= nextFlush) { FlushAll(); nextFlush = Time.unscaledTime + 1f; }
    }

    private void WriteTrial(Trial t, bool completed)
    {
        if (trialsLog == null) return;
        float near = nearTime > 0 ? nearDevSum / nearTime : float.NaN, far = farTime > 0 ? farDevSum / farTime : float.NaN;
        float dur = Mathf.Max(runTime, 1e-6f);
        trialsLog.WriteLine(string.Format(Inv,
            "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10:F3},{11},{12},{13:F3},{14:F4},{15:F4},{16},{17:F3},{18:F4},{19:F4}," +
            "{20:F2},{21:F2},{22:F2},{23:F3},{24},{25},{26:F1},{27:F4},{28:F4},{29:F4},{30:F4},{31:F3},{32:F1},{33},{34},{35},{36},{37},{38:F4},{39:F2}",
            ParticipantId, WilliamsRow + 1, StanceName(), stanceIdx + 1, ConditionName(), condIdx + 1, blockNumber, trialIdx,
            t.practice ? 1 : 0, t.probe ? 1 : 0, t.width, t.push ? "push" : "pull", completed ? 1 : 0, mt,
            devSum / dur, devMax, crossings, timeOutside, near, far,
            validTrackingTime > 0 ? flexSum / validTrackingTime : float.NaN, float.IsInfinity(flexMax) ? float.NaN : flexMax, float.IsInfinity(flexMin) ? float.NaN : flexMin,
            timeInZone, zoneEntries, maxTarget, dose,
            maxStepBack, maxForward, headTravel, maxShoulderRise, armLength, proto.romMaxDeg,
            proto.tactileLow, proto.cueIntensity, proto.minIntensity, proto.maxIntensity, preview ? 1 : 0,
            pathLength, t.width > 0 ? pathLength / t.width : float.NaN));
        LogEvent($"trial {trialIdx} end completed={completed} mt={mt:F2}");
    }

    private void WriteQuestionnaire()
    {
        if (questLog == null) return;
        questLog.WriteLine(string.Format(Inv, "{0},{1},{2},{3},{4},{5:F1}",
            ParticipantId, StanceName(), ConditionName(), blockNumber, string.Join(",", questionnaire.Values),
            Time.unscaledTime - questionnaire.StartedAt));
        LogEvent("questionnaire " + string.Join(";", questionnaire.Values));
    }

    private void LogEvent(string e)
    {
        if (proto != null) proto.LogNote("[study] " + e);
        if (eventsLog == null) return;
        eventsLog.WriteLine(string.Format(Inv, "{0:F6},\"{1}\"", Time.realtimeSinceStartupAsDouble, e.Replace("\"", "'")));
    }

    private string StanceName() => CurrentPhase >= Phase.StanceIntro && CurrentPhase <= Phase.StanceBreak ? CurStance.ToString() : "";
    private string ConditionName() => CurrentPhase >= Phase.Announce && CurrentPhase <= Phase.Rest ? CurCondition.ToString() : "";
    private static string V(Vector3 v) => string.Format(Inv, "({0:F3};{1:F3};{2:F3})", v.x, v.y, v.z);

    private void FlushAll()
    {
        foreach (var w in new[] { framesLog, trialsLog, questLog, eventsLog }) w?.Flush();
    }

    private void CloseLogs()
    {
        foreach (var w in new[] { framesLog, trialsLog, questLog, eventsLog })
            try { w?.Flush(); w?.Dispose(); } catch (Exception) { }
        framesLog = trialsLog = questLog = eventsLog = null;
    }

    //--------------------------------------------------------------------------------------//
    // Helpers
    //--------------------------------------------------------------------------------------//
    private Transform MakePrimitive(PrimitiveType type, string name, Vector3 scale, Color color, out Renderer r)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.localScale = scale;
        r = go.GetComponent<Renderer>();
        r.sharedMaterial = MakeMaterial(color, false);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    /// <summary>URP Unlit material. Transparent variants made at runtime may be stripped from a build:
    /// assign the setup menu's tube material instead.</summary>
    public static Material MakeMaterial(Color c, bool transparent)
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        var m = new Material(shader);
        if (transparent) MakeTransparent(m);
        m.SetColor(m.HasProperty("_BaseColor") ? "_BaseColor" : "_Color", c);
        return m;
    }

    public static void MakeTransparent(Material m)
    {
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); // both sides, so the tube is visible from inside
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }
}
