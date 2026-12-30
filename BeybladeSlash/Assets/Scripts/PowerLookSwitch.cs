using UnityEngine;
using UnityEngine.InputSystem;

// A tool for comparing the two looks of an unleashed power while playing: press V or the button.
// Only this screen changes, so two players can each look at their own. Remove it, and the look
// that wasn't chosen, once Joshua has picked one.
public class PowerLookSwitch : MonoBehaviour
{
    // Coiled seals and beast trails, instead of the beast spirit with wind and spikes
    public static bool UseSeals { get; private set; } = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create() => DontDestroyOnLoad(new GameObject(nameof(PowerLookSwitch), typeof(PowerLookSwitch)));

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
            UseSeals = !UseSeals;
    }

    private void OnGUI()
    {
        float scale = Screen.height / 720f;
        var style = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(14f * scale) };
        string label = UseSeals ? "Power look: NEW (V)" : "Power look: OLD (V)";

        if (GUI.Button(new Rect(6f * scale, 6f * scale, 180f * scale, 28f * scale), label, style))
            UseSeals = !UseSeals;
    }
}
