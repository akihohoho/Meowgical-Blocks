using TMPro;
using UnityEngine;

public class GameUI : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject losePanel;

    // ===== THÊM MỚI =====
    [SerializeField] private LevelManager levelManager;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject gameplayPanel;

    private void Start()
    {
        // Mở game: chỉ hiện Main Menu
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
        timerText.text = Mathf.CeilToInt(Mathf.Max(time, 0f)).ToString();
        winPanel.SetActive(false);
        losePanel.SetActive(false);
    }

    private void ShowResult(bool win)
    {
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
        levelManager.LoadLevelByIndex(0);
    }

    // WinPanel / NextLevel
    public void OnNextLevel()
    {
        HidePopups();
        levelManager.NextLevel();
    }

    // LosePanel / Restart  và  HUD / Restart
    public void OnRestart()
    {
        HidePopups();
        levelManager.RestartLevel();
    }

    private void HidePopups()
    {
        winPanel.SetActive(false);
        losePanel.SetActive(false);
    }
}