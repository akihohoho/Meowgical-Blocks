using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Popup Cài đặt theo Figma ("Popups / Type=Settings"): Sound, Music, Vibrate + 2 nút Privacy / Support.
// Toạ độ dưới đây là px Figma, gốc ở góc trên-trái ảnh (đã gồm 28px tai).
// GameUI gọi SettingsPopup.Bind(...) lúc mở game để gắn vào nút bánh răng ở Main Menu.
// Âm lượng: thanh trượt SFX (hàng Sound), Nhạc (hàng Music) và hàng "Volume" (âm lượng tổng) thêm dưới Vibrate.
// Ảnh nền SettingsVolume.png = ảnh Figma chèn thêm 1 hàng kem cao 44px ngay dưới Vibrate.
public class SettingsPopup : MonoBehaviour
{
    private const int Width = 312, Height = 396, Scale = 3;   // 352 của Figma + 44 hàng Volume
    private const int RowShift = 44;                          // Các phần tử dưới hàng Volume dời xuống bấy nhiêu

    private Sprite on, off;
    private RectTransform card;
    private PopupPop motion;
    internal Sprite EntryIcon { get; private set; }
    private readonly Image[] toggles = new Image[3];
    private readonly Slider[] volumeSliders = new Slider[3];
    private static readonly System.Func<bool>[] GetToggle =
        { () => GameSettings.SoundOn, () => GameSettings.MusicOn, () => GameSettings.VibrateOn };

    // home: MainMenuPanel. Tìm nút bánh răng trong TopBar theo tên (có chữ "cài")
    public static SettingsPopup Bind(Transform home)
    {
        Texture2D bg = Resources.Load<Texture2D>("Settings/SettingsVolume");
        Texture2D onTex = Resources.Load<Texture2D>("Settings/ToggleOn");
        Texture2D offTex = Resources.Load<Texture2D>("Settings/ToggleOff");
        if (bg == null || onTex == null || offTex == null)
        {
            Debug.LogError("Thiếu ảnh Settings trong Resources/Settings");
            return null;
        }

        Transform canvas = home.GetComponentInParent<Canvas>().rootCanvas.transform;
        RectTransform overlay = NewRect(canvas, "Settings Popup");
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        overlay.gameObject.SetActive(false);

        var popup = overlay.gameObject.AddComponent<SettingsPopup>();
        popup.on = ToSprite(onTex);
        popup.off = ToSprite(offTex);
        popup.Build(ToSprite(bg));

        Transform topBar = home.Find("TopBar");
        if (topBar != null)
        {
            foreach (Transform child in topBar)
            {
                if (!child.name.ToLowerInvariant().Contains("cài")) continue;   // "Nút_cài_đặt"
                Image img = child.GetComponent<Image>();
                if (img == null) continue;
                popup.EntryIcon = img.sprite;
                Button button = child.GetComponent<Button>();
                if (button == null)
                {
                    img.raycastTarget = true;
                    button = child.gameObject.AddComponent<Button>();
                    button.targetGraphic = img;
                    button.transition = Selectable.Transition.None;
                }
                button.onClick.AddListener(() => Sfx.Play(SfxType.Click));
                button.onClick.AddListener(popup.Show);
                break;
            }
        }
        return popup;
    }

    private void Build(Sprite background)
    {
        // Nền tối phía sau, bấm ra ngoài thì đóng
        // (là object con riêng, nằm dưới thẻ, để bấm vào thẻ không bị tính là bấm nền)
        RectTransform dimRect = NewRect(transform, "Dim");
        dimRect.anchorMin = Vector2.zero;
        dimRect.anchorMax = Vector2.one;
        dimRect.offsetMin = dimRect.offsetMax = Vector2.zero;
        var dim = dimRect.gameObject.AddComponent<Image>();
        dim.color = new Color(0.04f, 0.02f, 0.1f, 0.6f);
        var dimButton = dimRect.gameObject.AddComponent<Button>();
        dimButton.transition = Selectable.Transition.None;
        dimButton.onClick.AddListener(() => Sfx.Play(SfxType.Click));
        dimButton.onClick.AddListener(Close);

        card = NewRect(transform, "Settings Card");
        card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(Width, Height);
        var cardImage = card.gameObject.AddComponent<Image>();
        cardImage.sprite = background;
        cardImage.raycastTarget = true;   // Chặn bấm xuyên qua thẻ xuống nền tối
        motion = gameObject.AddComponent<PopupPop>();

        Hit("Close", 260, 44, 36, 39).onClick.AddListener(Close);

        // Che công tắc đã in trong ảnh nền bằng một lớp cố định. Chỉ sprite trạng thái thật được chuyển động.
        System.Action<bool>[] set = { v => GameSettings.SoundOn = v, v => GameSettings.MusicOn = v, v => GameSettings.VibrateOn = v };
        for (int i = 0; i < 3; i++)
        {
            int row = i;
            int rowY = 112 + 44 * i;
            Image backing = Place<Image>("Toggle Backing " + i, 230, rowY - 2, 56, 32);
            backing.color = new Color32(255, 243, 226, 255);
            backing.raycastTarget = false;

            Image hit = Place<Image>("Toggle " + i, 228, rowY - 6, 60, 40);
            hit.color = Color.clear;
            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            RectTransform visual = NewRect(hit.transform, "Switch Art");
            visual.anchorMin = visual.anchorMax = new Vector2(0.5f, 0.5f);
            visual.sizeDelta = new Vector2(52, 28);
            toggles[i] = visual.gameObject.AddComponent<Image>();
            toggles[i].raycastTarget = false;
            button.onClick.AddListener(() =>
            {
                Sfx.Play(SfxType.Toggle);   // Kêu trước khi đổi, để tắt Sound vẫn nghe được tiếng gạt cuối
                set[row](!GetToggle[row]());
                RefreshToggles();
                Transform t = toggles[row].transform;
                t.DOKill(true);
                t.DOPunchScale(Vector3.one * 0.15f, 0.25f, 6, 0.5f).SetUpdate(true);
                if (row == 2 && GameSettings.VibrateOn) Haptics.Light();   // Bật rung thì rung thử 1 cái
            });
        }

        // Thanh trượt âm lượng: nằm giữa chữ và công tắc của hàng Sound / Music; hàng Volume (tổng) chiếm cả hàng
        volumeSliders[0] = CreateSlider("SFX Volume", 92, 126, 132, v => GameSettings.SfxVolume = v);
        // Nhạc đang phát nên kéo thanh Nhạc là nghe ngay; tiếng hiệu ứng thì không => thả tay ra phát 1 tiếng mẫu ở mức vừa chọn
        var preview = volumeSliders[0].gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        var up = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp };
        up.callback.AddListener(_ => Sfx.Play(SfxType.Click));
        preview.triggers.Add(up);
        volumeSliders[1] = CreateSlider("Music Volume", 92, 170, 132, v => GameSettings.MusicVolume = v);
        Label("Volume", 28, 236 + 22);
        volumeSliders[2] = CreateSlider("Master Volume", 110, 258, 174, v => GameSettings.MasterVolume = v);

        Hit("Privacy", 28, 244 + RowShift, 122, 52).onClick.AddListener(() => Toast.Show("Coming soon!"));
        Hit("Support", 162, 244 + RowShift, 122, 52).onClick.AddListener(() => Toast.Show("Coming soon!"));
    }

    private void RefreshToggles()
    {
        for (int i = 0; i < toggles.Length; i++)
            toggles[i].sprite = GetToggle[i]() ? on : off;
    }

    public void Show()
    {
        if (gameObject.activeSelf) return;
        RefreshToggles();
        volumeSliders[0].SetValueWithoutNotify(GameSettings.SfxVolume);
        volumeSliders[1].SetValueWithoutNotify(GameSettings.MusicVolume);
        volumeSliders[2].SetValueWithoutNotify(GameSettings.MasterVolume);
        var parent = (RectTransform)transform.parent;
        float fit = Mathf.Min(parent.rect.width * 0.9f / Width, parent.rect.height * 0.8f / Height);
        card.localScale = Vector3.one * fit;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
    }

    private void Close()
    {
        PlayerPrefs.Save();   // Ghi mức âm lượng xuống đĩa 1 lần khi đóng (lúc kéo chỉ lưu tạm trong bộ nhớ)
        motion.Dismiss();
    }

    // ---------- Dựng UI ----------

    private static readonly Color Ink = new Color32(0x3D, 0x27, 0x66, 0xFF);        // Màu chữ Sound/Music trong ảnh
    private static readonly Color Track = new Color32(0xEA, 0xD6, 0xBE, 0xFF);      // Rãnh trượt: kem đậm
    private static readonly Color TrackEdge = new Color32(0xC9, 0x9A, 0x78, 0xFF);  // Viền nâu như viền hộp kem
    private static readonly Color Fill = new Color32(0xFF, 0xA0, 0x4A, 0xFF);       // Cam như công tắc bật
    private static readonly Color FillEdge = new Color32(0xC8, 0x6A, 0x1E, 0xFF);
    private static Sprite pill;

    // Chữ cùng kiểu chữ có sẵn trong ảnh (Baloo đậm, tím đậm). y = tâm hàng
    private void Label(string text, int x, int centerY)
    {
        TextMeshProUGUI t = Place<TextMeshProUGUI>(text + " Label", x, centerY - 14, 80, 28);
        if (Toast.Font != null) t.font = Toast.Font;
        t.text = text;
        t.fontSize = 17f;
        t.color = Ink;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        t.raycastTarget = false;
    }

    // Thanh trượt 0..1 kiểu Figma: rãnh kem viền nâu, phần đã kéo màu cam, núm tròn trắng viền cam. y = tâm hàng
    private Slider CreateSlider(string name, int x, int centerY, int width, System.Action<float> onChange)
    {
        const int h = 32, trackHeight = 8, knob = 18;
        const float radius = knob / 2f;
        var centerLeft = new Vector2(0, 0.5f);
        var centerRight = new Vector2(1, 0.5f);
        // Gốc = 1 Image trong suốt phủ cả hàng: bấm chỗ nào trên hàng cũng kéo được (không chỉ cái núm nhỏ)
        Image hitArea = Place<Image>(name, x, centerY - h / 2, width, h);
        hitArea.color = Color.clear;
        RectTransform root = hitArea.rectTransform;

        Image edge = Pill(root, "Track Edge", centerLeft, centerRight,
            new Vector2(radius, -trackHeight / 2f), new Vector2(-radius, trackHeight / 2f), TrackEdge, trackHeight);
        Image track = Pill(edge.rectTransform, "Track", Vector2.zero, Vector2.one,
            Vector2.one, -Vector2.one, Track, trackHeight - 2);
        Image fill = Pill(track.rectTransform, "Fill", Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero, Fill, trackHeight - 2);

        RectTransform handleArea = NewRect(root, "Handle Area");
        handleArea.anchorMin = centerLeft;
        handleArea.anchorMax = centerRight;
        handleArea.offsetMin = new Vector2(radius, -radius);
        handleArea.offsetMax = new Vector2(-radius, radius);
        // Slider kéo giãn anchor của handle theo chiều Y. Chiều cao cố định nằm ở Handle Area.
        Image handle = Pill(handleArea, "Handle", Vector2.zero, Vector2.up,
            new Vector2(-radius, 0), new Vector2(radius, 0), FillEdge);
        Pill(handle.rectTransform, "Knob", Vector2.zero, Vector2.one, Vector2.one * 2f, Vector2.one * -2f, Color.white);

        var slider = root.gameObject.AddComponent<Slider>();
        slider.transition = Selectable.Transition.None;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = hitArea;
        slider.onValueChanged.AddListener(v => onChange(v));
        return slider;
    }

    // Rãnh dùng 9-slice với bán kính theo chiều cao. Núm dùng cùng sprite ở dạng hình tròn.
    private static Image Pill(RectTransform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax, Color color, float height = 0)
    {
        RectTransform r = NewRect(parent, name);
        r.anchorMin = aMin; r.anchorMax = aMax;
        r.offsetMin = offMin; r.offsetMax = offMax;
        var img = r.gameObject.AddComponent<Image>();
        img.sprite = PillSprite();
        if (height > 0)
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 62f / height;
        }
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // Hình tròn trắng 64px, mép mượt; viền 9-slice 32px => kéo dài thành viên thuốc
    private static Sprite PillSprite()
    {
        if (pill != null) return pill;
        const int s = 64;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = new Vector2(x + 0.5f - s / 2f, y + 0.5f - s / 2f).magnitude;
                byte a = (byte)(Mathf.Clamp01(s / 2f - d) * 255f);
                px[y * s + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        pill = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(31, 31, 31, 31));
        return pill;
    }

    private Button Hit(string name, int x, int y, int w, int h)
    {
        Image target = Place<Image>(name, x, y, w, h);
        target.color = Color.clear;
        target.raycastTarget = true;
        var button = target.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => Sfx.Play(SfxType.Click));   // Nút Close / Privacy / Support đều có tiếng bấm
        return button;
    }

    // Đặt 1 phần tử theo toạ độ px Figma (góc trên-trái)
    private T Place<T>(string name, int x, int y, int w, int h) where T : Component
    {
        RectTransform rect = NewRect(card, name);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
        return rect.gameObject.AddComponent<T>();
    }

    private static RectTransform NewRect(Transform parent, string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        return rect;
    }

    private static Sprite ToSprite(Texture2D tex) =>
        Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f * Scale, 0, SpriteMeshType.FullRect);
}
