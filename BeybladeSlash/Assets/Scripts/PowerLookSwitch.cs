using UnityEngine;
using UnityEngine.InputSystem;

public enum PowerLook
{
    OldInked,  // the earlier beast drawings, inked on
    OldPop,    // the earlier beast drawings, appearing whole in a flash
    RingInked, // the coiled rings, inked on
    RingPop    // the coiled rings, appearing whole in a flash
}

// A tool for comparing looks while developing: press V or the button to step through them. Only
// this screen changes, so two players can each look at their own. Once Joshua has picked one,
// remove this and what the others alone use.
public class PowerLookSwitch : MonoBehaviour
{
    private static readonly string[] Names = { "OLD, INKED", "OLD, FLASH", "RING, INKED", "RING, FLASH" };

    public static PowerLook Look { get; set; } = PowerLook.RingInked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create() => DontDestroyOnLoad(new GameObject(nameof(PowerLookSwitch), typeof(PowerLookSwitch)));

    private static void Next() => Look = (PowerLook)(((int)Look + 1) % Names.Length);

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
            Next();
    }

    private void OnGUI()
    {
        float scale = Screen.height / 720f;
        var style = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(14f * scale) };

        if (GUI.Button(new Rect(6f * scale, 6f * scale, 210f * scale, 28f * scale),
                       $"Beast art: {Names[(int)Look]} (V)", style))
            Next();
    }
}
