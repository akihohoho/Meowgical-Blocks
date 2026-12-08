using TMPro;
using UnityEngine;

public class GameUI : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject losePanel;
    
    [SerializeField] private LevelManager levelManager;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject gameplayPanel;
    [SerializeField] private TextMeshProUGUI playLevelText; // Chữ "Level N" trên nút Play ở Main menu
    [SerializeField] private TextMeshProUGUI loseLevelText; // Tiêu đề "Level N" trên popup thua (Retry)

    [Header("Cảnh báo sắp hết giờ")]
    [SerializeField] private float warningTime = 10f;          // Còn ít hơn số giây này thì đồng hồ đỏ và đập
    [SerializeField] private Color warningColor = new Color(1f, 0.3f, 0.3f);
    [SerializeField] private float warningPulse = 0.12f;       // Đồng hồ phình thêm bao nhiêu mỗi nhịp

    private Color timerColor;
    private Vector3 timerScale;

    private void Awake()
    {
        timerColor = timerText.color;
        timerScale = timerText.transform.localScale;
    }

    private void Start()
    {
        // Mở game: chỉ hiện Main Menu
        ShowMenuLevel();
        mainMenuPanel.SetActive(true);
        gameplayPanel.SetActive(false);
        winPanel.SetActive(false);
        losePanel.SetActive(false);
    }
    // ====================

    private void OnEnable()
    {
        gameManager.OnTimeChanged += ShowTime;
        gameManager.OnGameEnd += ShowResult;
    }

    private void OnDisable()
    {
        gameManager.OnTimeChanged -= ShowTime;
        gameManager.OnGameEnd -= ShowResult;
    }

    private void ShowTime(float time)
    {
        int seconds = Mathf.CeilToInt(Mathf.Max(time, 0f));
        timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";

        // Sắp hết giờ: chữ đỏ và đập mỗi giây (phình to ngay lúc sang giây mới rồi nhỏ dần)
        bool warning = time > 0f && time <= warningTime;
        timerText.color = warning ? warningColor : timerColor;
        float pulse = 0f;
        if (warning)
        {
            float k = time % 1f;          // Phần lẻ của giây: gần 1 ngay khi vừa sang giây mới, giảm dần về 0
            pulse = warningPulse * k * k;
        }
        timerText.transform.localScale = timerScale * (1f + pulse);

        winPanel.SetActive(false);
        losePanel.SetActive(false);
    }

    private void ShowResult(bool win)
    {
        if (!win && loseLevelText != null) loseLevelText.text = "Level " + levelManager.CurrentLevelNumber;
        winPanel.SetActive(win);
        losePanel.SetActive(!win);
    }

    // ===== HÀM CHO NÚT =====

    // MainMenuPanel / PlayButton
    public void Play()
    {
        mainMenuPanel.SetActive(false);
        gameplayPanel.SetActive(true);
        HidePopups();
        levelManager.LoadSavedLevel(); // [SỬA] Chơi tiếp level đã lưu thay vì luôn về level đầu
        ShowLevel(); // [MỚI]
    }

    // WinPanel / NextLevel
    public void OnNextLevel()
    {
        HidePopups();
        levelManager.NextLevel();
        ShowLevel(); // [MỚI]
    }

    // LosePanel / Restart  và  HUD / Restart
    public void OnRestart()
    {
        HidePopups();
        levelManager.RestartLevel();
    }

    // [MỚI] Cập nhật chữ Level sau mỗi lần đổi level
    private void ShowLevel()
    {
        if (levelText != null) levelText.text = levelManager.CurrentLevelNumber.ToString(); // chữ "Level" nằm riêng trên level tag
    }

    // [MỚI] PausePanel / Home: dừng level rồi về Main Menu
    public void OnBackToMenu()
    {
        HidePopups();
        gameManager.StopLevel();
        gameplayPanel.SetActive(false);
        ShowMenuLevel();
        mainMenuPanel.SetActive(true);
    }

    // Nút Play ở Main menu hiện level sẽ chơi tiếp
    private void ShowMenuLevel()
    {
        if (playLevelText != null) playLevelText.text = "Level " + levelManager.SavedLevelNumber;
    }

    private void HidePopups()
    {
        winPanel.SetActive(false);
        losePanel.SetActive(false);
    }
}