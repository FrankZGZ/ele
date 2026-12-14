using System;
using System.Text;
using UnityEngine;
using UnityEngine.XR;
using XRDevice = UnityEngine.XR.InputDevice;

/// <summary>
/// The per-block questionnaire inside VR: five 0-10 items, answered with the thumbstick of the
/// controller NOT on the stimulated arm (left/right = value, up/down = item, trigger = confirm), so the
/// stimulated elbow does not have to bend. The experimenter can also drive it from the PC keyboard
/// (arrow keys, Return). Every item must be touched before confirming. Text only; the session draws it.
/// </summary>
[Serializable]
public class VrQuestionnaire
{
    [Serializable]
    public struct Item
    {
        public string key;      // CSV column name
        public string prompt;   // text shown to the participant
        public string low, high; // anchors for 0 and 10
    }

    public Item[] items =
    {
        new Item { key = "intensity", prompt = "How strong was the stimulation in this part?",
                   low = "no sensation", high = "strongest I could tolerate" },
        new Item { key = "pain", prompt = "How painful was the stimulation in this part?",
                   low = "no pain", high = "worst pain imaginable" },
        new Item { key = "unpleasantness", prompt = "How unpleasant was it?",
                   low = "not at all unpleasant", high = "most unpleasant I could tolerate" },
        new Item { key = "fear", prompt = "How worried were you that bending your elbow would trigger stimulation?",
                   low = "not at all worried", high = "extremely worried" },
        new Item { key = "fatigue", prompt = "How tired is your arm? (Borg CR10)",
                   low = "nothing at all", high = "extremely strong (almost maximal)" },
    };

    public int[] Values { get; private set; }
    public bool[] Touched { get; private set; }
    public int Current { get; private set; }
    public bool Done { get; private set; }
    public float StartedAt { get; private set; }

    private float nextMove;
    private bool prevTrigger;

    public void Begin()
    {
        Values = new int[items.Length];
        Touched = new bool[items.Length];
        for (int i = 0; i < Values.Length; i++) Values[i] = 0;
        Current = 0;
        Done = false;
        StartedAt = Time.unscaledTime;
        nextMove = 0;
        prevTrigger = true; // ignore a trigger already held when the questionnaire opens
    }

    /// <summary>Call once per frame while open. answerHand = the controller not on the stimulated arm.</summary>
    public void Tick(XRNode answerHand)
    {
        if (Done || Values == null) return;
        XRDevice d = InputDevices.GetDeviceAtXRNode(answerHand);
        Vector2 stick = Vector2.zero;
        bool trigger = false;
        if (d.isValid)
        {
            d.TryGetFeatureValue(CommonUsages.primary2DAxis, out stick);
            d.TryGetFeatureValue(CommonUsages.triggerButton, out trigger);
        }
        var ovrCtrl = answerHand == XRNode.LeftHand ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
        Vector2 ovrStick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, ovrCtrl);
        if (ovrStick.sqrMagnitude > stick.sqrMagnitude) stick = ovrStick;
        trigger |= OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, ovrCtrl);

        int dx = 0, dy = 0;
        if (Time.unscaledTime >= nextMove)
        {
            if (stick.x > 0.7f) dx = 1; else if (stick.x < -0.7f) dx = -1;
            else if (stick.y > 0.7f) dy = -1; else if (stick.y < -0.7f) dy = 1;
            if (dx != 0 || dy != 0) nextMove = Time.unscaledTime + 0.22f;
        }
        bool confirm = trigger && !prevTrigger;
        prevTrigger = trigger;
#if UNITY_EDITOR || UNITY_STANDALONE
        if (Input.GetKeyDown(KeyCode.RightArrow)) dx = 1;
        if (Input.GetKeyDown(KeyCode.LeftArrow)) dx = -1;
        if (Input.GetKeyDown(KeyCode.UpArrow)) dy = -1;
        if (Input.GetKeyDown(KeyCode.DownArrow)) dy = 1;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) confirm = true;
#endif
        if (dx != 0) { Values[Current] = Mathf.Clamp(Values[Current] + dx, 0, 10); Touched[Current] = true; }
        if (dy != 0) Current = Mathf.Clamp(Current + dy, 0, items.Length - 1);
        if (confirm)
        {
            int missing = Array.IndexOf(Touched, false);
            if (missing < 0) Done = true;
            else Current = missing; // jump to the first unanswered item
        }
    }

    /// <summary>Text for the participant panel.</summary>
    public string Render()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Please answer with the stick of your other hand.");
        sb.AppendLine("Left/right: change   Up/down: next question   Trigger: finish\n");
        for (int i = 0; i < items.Length; i++)
        {
            bool cur = i == Current;
            sb.Append(cur ? "> " : "  ").AppendLine(items[i].prompt);
            sb.Append("     0 ");
            for (int v = 0; v <= 10; v++) sb.Append(Touched[i] && v == Values[i] ? "[" + v + "]" : " · ");
            sb.Append(" 10   ").AppendLine(Touched[i] ? "" : "(not answered)");
            sb.Append("     0 = ").Append(items[i].low).Append("    10 = ").AppendLine(items[i].high).AppendLine();
        }
        return sb.ToString();
    }
}
