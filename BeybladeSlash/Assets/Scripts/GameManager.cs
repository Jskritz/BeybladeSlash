using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    public float gameDuration = 180f; // 3 minutes in seconds
    private float timer = 0f;
    private bool gameEnded = false;

    public TextMeshProUGUI timerText; // Assign in the Inspector

    void Start()
    {
        timer = 0f;
        gameEnded = false;
        UpdateTimerText();
    }

    void Update()
    {
        if (gameEnded) return;

        timer += Time.deltaTime;
        UpdateTimerText();

        if (timer >= gameDuration)
        {
            gameEnded = true;
            GameOver(null); // Tie
        }
    }

    void UpdateTimerText()
    {
        if (timerText != null)
        {
            float timeLeft = Mathf.Max(0f, gameDuration - timer);
            int minutes = Mathf.FloorToInt(timeLeft / 60f);
            int seconds = Mathf.FloorToInt(timeLeft % 60f);
            timerText.text = $"{minutes:00}:{seconds:00}";
        }
    }

    public static void GameOver(GameObject obj)
    {
        if (obj == null)
        {
            Debug.Log("Game Over! It's a tie!");
        }
        else
        {
            // Debug.Log($"Game Over! Object: {obj.name}");
        }
        // Add additional game over logic here
    }
}