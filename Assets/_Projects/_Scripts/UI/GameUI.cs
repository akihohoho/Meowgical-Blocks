using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

    private TimerFeel timerFeel;   // Hiệu ứng đồng hồ (đập mỗi giây, "+30s")
    private int pendingReward;     // Xu thắng level, chờ người chơi bấm nhận
    private bool claiming;         // Đang chạy hiệu ứng xu bay
    private bool confirmingRestart;

    private void Awake()
    {
        timerFeel = timerText.gameObject.AddComponent<TimerFeel>();
        timerFeel.Init(timerText);

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = timerText.canvas;
        Toast.Init(canvas.rootCanvas, timerText.font, timerText.fontSharedMaterial);

        Transform home = mainMenuPanel.transform;
        PlayerProfilePopup.Bind(home, levelManager, timerText);
        SettingsPopup settings = SettingsPopup.Bind(home);
        gameplayPanel.GetComponent<PauseController>()?.BindSettings(settings);
        gameObject.AddComponent<Level1Tutorial>().Init(gameManager, levelManager, (RectTransform)gameplayPanel.transform, timerText);
        AddWinMochi();
        SitBounce mochi = home.GetComponentInChildren<SitBounce>(true);
        SeparateCauldron(home, mochi);
        if (mochi != null)
        {
            var hitArea = new GameObject("Mochi Tap Area", typeof(RectTransform), typeof(Image));
            hitArea.layer = mochi.gameObject.layer;
            var rect = (RectTransform)hitArea.transform;
            rect.SetParent(mochi.transform, false);
            rect.anchorMin = new Vector2(0.22f, 0.20f);
            rect.anchorMax = new Vector2(0.78f, 0.82f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = hitArea.GetComponent<Image>();
            image.color = Color.clear;
            var button = hitArea.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = image;
            HomeMochiFeel feel = HomeMochiFeel.Bind(mochi.transform);
            button.onClick.AddListener(mochi.Hop);
            if (feel != null) button.onClick.AddListener(feel.React);
        }

        MainMenuTabBar.Bind(home);
        AddButtonBounce(canvas.rootCanvas.transform);
    }

    private void AddWinMochi()
    {
        Sprite sprite = Resources.Load<Sprite>("UI/WinMochi");
        if (sprite == null) return;
        var mascot = new GameObject("Win Mochi", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        mascot.gameObject.layer = winPanel.layer;
        mascot.rectTransform.SetParent(winPanel.transform, false);
        mascot.rectTransform.SetSiblingIndex(1);
        mascot.rectTransform.anchoredPosition = new Vector2(0f, 38f);
        mascot.rectTransform.sizeDelta = new Vector2(443f, 378f);
        mascot.sprite = sprite;
        mascot.preserveAspect = true;
        mascot.raycastTarget = false;
    }

    private static void SeparateCauldron(Transform home, SitBounce mochi)
    {
        var cauldron = home.Find("Room/Vạc_phép") as RectTransform;
        if (mochi == null || cauldron == null) return;
        Transform mochiAndPillow = mochi.transform.parent;
        if (mochiAndPillow.parent != cauldron.parent) return;

        // Keep the pot and its bubbles together and draw their silhouette in front of the pillow.
        int mochiIndex = mochiAndPillow.GetSiblingIndex();
        if (cauldron.GetSiblingIndex() < mochiIndex)
            cauldron.SetSiblingIndex(mochiIndex);
        cauldron.sizeDelta *= 0.73f;
        cauldron.anchoredPosition += new Vector2(44f, -49f);
        UIParticleEmitter.AddRimBubbles(cauldron);
    }

    // Mọi nút trong Canvas (kể cả nút trong popup đang ẩn) đều lún khi nhấn, nảy khi thả
    private static void AddButtonBounce(Transform root)
    {
        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            if (button.GetComponent<ButtonBounce>() == null) button.gameObject.AddComponent<ButtonBounce>();
        }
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
        gameManager.OnFreezeChanged += timerFeel.Frozen;
        gameManager.OnLevelStart += RecordProfileAttempt;
    }

    private void OnDisable()
    {
        gameManager.OnTimeChanged -= ShowTime;
        gameManager.OnGameEnd -= ShowResult;
        gameManager.OnFreezeChanged -= timerFeel.Frozen;
        gameManager.OnLevelStart -= RecordProfileAttempt;
    }

    private void RecordProfileAttempt()
    {
        PlayerProfileStats.StartAttempt(levelManager.CurrentLevelNumber);
        pendingReward = 0;   // Level mới: không còn xu chờ nhận
        claiming = false;
    }

    private void ShowTime(float time)
    {
        int seconds = Mathf.CeilToInt(Mathf.Max(time, 0f));
        timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";

        // Sắp hết giờ: chữ đổi màu và đập mỗi giây (TimerFeel lo phần hiệu ứng)
        bool warning = time > 0f && time <= warningTime;
        timerFeel.Show(seconds, warning);

        winPanel.SetActive(false);
        losePanel.SetActive(false);
    }

    private void ShowResult(bool win)
    {
        PlayerProfileStats.FinishAttempt(levelManager.CurrentLevelNumber, levelManager.CurrentDifficulty, win);
        if (!win && loseLevelText != null) loseLevelText.text = "Level " + levelManager.CurrentLevelNumber;
        if (win)
        {
            levelManager.MarkLevelCompleted(); // Lưu level tiếp theo ngay khi thắng
            // Xu thưởng chưa cộng ngay: bấm nút ở popup Win thì xu mới bay vào ví (ClaimReward)
            pendingReward = Wallet.WinReward(levelManager.CurrentDifficulty);   // Easy 40 / Hard 60 / SuperHard 80
            // Ăn mừng (mèo vui + pháo giấy) rồi mới bật popup Win
            WinCelebration.Play(() => winPanel.SetActive(true));
            Haptics.Light();
        }
        else
        {
            Lives.LoseOne();   // Thua => mất 1 tim
            losePanel.SetActive(true);
        }
    }

    // Thắng xong: xu bay từ nút vừa bấm vào ô xu, bay xong mới làm tiếp (sang level / về Home)
    private void ClaimReward(string buttonName, int multiplier, System.Action then)
    {
        int reward = pendingReward * multiplier;
        pendingReward = 0;
        var button = winPanel.transform.Find(buttonName) as RectTransform;
        CoinFly.Play(button, reward, then);
    }

    // Đang chơi dở mà bỏ (Restart / Home từ Pause) => mất 1 tim
    private void LoseLifeIfQuitting(bool playSound = true)
    {
        if (gameManager.IsPlaying) Lives.LoseOne(playSound);
    }

    private void StartIfHasLife(System.Action start)
    {
        if (Lives.Count > 0)
        {
            start();
            return;
        }
        ReturnToMenu();
        LivesPopup.ShowRefill();
    }

    // ===== HÀM CHO NÚT =====

    // MainMenuPanel / PlayButton
    public void Play()
    {
        StartIfHasLife(() =>
        {
            mainMenuPanel.SetActive(false);
            gameplayPanel.SetActive(true);
            HidePopups();
            levelManager.LoadSavedLevel(); // [SỬA] Chơi tiếp level đã lưu thay vì luôn về level đầu
            ShowLevel(); // [MỚI]
        });
    }

    // WinPanel / NextLevel: nhận xu (bay vào ví) rồi sang level tiếp
    public void OnNextLevel() => ClaimThenNext("NextLevel", 1);

    // WinPanel / X2CoinsButton: nhận gấp đôi xu (chưa có quảng cáo nên tạm cho luôn)
    public void OnNextLevelX2() => ClaimThenNext("X2CoinsButton", 2);

    private void ClaimThenNext(string buttonName, int multiplier)
    {
        if (claiming) return;   // Đang bay xu thì bấm thêm không tính
        claiming = true;
        ClaimReward(buttonName, multiplier, () => AfterPopup(winPanel, () =>
        {
            claiming = false;
            HidePopups();
            StartIfHasLife(() =>
            {
                levelManager.NextLevel();
                ShowLevel();
            });
        }));
    }

    // LosePanel / Restart  và  Pause / Restart
    public void OnRestart() => ConfirmRestart(RestartLevel);

    internal void ConfirmRestart(System.Action restart)
    {
        if (confirmingRestart) return;
        if (!gameManager.IsPlaying)
        {
            restart();
            return;
        }

        confirmingRestart = true;
        float previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        void FinishConfirmation()
        {
            confirmingRestart = false;
            Time.timeScale = previousTimeScale;
        }
        LivesPopup.ShowRestartConfirmation(() =>
            {
                FinishConfirmation();
                restart();
            }, FinishConfirmation);
    }

    internal void RestartLevel()
    {
        LoseLifeIfQuitting();
        AfterPopup(losePanel, () =>
        {
            HidePopups();
            StartIfHasLife(levelManager.RestartLevel);
        });
    }

    // [MỚI] Cập nhật chữ Level sau mỗi lần đổi level
    private void ShowLevel()
    {
        if (levelText != null) levelText.text = levelManager.CurrentLevelNumber.ToString(); // chữ "Level" nằm riêng trên level tag
    }

    // [MỚI] PausePanel / Home: dừng level rồi về Main Menu
    public void OnBackToMenu()
    {
        LoseLifeIfQuitting(playSound: false);
        // Thắng rồi bấm Home: vẫn nhận xu thưởng (bay vào ví) trước khi về
        if (winPanel.activeSelf && pendingReward > 0)
        {
            ClaimReward("HomeButton", 1, OnBackToMenu);
            return;
        }

        GameObject resultPanel = winPanel.activeSelf ? winPanel : losePanel;
        AfterPopup(resultPanel, ReturnToMenu);
    }

    private void ReturnToMenu()
    {
        HidePopups();
        gameManager.StopLevel();
        gameplayPanel.SetActive(false);
        ShowMenuLevel();
        mainMenuPanel.SetActive(true);
    }

    private static void AfterPopup(GameObject panel, System.Action action)
    {
        if (panel.activeInHierarchy && panel.TryGetComponent(out PopupPop popup) && popup.isActiveAndEnabled)
            popup.Dismiss(action);
        else
            action();
    }

    // Nút Play ở Main menu hiện level sẽ chơi tiếp
    private void ShowMenuLevel()
    {
        if (playLevelText != null) playLevelText.text = "Level " + levelManager.SavedLevelNumber;
    }

    private void HidePopups()
    {
        WinCelebration.Stop();   // Đang ăn mừng dở mà rời màn: không bật popup Win nữa
        winPanel.SetActive(false);
        losePanel.SetActive(false);
    }
}
