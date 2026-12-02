using UnityEngine;

// [MỚI] Lo việc tạm dừng game và các nút của popup Pause
public class PauseController : MonoBehaviour
{
    [SerializeField] private GameUI gameUI;
    [SerializeField] private InputHandler inputHandler;
    [SerializeField] private GameObject pausePanel;

    // timeScale = 0 làm thời gian của game đứng yên, nên đồng hồ cũng dừng
    public void Pause()
    {
        Time.timeScale = 0f;
        inputHandler.enabled = false; // Chặn kéo block khi đang pause
        pausePanel.SetActive(true);
    }

    // PausePanel / Resume
    public void Resume()
    {
        ClosePopup();
        inputHandler.enabled = true;
    }

    // PausePanel / Restart
    public void RestartFromPause()
    {
        ClosePopup();
        gameUI.OnRestart();
    }

    // PausePanel / Home
    public void HomeFromPause()
    {
        ClosePopup();
        gameUI.OnBackToMenu();
    }

    // Luôn trả timeScale về 1, nếu quên thì game sau đó sẽ đứng yên
    private void ClosePopup()
    {
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
    }
}
