using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Popup nhỏ dựng bằng code (chưa có art Figma): nền tối + thẻ tím viền đậm, tiêu đề, icon, 1 dòng mô tả, 1-2 nút.
// Dùng cho: hỏi mua booster khi hết lượt, màn hình "mở khoá booster mới".
// Khi có art Figma thì chỉ cần thay phần dựng hình trong Show, chỗ gọi giữ nguyên.
public static class MiniPopup
{
    private static readonly Color CardTop = new Color32(0x9B, 0x7B, 0xEA, 255);
    private static readonly Color CardEdge = new Color32(0x4A, 0x34, 0x75, 255);
    private static readonly Color Cream = new Color32(0xFF, 0xF4, 0xE0, 255);
    private static readonly Color Ink = new Color32(0x3D, 0x27, 0x66, 255);
    private static readonly Color Green = new Color32(0x5A, 0xD3, 0x94, 255);
    private static readonly Color Grey = new Color32(0xB4, 0xB0, 0xC2, 255);

    // Đang mở bao nhiêu popup. InputHandler xem cái này để không cho kéo khối phía sau popup
    private static int openCount;
    public static bool IsOpen => openCount > 0;

    // Hàng đợi: nhiều popup cùng muốn hiện (vd: giới thiệu mechanic + booster mới) thì hiện lần lượt
    private static readonly Queue<Action> waiting = new Queue<Action>();

    // Hiện ngay nếu chưa có popup nào, không thì đợi popup đang mở đóng xong
    public static void Enqueue(Action show)
    {
        if (openCount == 0) show();
        else waiting.Enqueue(show);
    }

    // Tắt "Domain Reload" khi vào Play thì biến static còn giữ số cũ => đặt lại mỗi lần chạy game
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { openCount = 0; waiting.Clear(); }

    // Về Home / đổi level: bỏ các popup đang đợi
    public static void ClearQueue() => waiting.Clear();

    // Gắn vào gốc popup: popup bị huỷ thì bớt đếm và mở popup kế tiếp trong hàng đợi
    private class Life : MonoBehaviour
    {
        private void OnDestroy()
        {
            openCount = Mathf.Max(0, openCount - 1);
            if (openCount == 0 && waiting.Count > 0) waiting.Dequeue()();
        }
    }

    // okLabel bắt buộc; cancelLabel = null thì chỉ có 1 nút. Bấm nút nào popup cũng đóng rồi mới gọi hàm của nút đó
    public static GameObject Show(string title, Sprite icon, string body, string okLabel, Action onOk,
        string cancelLabel = null, Action onCancel = null, Sprite iconOverlay = null)
    {
        RectTransform canvas = Toast.Canvas;
        if (canvas == null) { onOk?.Invoke(); return null; }

        RectTransform root = OpenOverlay(canvas);

        // Thẻ: viền tím đậm + thân tím + hộp kem bên trong
        float width = Mathf.Min(canvas.rect.width * 0.82f, 820f);
        RectTransform card = Rect(root, "Card");
        card.sizeDelta = new Vector2(width, width * 0.95f);
        Rounded(card, CardEdge);
        RectTransform inner = Fill(card, "Body", 14f, CardTop);
        RectTransform box = Rect(inner, "Box");
        box.anchorMin = new Vector2(0f, 0f); box.anchorMax = new Vector2(1f, 1f);
        box.offsetMin = new Vector2(30f, 150f); box.offsetMax = new Vector2(-30f, -130f);
        Rounded(box, Cream);

        Text(inner, title, 64f, Color.white, new Vector2(0f, -70f), true);
        if (icon != null)
        {
            RectTransform ic = Rect(box, "Icon");
            ic.sizeDelta = Vector2.one * width * 0.28f;
            ic.anchoredPosition = new Vector2(0f, width * 0.08f);
            var img = ic.gameObject.AddComponent<Image>();
            img.sprite = icon;
            img.preserveAspect = true;
            img.raycastTarget = false;

            // Hình thứ 2 chồng khít lên icon (vd: lớp băng phủ lên khối)
            if (iconOverlay != null)
            {
                RectTransform ov = Rect(ic, "Overlay");
                ov.anchorMin = Vector2.zero; ov.anchorMax = Vector2.one;
                ov.offsetMin = ov.offsetMax = Vector2.zero;
                var oi = ov.gameObject.AddComponent<Image>();
                oi.sprite = iconOverlay;
                oi.preserveAspect = true;
                oi.raycastTarget = false;
            }
        }
        // Ô mô tả nằm gọn giữa đáy icon và đáy hộp kem; câu dài thì chữ tự nhỏ lại (không tràn xuống nút)
        TextMeshProUGUI desc = Text(box, body, 40f, Ink, new Vector2(0f, -width * 0.175f), false);
        desc.rectTransform.sizeDelta = new Vector2(width - 120f, 170f);
        desc.textWrappingMode = TextWrappingModes.Normal;
        desc.enableAutoSizing = true;
        desc.fontSizeMin = 24f;
        desc.fontSizeMax = 40f;

        var pop = root.gameObject.AddComponent<PopupPop>();

        // Nút: 1 nút ở giữa, hoặc 2 nút (huỷ bên trái, đồng ý bên phải)
        bool two = cancelLabel != null;
        float bw = two ? width * 0.4f : width * 0.55f;
        Button ok = MakeButton(inner, okLabel, Green, new Vector2(two ? width * 0.22f : 0f, 80f), bw);
        ok.onClick.AddListener(() => pop.Dismiss(() => { UnityEngine.Object.Destroy(root.gameObject); onOk?.Invoke(); }));
        if (two)
        {
            Button no = MakeButton(inner, cancelLabel, Grey, new Vector2(-width * 0.22f, 80f), bw);
            no.onClick.AddListener(() => pop.Dismiss(() => { UnityEngine.Object.Destroy(root.gameObject); onCancel?.Invoke(); }));
        }
        return root.gameObject;
    }

    internal static RectTransform OpenArtwork(Sprite artwork, out Action<Action> dismiss)
    {
        RectTransform canvas = Toast.Canvas;
        if (canvas == null || artwork == null)
        {
            dismiss = null;
            return null;
        }
        RectTransform root = OpenOverlay(canvas);
        RectTransform card = Rect(root, "Card");
        card.sizeDelta = artwork.rect.size / 3f;
        float scale = Mathf.Min(canvas.rect.width / 360f, canvas.rect.height * 0.9f / card.sizeDelta.y);
        card.localScale = Vector3.one * scale;
        card.gameObject.AddComponent<Image>().sprite = artwork;
        var motion = root.gameObject.AddComponent<PopupPop>();
        dismiss = callback => motion.Dismiss(() =>
        {
            UnityEngine.Object.Destroy(root.gameObject);
            callback?.Invoke();
        });
        return card;
    }

    private static RectTransform OpenOverlay(RectTransform canvas)
    {
        RectTransform root = Rect(canvas, "MiniPopup");
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        root.gameObject.AddComponent<CanvasGroup>();
        root.gameObject.AddComponent<Life>();
        openCount++;
        root.SetAsLastSibling();
        Sfx.Play(SfxType.Popup);

        RectTransform dimRect = Rect(root, "Dim");
        dimRect.anchorMin = Vector2.zero;
        dimRect.anchorMax = Vector2.one;
        dimRect.offsetMin = dimRect.offsetMax = Vector2.zero;
        dimRect.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.02f, 0.1f, 0.65f);
        return root;
    }

    private static Button MakeButton(RectTransform parent, string label, Color color, Vector2 pos, float width)
    {
        RectTransform r = Rect(parent, label + " Button");
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
        r.sizeDelta = new Vector2(width, 120f);
        r.anchoredPosition = pos;
        Image bg = Rounded(r, Color.Lerp(color, Color.black, 0.25f));   // Viền/đáy đậm
        RectTransform face = Fill(r, "Face", 0f, color);
        face.offsetMin = new Vector2(6f, 14f);                         // Mặt nút cao hơn đáy => nhìn "nổi"
        face.offsetMax = new Vector2(-6f, -6f);
        Text(face, label, 46f, Color.white, Vector2.zero, true).rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        var button = r.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => Sfx.Play(SfxType.Click));
        r.gameObject.AddComponent<ButtonBounce>();
        return button;
    }

    private static TextMeshProUGUI Text(RectTransform parent, string value, float size, Color color, Vector2 pos, bool outline)
    {
        RectTransform r = Rect(parent, "Text");
        bool top = pos.y < -1f && parent.name == "Body";
        r.anchorMin = r.anchorMax = top ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(900f, 120f);
        r.anchoredPosition = pos;
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        if (Toast.Font != null) t.font = Toast.Font;
        t.text = value;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        if (outline)
        {
            t.fontMaterial.EnableKeyword("OUTLINE_ON");
            t.outlineColor = CardEdge;
            t.outlineWidth = 0.2f;
        }
        return t;
    }

    private static Image Rounded(RectTransform r, Color color)
    {
        var img = r.gameObject.AddComponent<Image>();
        img.sprite = Toast.RoundSprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        return img;
    }

    private static RectTransform Fill(RectTransform parent, string name, float inset, Color color)
    {
        RectTransform r = Rect(parent, name);
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.one * inset; r.offsetMax = -Vector2.one * inset;
        Rounded(r, color);
        return r;
    }

    private static RectTransform Rect(Transform parent, string name)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.gameObject.layer = parent.gameObject.layer;
        r.SetParent(parent, false);
        return r;
    }
}
