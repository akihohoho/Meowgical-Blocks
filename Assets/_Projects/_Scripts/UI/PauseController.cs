using UnityEngine;

// [MỚI] Lo việc tạm dừng game và các nút của popup Pause
public class PauseController : MonoBehaviour
{
    [SerializeField] private GameUI gameUI;
    [SerializeField] private InputHandler inputHandler;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameManager gameManager;
    
    private void Awake()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();   // Chưa kéo vào Inspector thì tự tìm
    }

    public static event System.Action OnPaused;
    public static event System.Action OnResumed;

    // timeScale = 0 làm thời gian của game đứng yên, nên đồng hồ cũng dừng
    public void Pause()
    {
        // Đã thắng/thua hoặc đang pause rồi thì bỏ qua, tránh popup chồng popup rồi kẹt timeScale = 0
        if (pausePanel.activeSelf || (gameManager != null && !gameManager.IsPlaying)) return;
        Time.timeScale = 0f;
        inputHandler.enabled = false; // Chặn kéo block khi đang pause
        pausePanel.SetActive(true);
        OnPaused?.Invoke();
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
    // Đóng bằng nút nào (Resume / Restart / Home) cũng phải báo hết pause,
    // nếu không snapshot Pause của FMOD vẫn bật => nhạc bị nhỏ mãi
    private void ClosePopup()
    {
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
        OnResumed?.Invoke();
    }
}
