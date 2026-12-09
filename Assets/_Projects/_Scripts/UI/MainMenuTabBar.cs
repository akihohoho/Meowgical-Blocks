using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DOEase = DG.Tweening.Ease;

public enum TabId { Shop, Rank, Home, Map, Collection }

public sealed class MainMenuTabBar : MonoBehaviour
{
    private readonly RectTransform[] pages = new RectTransform[5];
    private readonly CanvasGroup[] pageGroups = new CanvasGroup[5];
    private readonly RectTransform[] targets = new RectTransform[5];
    private readonly Sprite[] art = new Sprite[5];
    private readonly Image[] icons = new Image[5];
    private readonly TMP_Text[] labels = new TMP_Text[5];
    private readonly CanvasGroup[] seams = new CanvasGroup[4];
    private Image selectedArt, outgoingArt;
    private RectTransform activeTile;
    private float duration, incomingAlpha;
    private TabId current = TabId.Home;
    private TabId? queued;
    private Sequence transition;

    internal static MainMenuTabBar Bind(Transform home)
    {
        Transform room = home.Find("Room");
        Transform bar = home.Find("Bottom/Thanh_tab");
        if (room == null || room.childCount < 2 || bar == null || !bar.TryGetComponent(out Image barImage))
            return null;

        var tabs = home.gameObject.AddComponent<MainMenuTabBar>();
        tabs.Build(room, barImage);
        return tabs;
    }

    private void Build(Transform room, Image barImage)
    {
        TabBarConfig settings = Resources.Load<TabBarConfig>("TabBarConfig");
        duration = settings != null ? settings.transitionTime : 0.25f;
        incomingAlpha = settings != null ? settings.incomingAlpha : 0.8f;
        art[(int)TabId.Home] = barImage.sprite;
        foreach (TabId tab in new[] { TabId.Shop, TabId.Rank, TabId.Collection })
            art[(int)tab] = Resources.Load<Sprite>("UI/Tab" + tab);

        selectedArt = barImage;
        selectedArt.raycastTarget = false;
        var fadeRect = CreateStretch(barImage.transform, "Outgoing Tab Art");
        outgoingArt = fadeRect.gameObject.AddComponent<Image>();
        outgoingArt.preserveAspect = selectedArt.preserveAspect;
        outgoingArt.raycastTarget = false;
        outgoingArt.enabled = false;
        BuildMotionArt(barImage);

        int homeIndex = (int)TabId.Home;
        int sceneryCount = room.childCount;
        pages[homeIndex] = CreateStretch(room, "Home Tab Content");
        // The first Room child is the full-bleed wall and floor shared across tabs.
        for (int i = 1; i < sceneryCount; i++) room.GetChild(1).SetParent(pages[homeIndex], false);

        RectTransform content = CreateStretch(transform, "Tab Pages");
        content.SetSiblingIndex(room.GetSiblingIndex() + 1);
        for (int i = 0; i < pages.Length; i++)
        {
            var tab = (TabId)i;
            if (tab != TabId.Home && tab != TabId.Map)
                pages[i] = CreateStretch(content, tab + " Page");
            if (pages[i] != null)
            {
                pageGroups[i] = pages[i].gameObject.AddComponent<CanvasGroup>();
                pages[i].gameObject.SetActive(tab == TabId.Home);
            }

            var target = CreateStretch(barImage.transform, tab + " Tab");
            targets[i] = target;
            Image area = target.gameObject.AddComponent<Image>();
            area.color = Color.clear;
            Button button = target.gameObject.AddComponent<Button>();
            button.targetGraphic = area;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => Tap(tab));
        }
        LayoutTargets();
        LayoutMotion(homeIndex, homeIndex, 1f);
    }

    private void Tap(TabId tab)
    {
        if (transition != null)
        {
            queued = tab;
            return;
        }

        Sfx.Play(SfxType.Click);
        Haptics.Light();
        if (tab == TabId.Map)
        {
            if (activeTile != null)
            {
                RectTransform map = icons[(int)TabId.Map].rectTransform;
                map.DOKill(true);
                map.DOPunchRotation(new Vector3(0f, 0f, 8f), 0.24f, 6, 0.5f).SetUpdate(true);
            }
            Toast.Show("Coming soon");
            return;
        }
        if (tab == current)
        {
            var scroll = pages[(int)current].GetComponentInChildren<ScrollRect>();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            if (activeTile != null)
            {
                RectTransform icon = icons[(int)current].rectTransform;
                icon.DOKill(true);
                icon.DOPunchScale(Vector3.one * 0.12f, 0.19f, 6, 0.5f).SetUpdate(true);
            }
            return;
        }

        SwitchTo(tab);
    }

    private void SwitchTo(TabId tab)
    {
        int previous = (int)current;
        int next = (int)tab;
        RectTransform oldPage = pages[previous];
        RectTransform newPage = pages[next];
        float travel = ((RectTransform)transform).rect.width * (next > previous ? 1f : -1f);
        newPage.gameObject.SetActive(true);
        newPage.anchoredPosition = new Vector2(travel, 0f);
        pageGroups[next].alpha = incomingAlpha;
        pageGroups[previous].blocksRaycasts = pageGroups[next].blocksRaycasts = false;

        if (activeTile == null)
        {
            outgoingArt.sprite = selectedArt.sprite;
            outgoingArt.color = Color.white;
            outgoingArt.enabled = true;
            if (art[next] != null) selectedArt.sprite = art[next];
        }
        current = tab;
        LayoutTargets();

        transition = DOTween.Sequence().SetUpdate(true)
            .Join(newPage.DOAnchorPosX(0f, duration).SetEase(DOEase.OutQuad))
            .Join(oldPage.DOAnchorPosX(-travel, duration).SetEase(DOEase.OutQuad))
            .Join(pageGroups[next].DOFade(1f, duration));
        if (activeTile != null)
            transition.Join(DOVirtual.Float(0f, 1f, duration * 0.88f, t => LayoutMotion(previous, next, t))
                .SetEase(DOEase.Linear));
        else transition.Join(outgoingArt.DOFade(0f, duration));
        transition.OnComplete(() =>
            {
                transition = null;
                Settle();
                TabId? nextTap = queued;
                queued = null;
                if (nextTap.HasValue) Tap(nextTap.Value);
            });
    }

    internal void ShowHome()
    {
        transition?.Kill();
        transition = null;
        queued = null;
        current = TabId.Home;
        Settle();
        LayoutTargets();
    }

    private void Settle()
    {
        if (activeTile == null)
            selectedArt.sprite = art[(int)current] != null ? art[(int)current] : art[(int)TabId.Home];
        else LayoutMotion((int)current, (int)current, 1f);
        outgoingArt.enabled = false;
        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] == null) continue;
            bool isVisible = i == (int)current;
            pages[i].anchoredPosition = Vector2.zero;
            pages[i].gameObject.SetActive(isVisible);
            pageGroups[i].alpha = 1f;
            pageGroups[i].blocksRaycasts = isVisible;
        }
    }

    private void BuildMotionArt(Image bar)
    {
        Texture2D atlas = Resources.Load<Texture2D>("UI/TabMotion");
        if (atlas == null || atlas.width != 1080 || atlas.height != 624) return;
        bar.sprite = Slice(atlas, 0, 0, 360, 104);
        for (int i = 0; i < seams.Length; i++)
        {
            RectTransform line = CreateStretch(bar.transform, "Tab Seam");
            seams[i] = line.gameObject.AddComponent<CanvasGroup>();
            seams[i].blocksRaycasts = false;
            Image shadow = AddArt(line, "Shadow", null);
            shadow.color = new Color32(122, 91, 210, 255);
            shadow.rectTransform.anchorMax = new Vector2(0.6f, 1f);
            Image shine = AddArt(line, "Highlight", null);
            shine.color = new Color32(185, 166, 245, 255);
            shine.rectTransform.anchorMin = new Vector2(0.6f, 0f);
        }
        activeTile = AddArt(bar.transform, "Sliding Active Tab", Slice(atlas, 0, 104, 96, 104)).rectTransform;
        for (int i = 0; i < icons.Length; i++)
        {
            string name = ((TabId)i).ToString();
            icons[i] = AddArt(bar.transform, name + " Icon", Slice(atlas, 100 + i * 46, 106, 44, 38));
            icons[i].preserveAspect = true;
            var label = CreateStretch(bar.transform, name + " Label").gameObject.AddComponent<TextMeshProUGUI>();
            label.font = Toast.Font;
            label.fontSharedMaterial = Toast.FontMaterial;
            label.text = name;
            label.fontSize = 36f;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            labels[i] = label;
        }
    }

    private void LayoutMotion(int oldTab, int newTab, float t)
    {
        if (activeTile == null) return;
        float slide = Ease.OutQuad(t);
        float tileX = Mathf.LerpUnclamped(66f * oldTab, 66f * newTab, Ease.OutBack(t, 1.2f));
        SetArtRect(activeTile, tileX, 0f, 96f, 104f);
        for (int i = 0; i < icons.Length; i++)
        {
            float fromWidth = i == oldTab ? 96f : 66f;
            float toWidth = i == newTab ? 96f : 66f;
            float from = ColumnLeft(i, oldTab) + fromWidth * 0.5f;
            float to = ColumnLeft(i, newTab) + toWidth * 0.5f;
            float x = Mathf.Lerp(from, to, slide);
            float lift = i == newTab ? Ease.OutBack(t, 1.2f) : 0f;
            if (i == oldTab && i != newTab) lift = 1f - Ease.OutQuad(Mathf.Clamp01(t * 1.22f));
            if (oldTab == newTab && i == newTab) lift = 1f;
            float size = Mathf.LerpUnclamped(0.78f, 0.9f, lift);
            float centerY = Mathf.LerpUnclamped(56f, 34f, lift);
            SetArtRect(icons[i].rectTransform, x - 22f * size, centerY - 19f * size, 44f * size, 38f * size);
            float labelIn = Mathf.Clamp01((t - 0.36f) / 0.64f);
            float alpha = i == newTab ? labelIn : i == oldTab ? Mathf.Clamp01(1f - t * 2.2f) : 0f;
            if (i == newTab && oldTab == newTab) alpha = 1f;
            labels[i].alpha = alpha;
            SetArtRect(labels[i].rectTransform, x - 47f, 51f + (i == newTab ? 4f * (1f - alpha) : 0f), 94f, 18f);
        }
        for (int i = 0; i < seams.Length; i++)
        {
            float x = Mathf.Lerp(ColumnLeft(i + 1, oldTab), ColumnLeft(i + 1, newTab), slide);
            float before = oldTab == i || oldTab == i + 1 ? 0f : 1f;
            float after = newTab == i || newTab == i + 1 ? 0f : 1f;
            seams[i].alpha = Mathf.Lerp(before, after, slide);
            SetArtRect((RectTransform)seams[i].transform, x - 2.5f, 26f, 5f, 78f);
        }
    }

    private static float ColumnLeft(int i, int active) => 66f * i + (i > active ? 30f : 0f);

    private static void SetArtRect(RectTransform rect, float x, float top, float width, float height)
    {
        rect.anchorMin = new Vector2(x / 360f, 1f - (top + height) / 104f);
        rect.anchorMax = new Vector2((x + width) / 360f, 1f - top / 104f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Sprite Slice(Texture2D texture, int x, int top, int width, int height) =>
        Sprite.Create(texture, new Rect(x * 3, texture.height - (top + height) * 3, width * 3, height * 3),
            new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);

    private static Image AddArt(Transform parent, string name, Sprite sprite)
    {
        Image image = CreateStretch(parent, name).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private void LayoutTargets()
    {
        float left = 0f;
        for (int i = 0; i < targets.Length; i++)
        {
            float width = (i == (int)current ? 96f : 66f) / 360f;
            targets[i].anchorMin = new Vector2(left, 0f);
            targets[i].anchorMax = new Vector2(left + width, 1f);
            left += width;
        }
    }

    private void OnDisable()
    {
        if (selectedArt != null) ShowHome();
    }

    private static RectTransform CreateStretch(Transform parent, string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
}
