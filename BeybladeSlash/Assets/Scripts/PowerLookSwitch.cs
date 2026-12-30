using UnityEngine;
using UnityEngine.InputSystem;

// A tool for comparing two sets of beast drawings while playing: press V or the button. Only this
// screen changes, so two players can each look at their own. Once Joshua has picked a set, remove
// this and the other drawings.
public class PowerLookSwitch : MonoBehaviour
{
    public static bool ShowsRings { get; set; } = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create() => DontDestroyOnLoad(new GameObject(nameof(PowerLookSwitch), typeof(PowerLookSwitch)));

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
            ShowsRings = !ShowsRings;
    }

    private void OnGUI()
    {
        float scale = Screen.height / 720f;
        var style = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(14f * scale) };
        string label = ShowsRings ? "Beast art: RING (V)" : "Beast art: OLD (V)";

        if (GUI.Button(new Rect(6f * scale, 6f * scale, 190f * scale, 28f * scale), label, style))
            ShowsRings = !ShowsRings;
    }
}
