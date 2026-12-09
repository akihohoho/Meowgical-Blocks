using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class BoardTutorialHint : MonoBehaviour
{
    private const float Height = 124f;
    private const float Gap = 28f;
    internal const float Clearance = Height + Gap + 16f;

    private RectTransform frame;
    private RectTransform parent;
    private Canvas canvas;
    private CanvasGroup group;
    private TextMeshProUGUI label;
    private BoardCameraFitter board;
    private Sequence animationSequence;
    private Vector2 fittedSize;

    internal static BoardTutorialHint Create(RectTransform parent, TextMeshProUGUI textStyle)
    {
        var go = new GameObject("Board Tutorial Hint", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        go.layer = parent.gameObject.layer;
        go.SetActive(false);
        var hint = go.AddComponent<BoardTutorialHint>();
        hint.Build(parent, textStyle);
        return hint;
    }

    private void Build(RectTransform container, TextMeshProUGUI textStyle)
    {
        parent = container;
        canvas = parent.GetComponentInParent<Canvas>().rootCanvas;
        board = FindFirstObjectByType<BoardCameraFitter>();
        frame = (RectTransform)transform;
        frame.SetParent(parent, false);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);
        group = GetComponent<CanvasGroup>();
        group.interactable = group.blocksRaycasts = false;
        SetRoundedImage(GetComponent<Image>(), new Color32(108, 79, 177, 255));

        RectTransform face = Child(frame, "Face", 5);
        SetRoundedImage(face.gameObject.AddComponent<Image>(), new Color32(255, 243, 226, 255));
        label = Child(face, "Message", 12).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = textStyle.font;
        label.fontSharedMaterial = textStyle.fontSharedMaterial;
        label.color = new Color32(61, 39, 102, 255);
        label.fontSize = 43f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 32f;
        label.fontSizeMax = 43f;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }

    internal void Show(string message, float holdTime = 0f)
    {
        if (!PlaceNearBoard()) return;
        animationSequence?.Kill();
        label.text = message;
        group.alpha = 0f;
        frame.SetAsLastSibling();
        gameObject.SetActive(true);
        animationSequence = DOTween.Sequence().SetUpdate(true).Append(group.DOFade(1f, 0.18f));
        if (holdTime > 0f)
            animationSequence.AppendInterval(holdTime).Append(group.DOFade(0f, 0.18f))
                .OnComplete(() => gameObject.SetActive(false));
    }

    internal void Hide()
    {
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        animationSequence?.Kill();
        animationSequence = null;
    }

    private void LateUpdate()
    {
        if (parent.rect.size != fittedSize) PlaceNearBoard();
    }

    private bool PlaceNearBoard()
    {
        if (board == null || !board.TryGetBoardBottom(out Vector2 boardBottom)) return false;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, boardBottom, uiCamera, out Vector2 local))
            return false;

        fittedSize = parent.rect.size;
        float width = Mathf.Min(860f, fittedSize.x - 64f);
        frame.sizeDelta = new Vector2(width, Height);
        frame.localPosition = new Vector3(parent.rect.center.x, local.y - Gap - Height * 0.5f, 0f);
        return true;
    }

    private static RectTransform Child(RectTransform root, string name, float inset)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = root.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(root, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * inset;
        rect.offsetMax = -Vector2.one * inset;
        return rect;
    }

    private static void SetRoundedImage(Image image, Color color)
    {
        image.sprite = Toast.RoundSprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1.5f;
        image.color = color;
        image.raycastTarget = false;
    }
}
