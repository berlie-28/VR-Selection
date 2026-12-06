using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public enum Technique { RayTrigger, Dwell, SnapAssist, FilteredRay }

// runs one trial at a time and saves a row to Data/trials.csv once the experimenter rates it
// keys: Z X C V pick the technique, P toggles tremor, Enter starts the timer, 1 to 5 rates the trial
public class TrialLogger : MonoBehaviour
{
    public string participantId = "P01";
    public Technique technique = Technique.RayTrigger;
    public int filterSamples = 30;
    public RaySmoother smoother;
    public TremorSimulator tremor;

    string csvPath;
    bool running;
    float startTime;
    int errors;
    string pendingRow;

    void Start()
    {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Data"));
        Directory.CreateDirectory(folder);

        csvPath = Path.Combine(folder, "trials.csv");
        if (!File.Exists(csvPath))
            File.WriteAllText(csvPath, "participant,technique,tremor,seconds,errors,rating,time\n");

        Apply();
    }

    void Update()
    {
        Keyboard k = Keyboard.current;

        if (k.zKey.wasPressedThisFrame) Choose(Technique.RayTrigger);
        if (k.xKey.wasPressedThisFrame) Choose(Technique.Dwell);
        if (k.cKey.wasPressedThisFrame) Choose(Technique.SnapAssist);
        if (k.vKey.wasPressedThisFrame) Choose(Technique.FilteredRay);

        if (k.pKey.wasPressedThisFrame)
        {
            tremor.tremorEnabled = !tremor.tremorEnabled;
            running = false;
            Debug.Log("Tremor: " + tremor.tremorEnabled);
        }

        if (k.enterKey.wasPressedThisFrame)
            StartTimer();

        if (pendingRow != null)
        {
            for (int i = 1; i <= 5; i++)
            {
                if (k[Key.Digit1 + i - 1].wasPressedThisFrame)
                    SavePending(i.ToString());
            }
        }
    }

    void Choose(Technique t)
    {
        technique = t;
        Apply();
    }

    // turns on only what the current technique needs
    void Apply()
    {
        running = false;

        // trigger presses are ignored while testing dwell, and dwell is off in the others
        foreach (ButtonKey key in FindObjectsByType<ButtonKey>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            key.selectEnabled = technique != Technique.Dwell;

        Enable<DwellSelector>(technique == Technique.Dwell);
        Enable<XRInteractableSnapVolume>(technique == Technique.SnapAssist);

        // one sample means no smoothing at all
        smoother.sampleCount = technique == Technique.FilteredRay ? filterSamples : 1;
        Debug.Log("Technique: " + technique);
    }

    static void Enable<T>(bool on) where T : Behaviour
    {
        foreach (T item in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            item.enabled = on;
    }

    void StartTimer()
    {
        SavePending("");

        running = true;
        startTime = Time.time;
        errors = 0;
    }

    // called by KeypadGrid for every key press
    public void DigitPressed(bool wrongKey)
    {
        // if nobody pressed Enter, the first key starts the timer
        if (!running)
            StartTimer();

        if (wrongKey)
            errors++;
    }

    // called by KeypadGrid when all digits are in
    public void PinChecked(bool correct)
    {
        if (!correct)
            return;

        running = false;
        string seconds = (Time.time - startTime).ToString("F2", CultureInfo.InvariantCulture);
        string tremorState = tremor.tremorEnabled ? "on" : "off";

        pendingRow = participantId + "," + technique + "," + tremorState + "," + seconds + "," + errors;
        Debug.Log("Trial done in " + seconds + " s with " + errors + " errors, press 1 to 5 to rate it");
    }

    // a trial nobody rated is still saved, with an empty rating
    void SavePending(string rating)
    {
        if (pendingRow == null)
            return;

        string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        File.AppendAllText(csvPath, pendingRow + "," + rating + "," + time + "\n");

        Debug.Log("Saved: " + pendingRow + "," + rating);
        pendingRow = null;
    }

    // stopping Play with an unsaved trial should not lose it
    void OnDestroy()
    {
        SavePending("");
    }

    // small text in the corner, so the experimenter sees the current state
    void OnGUI()
    {
        string text = "Technique: " + technique + "\nTremor: " + (tremor.tremorEnabled ? "on" : "off");

        if (technique == Technique.FilteredRay)
            text += "\nFilter: " + filterSamples;

        if (pendingRow != null)
            text += "\n\nRATE THE TRIAL 1 to 5";

        GUI.Label(new Rect(10, 10, 400, 100), text);
    }
}
