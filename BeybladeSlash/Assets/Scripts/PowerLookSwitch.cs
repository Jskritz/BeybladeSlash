using UnityEngine;
using UnityEngine.InputSystem;

public enum PowerLook
{
    OldInked,  // the earlier beast drawings, inked on
    OldPop,    // the earlier beast drawings, appearing whole in a flash
    RingInked, // the coiled rings, inked on
    RingPop    // the coiled rings, appearing whole in a flash
}

// A tool for comparing looks while developing: press V to step through them. Only
// this screen changes, so two players can each look at their own. Once Joshua has picked one,
// remove this and what the others alone use.
public class PowerLookSwitch : MonoBehaviour
{
    public static PowerLook Look { get; set; } = PowerLook.RingInked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create() => DontDestroyOnLoad(new GameObject(nameof(PowerLookSwitch), typeof(PowerLookSwitch)));

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
            Look = (PowerLook)(((int)Look + 1) % System.Enum.GetValues(typeof(PowerLook)).Length);
    }
}
