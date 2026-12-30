using System.Collections;
using TMPro;
using UnityEngine;

// Shows the numbers counting down to the start of play. It only reads the match, so it works the
// same on every device.
public class CountdownScreen : MonoBehaviour
{
    [SerializeField] private GameManager match;
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField, Tooltip("Seconds that GO stays up while play is already under way")]
    private float goTime = 0.7f;

    private void Awake() => label.enabled = false;

    private void OnEnable() => match.CountedDown += Show;

    private void OnDisable() => match.CountedDown -= Show;

    private void Show(int count)
    {
        label.text = count > 0 ? count.ToString() : "GO!";
        label.enabled = true;

        if (count == 0)
            StartCoroutine(HideAfterGo());
    }

    private IEnumerator HideAfterGo()
    {
        yield return new WaitForSeconds(goTime);
        label.enabled = false;
    }
}
