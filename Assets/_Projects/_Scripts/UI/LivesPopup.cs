using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class LivesPopup
{
    private static readonly Color Ink = new Color32(61, 39, 102, 255);
    private static readonly Color PurpleStroke = new Color32(75, 47, 150, 255);

    public static void ShowRefill()
    {
        Sprite art = Resources.Load<Sprite>("UI/Potions");
        RectTransform card = MiniPopup.OpenArtwork(art, out Action<Action> dismiss);
        if (card == null) return;

        TextMeshProUGUI title = Label(card, "Title", 47, 43, 218, 39, 28, Color.white, PurpleStroke);
        TextMeshProUGUI count = Label(card, "Potion Count", 183, 162, 23, 24, 20,
            new Color32(255, 127, 156, 255), new Color32(194, 74, 106, 255));
        TextMeshProUGUI timer = Label(card, "Next Potion", 44, 193, 224, 24, 14, Ink);
        Label(card, "Refill Cost", 218, 234, 55, 31, 20, Color.white, new Color32(200, 106, 30, 255))
            .text = Lives.RefillPrice.ToString();

        var countdown = card.gameObject.AddComponent<PotionCountdown>();
        countdown.Init(title, count, timer);

        Hit(card, "Close", 260, 44, 36, 39, () => dismiss(null));
        Hit(card, "Ad +1", 28, 225, 127, 53, () => Toast.Show("Ads unavailable"));
        Hit(card, "Refill", 167, 225, 117, 53, () =>
        {
            if (Lives.IsFull)
            {
                Toast.Show("Your potions are full!");
                return;
            }
            if (!Lives.BuyRefill())
            {
                Sfx.Play(SfxType.BoosterDeny);
                Toast.Show("Not enough coins");
                return;
            }

            Sfx.Play(SfxType.Buy);
            dismiss(() => UnityEngine.Object.FindFirstObjectByType<MainMenuTabBar>()?.ShowHome());
        });
    }

    internal static void ShowRestartConfirmation(Action restart, Action cancel)
    {
        Sprite art = Resources.Load<Sprite>("UI/RestartConfirm");
        RectTransform card = MiniPopup.OpenArtwork(art, out Action<Action> dismiss);
        if (card == null)
        {
            MiniPopup.Show("Restart?", null, "Restarting costs 1 potion.", "Restart", restart, "Cancel", cancel);
            return;
        }

        Label(card, "Restart Label", 33, 230, 246, 44, 21, Color.white, new Color32(46, 154, 98, 255)).text = "Restart";
        Label(card, "Cancel Label", 33, 294, 246, 44, 21, Color.white, new Color32(44, 130, 201, 255)).text = "Cancel";
        Hit(card, "Restart", 33, 226, 246, 56, () => dismiss(restart));
        Hit(card, "Cancel", 33, 290, 246, 56, () => dismiss(cancel));
        Hit(card, "Close", 260, 44, 36, 39, () => dismiss(cancel));
    }

    private static void Hit(RectTransform parent, string name, int x, int y, int width, int height, Action action)
    {
        RectTransform rect = Place(parent, name, x, y, width, height);
        Image area = rect.gameObject.AddComponent<Image>();
        area.color = Color.clear;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = area;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() =>
        {
            Sfx.Play(SfxType.Click);
            action();
        });
    }

    private static TextMeshProUGUI Label(RectTransform parent, string name, int x, int y, int w, int h,
        int size, Color color, Color? outline = null)
    {
        var label = Place(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = Toast.Font;
        if (Toast.FontMaterial != null) label.fontSharedMaterial = Toast.FontMaterial;
        label.fontSize = size;
        label.color = color;
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        if (outline.HasValue)
        {
            label.fontMaterial.EnableKeyword("OUTLINE_ON");
            label.outlineColor = outline.Value;
            label.outlineWidth = 0.17f;
        }
        return label;
    }

    private static RectTransform Place(RectTransform parent, string name, int x, int y, int w, int h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    private sealed class PotionCountdown : MonoBehaviour
    {
        private TMP_Text title, count, timer;
        private float nextUpdate;
        private int lastCount = -1;

        internal void Init(TMP_Text titleText, TMP_Text countText, TMP_Text timerText)
        {
            title = titleText;
            count = countText;
            timer = timerText;
            Update();
        }

        private void Update()
        {
            if (timer == null || Time.unscaledTime < nextUpdate) return;
            nextUpdate = Time.unscaledTime + 0.25f;
            int remaining = Lives.Count;
            if (lastCount != remaining)
            {
                lastCount = remaining;
                title.text = remaining == 0 ? "Out of Potions" : $"Potions {remaining}/{Lives.Max}";
                count.text = remaining.ToString();
            }
            int seconds = Mathf.CeilToInt((float)Lives.TimeToNext.TotalSeconds);
            timer.text = remaining == Lives.Max ? "Potions full" : $"Next potion in {seconds / 60:00}:{seconds % 60:00}";
        }
    }
}
