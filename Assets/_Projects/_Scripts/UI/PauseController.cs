using UnityEngine;
using UnityEngine.UI;

// [MỚI] Lo việc tạm dừng game và các nút của popup Pause
public class PauseController : MonoBehaviour
{
    private const float FrameArtWidth = 936f;
    private const float FrameArtHeight = 1230f;
    [SerializeField] private GameUI gameUI;
    [SerializeField] private InputHandler inputHandler;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameManager gameManager;
    private RectTransform hudPause;
    private RectTransform hudResume;
    private Image hudIcon;
    private Sprite runningArt, pausedArt;
    
    private void Awake()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();   // Chưa kéo vào Inspector thì tự tìm
    }

    public static event System.Action OnPaused;
    public static event System.Action OnResumed;

    internal void BindSettings(SettingsPopup settings)
    {
        var frame = pausePanel.transform.Find("Frame")?.GetComponent<Image>();
        if (frame != null && frame.sprite != null && settings != null && settings.EntryIcon != null)
            BuildFooter(frame, settings);

        hudPause = transform.Find("HUD/TopBar/PauseButton") as RectTransform;
        if (hudPause == null || !hudPause.TryGetComponent(out hudIcon)) return;
        runningArt = Resources.Load<Sprite>("UI/HudPauseGreen");
        if (runningArt == null) runningArt = hudIcon.sprite;
        pausedArt = Resources.Load<Sprite>("UI/HudResumeRed");
        hudIcon.sprite = runningArt;
        if (pausedArt == null) return;

        RectTransform overlay = NewRect(pausePanel.transform, "Pause HUD Actions");
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        var resume = AddIcon(overlay, "Resume HUD Hit Area", null, Resume);
        ((Image)resume.targetGraphic).color = Color.clear;
        hudResume = (RectTransform)resume.transform;
    }

    private void BuildFooter(Image frame, SettingsPopup settings)
    {
        Sprite art = frame.sprite;
        RectTransform footer = NewRect(frame.transform, "Footer Actions");
        AspectRatioFitter fit = footer.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectRatio = art.rect.width / art.rect.height;
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        // The export contains the three old icons. Cover only that strip with the card's cream.
        RectTransform backing = NewRect(footer, "Footer Backing");
        PlaceOnArt(backing, 200, 924, 536, 164);
        Image cream = backing.gameObject.AddComponent<Image>();
        cream.color = new Color32(255, 243, 226, 255);
        cream.raycastTarget = false;

        var gear = AddIcon(footer, "Settings", settings.EntryIcon, settings.Show);
        PlaceOnArt((RectTransform)gear.transform, 286, 927, 144, 156);

        Rect source = art.rect;
        var region = new Rect(source.x + source.width * (588f / FrameArtWidth),
            source.y + source.height * (147f / FrameArtHeight),
            source.width * (144f / FrameArtWidth), source.height * (156f / FrameArtHeight));
        Sprite infoArt = Sprite.Create(art.texture, region, new Vector2(0.5f, 0.5f), art.pixelsPerUnit);
        var info = AddIcon(footer, "Info", infoArt, () =>
            MiniPopup.Show("How to play", infoArt,
                "Drag each block into a cat door of the same colour. Clear the board before time runs out.",
                "Got it!", null));
        PlaceOnArt((RectTransform)info.transform, 506, 927, 144, 156);
    }

    private static void PlaceOnArt(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(x / FrameArtWidth, 1f - (y + height) / FrameArtHeight);
        rect.anchorMax = new Vector2((x + width) / FrameArtWidth, 1f - y / FrameArtHeight);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Button AddIcon(Transform parent, string name, Sprite art, UnityEngine.Events.UnityAction action)
    {
        RectTransform rect = NewRect(parent, name);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = art;
        image.preserveAspect = true;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => Sfx.Play(SfxType.Click));
        button.onClick.AddListener(action);
        return button;
    }

    private static RectTransform NewRect(Transform parent, string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        return rect;
    }

    private void LateUpdate()
    {
        if (hudResume != null && pausePanel.activeSelf) PlaceResumeIcon();
    }

    private void PlaceResumeIcon()
    {
        if (hudResume == null) return;
        Rect source = hudPause.rect;
        Transform parent = hudResume.parent;
        Vector3 min = parent.InverseTransformPoint(hudPause.TransformPoint(source.min));
        Vector3 max = parent.InverseTransformPoint(hudPause.TransformPoint(source.max));
        if ((Vector2)(max - min) != hudResume.sizeDelta) hudResume.sizeDelta = max - min;
        hudResume.localPosition = (min + max) * 0.5f;
    }

    // timeScale = 0 làm thời gian của game đứng yên, nên đồng hồ cũng dừng
    public void Pause()
    {
        // Đã thắng/thua hoặc đang pause rồi thì bỏ qua, tránh popup chồng popup rồi kẹt timeScale = 0
        if (pausePanel.activeSelf || (gameManager != null && !gameManager.IsPlaying)) return;
        Time.timeScale = 0f;
        inputHandler.enabled = false; // Chặn kéo block khi đang pause
        pausePanel.SetActive(true);
        if (hudIcon != null && pausedArt != null) hudIcon.sprite = pausedArt;
        PlaceResumeIcon();
        OnPaused?.Invoke();
    }

    // PausePanel / Resume
    public void Resume()
    {
        ClosePopup(() => inputHandler.enabled = true);
    }

    // PausePanel / Restart
    public void RestartFromPause()
    {
        gameUI.ConfirmRestart(() => ClosePopup(gameUI.RestartLevel));
    }

    // PausePanel / Home
    public void HomeFromPause()
    {
        ClosePopup(gameUI.OnBackToMenu);
    }

    // Luôn trả timeScale về 1, nếu quên thì game sau đó sẽ đứng yên
    // Đóng bằng nút nào (Resume / Restart / Home) cũng phải báo hết pause,
    // nếu không snapshot Pause của FMOD vẫn bật => nhạc bị nhỏ mãi
    private void ClosePopup(System.Action onClosed)
    {
        // Nút Home ở popup Thắng/Thua cũng gọi HomeFromPause, lúc đó popup Pause không mở => làm luôn
        if (!pausePanel.activeSelf) { onClosed(); return; }
        if (pausePanel.TryGetComponent(out PopupPop popup) && popup.isActiveAndEnabled)
        {
            popup.Dismiss(() => FinishClose(onClosed));
            return;
        }
        FinishClose(onClosed);
    }

    private void FinishClose(System.Action onClosed)
    {
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
        if (hudIcon != null) hudIcon.sprite = runningArt;
        OnResumed?.Invoke();
        onClosed();
    }
}
