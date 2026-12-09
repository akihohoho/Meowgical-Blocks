using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PlayerProfilePopup : MonoBehaviour
{
    private const string NameKey = "Meowgical.Profile.DisplayName";
    private const string AvatarKey = "Meowgical.Profile.Avatar";
    private const string FrameKey = "Meowgical.Profile.Frame";
    private const string IdKey = "Meowgical.Profile.LocalId";
    private static readonly Color Ink = new Color32(61, 39, 102, 255);
    private static readonly Color Muted = new Color32(138, 122, 176, 255);
    private static readonly string[] Tabs = { "Stats", "Avatar", "Frame" };

    private readonly Sprite[] panels = new Sprite[3];
    private readonly Sprite[] grids = new Sprite[3];
    private readonly Sprite[] avatars = new Sprite[3];
    private readonly Sprite[] frames = new Sprite[9];
    private readonly Transform[] pages = new Transform[3];
    private readonly TextMeshProUGUI[] values = new TextMeshProUGUI[6];
    private LevelManager levels;
    private TextMeshProUGUI textStyle;
    private PopupPop motion;
    private RectTransform card;
    private Image panel, nameCardFrame, nameCardAvatar, homeFrame, homeAvatar;
    private Image defaultHomeAvatar;
    private RectTransform avatarBorder, avatarTick, frameTick, scrollbarThumb;
    private TextMeshProUGUI levelText, nameLabel;
    private TMP_InputField displayName;
    private ScrollRect scroll;
    private Sprite tick, selectedAvatarBorder;
    private int avatarIndex, frameIndex;

    public static void Bind(Transform home, LevelManager levels, TextMeshProUGUI textStyle)
    {
        Transform entry = home.Find("TopBar/Avatar_Mochi");
        if (entry == null || !entry.TryGetComponent(out Image avatar)) return;

        var atlas = new Texture2D[Tabs.Length];
        for (int i = 0; i < Tabs.Length; i++)
        {
            atlas[i] = Resources.Load<Texture2D>("Profile/" + Tabs[i]);
            if (atlas[i] == null)
            {
                Debug.LogError("Missing Figma Profile artwork for " + Tabs[i]);
                return;
            }
        }

        RectTransform overlay = Rect(home, "Player Profile");
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        overlay.gameObject.SetActive(false);
        var profile = overlay.gameObject.AddComponent<PlayerProfilePopup>();
        profile.levels = levels;
        profile.textStyle = textStyle;
        profile.LoadArt(atlas);
        profile.Build(avatar);
        avatar.raycastTarget = true;
        if (!entry.TryGetComponent(out Button open))
            open = MakeButton(avatar);
        open.onClick.AddListener(profile.Show);
    }

    private void LoadArt(Texture2D[] atlases)
    {
        for (int i = 0; i < Tabs.Length; i++)
        {
            panels[i] = Art(atlases[i], 0, 0, 312, 578);
            grids[i] = Art(atlases[i], 312, 0, 264, 356);
        }
        for (int i = 0; i < avatars.Length; i++)
            avatars[i] = Art(atlases[1], 312 + i * 64, 360, 62, 53);
        for (int i = 0; i < frames.Length; i++)
            frames[i] = Art(atlases[2], 312 + i % 5 * 48, 360 + i / 5 * 48, 48, 48);
        tick = Art(atlases[1], 552, 359, 22, 22);
        selectedAvatarBorder = Art(atlases[1], 312, 432, 78, 78);
        scrollbarThumb = Graphic(transform, "Scrollbar", Art(atlases[0], 540, 360, 4, 96)).rectTransform;
    }

    private void Build(Image homeArt)
    {
        gameObject.AddComponent<Image>().color = new Color(0.04f, 0.02f, 0.1f, 0.60f);
        card = Rect(transform, "Profile Card");
        card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(312, 578);
        card.anchoredPosition = Vector2.zero;
        panel = card.gameObject.AddComponent<Image>();
        panel.raycastTarget = false;
        motion = gameObject.AddComponent<PopupPop>();
        // Ảnh Figma có nút "+" xanh cạnh ô Level nhưng game chưa có chức năng cho nó => phủ nền trắng lên để ẩn
        Graphic(card, "Hide Plus", null, 195, 125, 34, 37).color = Color.white;

        Hit(card, "Close", 260, 44, 36, 39).onClick.AddListener(() =>
        {
            displayName.DeactivateInputField();
            motion.Dismiss();
        });
        for (int i = 0; i < Tabs.Length; i++)
        {
            int tab = i;
            Hit(card, Tabs[i] + " Tab", 24 + 90 * i, 185, 84, 40).onClick.AddListener(() => ShowTab(tab));
        }

        nameCardFrame = Graphic(card, "Equipped Frame", null, 32, 118, 48, 48);
        nameCardAvatar = Graphic(card, "Equipped Avatar", null, 36, 122, 40, 40);
        nameCardFrame.rectTransform.pivot = nameCardAvatar.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        nameCardFrame.rectTransform.anchoredPosition += new Vector2(24f, -24f);
        nameCardAvatar.rectTransform.anchoredPosition += new Vector2(20f, -20f);
        defaultHomeAvatar = homeArt;
        homeFrame = StretchGraphic(homeArt.rectTransform, "Equipped Frame", 0.03f);
        homeAvatar = StretchGraphic(homeArt.rectTransform, "Equipped Avatar", 0.11f);
        avatarIndex = Mathf.Clamp(PlayerPrefs.GetInt(AvatarKey), 0, avatars.Length - 1);
        frameIndex = Mathf.Clamp(PlayerPrefs.GetInt(FrameKey), 0, frames.Length - 1);
        UpdatePortraits();

        BuildNameField();
        Label(card, "ID", 90, 143, 100, 19, 12, Muted, TextAlignmentOptions.MidlineLeft)
            .text = "ID " + GetLocalId();
        levelText = Label(card, "Level Value", 233, 137, 46, 25, 16, Color.white, TextAlignmentOptions.Center);

        scroll = card.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 24f;
        RectTransform viewport = Place(card, "Profile Scroll View", 24, 238, 254, 300);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        scroll.viewport = viewport;

        for (int i = 0; i < Tabs.Length; i++)
            pages[i] = Graphic(viewport, Tabs[i] + " Content", grids[i], 0, 0, 264, 356).rectTransform;
        for (int i = 0; i < values.Length; i++)
        {
            values[i] = Label(pages[0], "Stat Value " + i, 6 + i % 2 * 126, 70 + i / 2 * 114, 118, 38, 24, Ink,
                TextAlignmentOptions.Center);
        }

        AddOptions(pages[1], avatars.Length, index =>
        {
            avatarIndex = index;
            PlayerPrefs.SetInt(AvatarKey, index);
            PlayerPrefs.Save();
            UpdatePortraits();
            AnimatePortrait();
        });
        AddOptions(pages[2], frames.Length, index =>
        {
            frameIndex = index;
            PlayerPrefs.SetInt(FrameKey, index);
            PlayerPrefs.Save();
            UpdatePortraits();
            AnimatePortrait();
        });
        avatarBorder = Graphic(pages[1], "Selected Avatar Border", selectedAvatarBorder, 6, 8, 78, 78).rectTransform;
        avatarTick = Graphic(pages[1], "Selected Avatar", tick, 68, 2, 22, 22).rectTransform;
        frameTick = Graphic(pages[2], "Selected Frame", tick, 68, 2, 22, 22).rectTransform;
        scrollbarThumb.SetParent(card, false);
        Layout(scrollbarThumb, 280, 248, 4, 96);
        scroll.onValueChanged.AddListener(p => scrollbarThumb.anchoredPosition = new Vector2(280, -248 - (1f - p.y) * 184f));
        ShowTab(0);
    }

    private void BuildNameField()
    {
        nameLabel = Label(card, "Player Name", 90, 119, 104, 27, 17, Ink, TextAlignmentOptions.MidlineLeft);
        nameLabel.richText = false;
        nameLabel.enableAutoSizing = true;
        nameLabel.fontSizeMin = 12f;
        nameLabel.fontSizeMax = 17f;
        nameLabel.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform field = Place(card, "Edit Display Name", 90, 119, 104, 27);
        Image target = field.gameObject.AddComponent<Image>();
        target.color = Color.clear;
        RectTransform viewport = Place(field, "Name Viewport", 0, 0, 104, 27);
        viewport.gameObject.AddComponent<RectMask2D>();
        var text = Label(viewport, "Text", 0, 0, 104, 27, 17, Ink, TextAlignmentOptions.MidlineLeft);
        text.overflowMode = TextOverflowModes.Masking;
        displayName = field.gameObject.AddComponent<TMP_InputField>();
        displayName.targetGraphic = target;
        displayName.textViewport = viewport;
        displayName.textComponent = text;
        text.richText = false;
        displayName.lineType = TMP_InputField.LineType.SingleLine;
        displayName.characterLimit = 20;
        displayName.richText = false;
        displayName.onEndEdit.AddListener(SaveName);
        field.gameObject.SetActive(false);
        Hit(card, "Edit Name", 198, 128, 28, 31).onClick.AddListener(() =>
        {
            if (field.gameObject.activeSelf) return;
            field.gameObject.SetActive(true);
            displayName.SetTextWithoutNotify(nameLabel.text);
            nameLabel.enabled = false;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(displayName.gameObject);
            displayName.ActivateInputField();
        });
    }

    private void SaveName(string value)
    {
        string saved = ReadName();
        if (!displayName.wasCanceled && !string.IsNullOrWhiteSpace(value))
        {
            saved = value.Trim();
            PlayerPrefs.SetString(NameKey, saved);
            PlayerPrefs.Save();
        }
        nameLabel.text = saved;
        nameLabel.enabled = true;
        displayName.gameObject.SetActive(false);
    }

    private static string ReadName()
    {
        string saved = PlayerPrefs.GetString(NameKey);
        return string.IsNullOrWhiteSpace(saved) ? "Mochi Lover" : saved.Trim();
    }

    private void Show()
    {
        if (gameObject.activeSelf) return;
        var parent = (RectTransform)transform.parent;
        float fit = Mathf.Min(parent.rect.width / 360f, parent.rect.height * 0.94f / 578f);
        card.localScale = Vector3.one * fit;
        levelText.text = levels.SavedLevelNumber.ToString();
        string[] stats = PlayerProfileStats.Values();
        for (int i = 0; i < stats.Length; i++) values[i].text = stats[i];
        nameLabel.text = ReadName();
        nameLabel.enabled = true;
        displayName.gameObject.SetActive(false);
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        ShowTab(0);
    }

    private void AnimatePortrait()
    {
        foreach (Image image in new[] { nameCardFrame, nameCardAvatar })
        {
            RectTransform rect = image.rectTransform;
            rect.DOKill();
            rect.localScale = Vector3.one;
            rect.DOPunchScale(Vector3.one * 0.13f, 0.36f, 7, 0.65f).SetUpdate(true);
        }
    }

    private void ShowTab(int tab)
    {
        panel.sprite = panels[tab];
        scroll.StopMovement();
        for (int i = 0; i < pages.Length; i++)
            pages[i].gameObject.SetActive(i == tab);
        scroll.content = (RectTransform)pages[tab];
        scroll.content.anchoredPosition = Vector2.zero;
        scrollbarThumb.anchoredPosition = new Vector2(280, -248);
        MoveAvatarSelection();
        MoveTick(frameTick, frameIndex);

        // Chuyển tab mượt: nội dung tab mới trượt lên + nảy nhẹ thay vì hiện bụp
        RectTransform page = (RectTransform)pages[tab];
        page.DOKill(true);
        page.localScale = Vector3.one * 0.94f;
        page.DOScale(1f, 0.3f).SetEase(DG.Tweening.Ease.OutBack, 2f).SetUpdate(true);
    }

    private void UpdatePortraits()
    {
        bool customized = avatarIndex != 0 || frameIndex != 0;
        nameCardFrame.enabled = nameCardAvatar.enabled = customized;
        nameCardFrame.sprite = homeFrame.sprite = frames[frameIndex];
        nameCardAvatar.sprite = homeAvatar.sprite = avatars[avatarIndex];
        homeFrame.enabled = homeAvatar.enabled = customized;
        defaultHomeAvatar.color = customized ? Color.clear : Color.white;
        MoveAvatarSelection();
        MoveTick(frameTick, frameIndex);
    }

    private static void MoveTick(RectTransform marker, int index)
    {
        if (marker != null)
            Glide(marker, new Vector2(68 + 83 * (index % 3), -2 - 86 * (index / 3)));
    }

    // Dấu chọn trượt mượt tới ô mới (thay vì nhảy cóc)
    private static void Glide(RectTransform marker, Vector2 to)
    {
        marker.DOKill();
        if (!marker.gameObject.activeInHierarchy) { marker.anchoredPosition = to; return; }
        marker.DOAnchorPos(to, 0.18f).SetEase(DG.Tweening.Ease.OutBack, 1.5f).SetUpdate(true);
    }

    private void MoveAvatarSelection()
    {
        if (avatarBorder != null) Glide(avatarBorder, new Vector2(6 + 83 * avatarIndex, -8));
        MoveTick(avatarTick, avatarIndex);
    }

    private static void AddOptions(Transform page, int count, System.Action<int> select)
    {
        for (int i = 0; i < count; i++)
        {
            int option = i;
            Hit(page, "Option " + (i + 1), 6 + 83 * (i % 3), 8 + 86 * (i / 3), 78, 78)
                .onClick.AddListener(() =>
            {
                select(option);
                // Ô vừa chọn nảy lên cho có cảm giác bấm
                Transform t = page.Find("Option " + (option + 1));
                if (t != null) { t.DOKill(true); t.DOPunchScale(Vector3.one * 0.12f, 0.25f, 6, 0.5f).SetUpdate(true); }
            });
        }
    }

    private static string GetLocalId()
    {
        string id = PlayerPrefs.GetString(IdKey);
        if (!string.IsNullOrEmpty(id)) return id;
        id = System.Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
        PlayerPrefs.SetString(IdKey, id);
        PlayerPrefs.Save();
        return id;
    }

    private static Sprite Art(Texture2D atlas, int x, int y, int width, int height)
    {
        const int scale = 3;
        var region = new UnityEngine.Rect(x * scale, atlas.height - (y + height) * scale, width * scale, height * scale);
        return Sprite.Create(atlas, region, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
    }

    private TextMeshProUGUI Label(Transform parent, string name, int x, int y, int width, int height,
        int size, Color color, TextAlignmentOptions align)
    {
        var label = Place(parent, name, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = textStyle.font;
        label.fontSharedMaterial = textStyle.fontSharedMaterial;
        label.fontSize = size;
        label.alignment = align;
        label.color = color;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        return label;
    }

    private static Button Hit(Transform parent, string name, int x, int y, int width, int height)
    {
        Image target = Graphic(parent, name, null, x, y, width, height);
        target.color = Color.clear;
        target.raycastTarget = true;
        return MakeButton(target);
    }

    private static Button MakeButton(Image graphic)
    {
        var button = graphic.gameObject.AddComponent<Button>();
        button.targetGraphic = graphic;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => Sfx.Play(SfxType.Click));   // Mọi nút của popup Profile đều có tiếng bấm
        return button;
    }

    private static Image StretchGraphic(RectTransform parent, string name, float inset)
    {
        Image image = Graphic(parent, name, null);
        image.preserveAspect = true;
        image.rectTransform.anchorMin = Vector2.one * inset;
        image.rectTransform.anchorMax = Vector2.one * (1f - inset);
        image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
        return image;
    }

    private static Image Graphic(Transform parent, string name, Sprite sprite, int x = 0, int y = 0, int width = 0, int height = 0)
    {
        Image image = Place(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform Place(Transform parent, string name, int x, int y, int width, int height)
    {
        RectTransform rect = Rect(parent, name);
        Layout(rect, x, y, width, height);
        return rect;
    }

    private static void Layout(RectTransform rect, int x, int y, int width, int height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static RectTransform Rect(Transform parent, string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        return rect;
    }
}
