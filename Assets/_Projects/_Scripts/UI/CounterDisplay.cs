using System.Collections.Generic;
using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Gắn lên ô đếm xu / ô đếm tim (ở HUD và Main Menu).
// Tự hiện số xu (Wallet) hoặc số tim (Lives) và cập nhật mỗi khi số đó đổi.
// Nút "+" bên phải: ô tim => hỏi mua đầy tim, ô xu => tạm báo "sắp có".
// Nối sẵn bằng Tools > Meowgical > Setup Coins and Lives
public class CounterDisplay : MonoBehaviour
{
    public enum Kind { Coins, Lives }

    [SerializeField] private Kind kind;
    [SerializeField] private TMP_Text number;     // Chữ số nằm giữa ô
    [SerializeField] private Button plusButton;   // Vùng bấm trên nút "+"

    // Các ô xu đang có trong scene, để xu bay (CoinFly) biết bay về đâu
    private static readonly List<CounterDisplay> coinCounters = new List<CounterDisplay>();

    private float nextCheck;   // Ô tim: lâu lâu đọc lại số tim (tim tự hồi theo thời gian)

    private void Awake()
    {
        if (plusButton != null) plusButton.onClick.AddListener(OnPlus);
    }

    private void OnEnable()
    {
        if (kind == Kind.Coins)
        {
            Wallet.OnChanged += Show;
            coinCounters.Add(this);
            Show(Wallet.Coins);
        }
        else
        {
            Lives.OnChanged += Show;
            Show(Lives.Count);
        }
    }

    private void OnDisable()
    {
        Wallet.OnChanged -= Show;
        Lives.OnChanged -= Show;
        coinCounters.Remove(this);
    }

    private void Update()
    {
        if (kind != Kind.Lives || Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 1f;
        Show(Lives.Count);   // Đọc Count sẽ tự cộng tim đã hồi
    }

    private void Show(int value)
    {
        if (number == null) return;
        number.text = value.ToString("#,0", CultureInfo.InvariantCulture);   // 5450 => "5,450"
    }

    // Nảy nhẹ khi có xu bay tới
    public void Punch()
    {
        transform.DOKill(true);
        transform.DOPunchScale(Vector3.one * 0.12f, 0.2f, 6, 0.6f).SetUpdate(true);
    }

    // Ô xu đang hiện trên màn hình (null nếu không có)
    public static CounterDisplay ActiveCoinCounter
    {
        get
        {
            foreach (CounterDisplay c in coinCounters)
                if (c.isActiveAndEnabled) return c;
            return null;
        }
    }

    private void OnPlus()
    {
        Sfx.Play(SfxType.Click);
        if (kind == Kind.Lives) LivesPopup.ShowRefill();
        else Toast.Show("Shop coming soon!");
    }
}
