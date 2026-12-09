using UnityEngine;

// Mọi thông số hiệu ứng gom vào 1 file để chỉnh trong Inspector.
// Tạo asset: chuột phải trong Project > Create > Meowgical > Effects Config, đặt tên "EffectsConfig" và để trong thư mục Resources.
// Không có asset thì dùng giá trị mặc định bên dưới.
// Khoảng cách tính theo ô (1 = 1 ô lưới), thời gian tính bằng giây.
[CreateAssetMenu(menuName = "Meowgical/Effects Config", fileName = "EffectsConfig")]
public class EffectsConfig : ScriptableObject
{
    [Header("Block - nhấc lên")]
    public float liftScale = 1.09f;
    public float liftTime = 0.1f;
    public float liftHeight = 0.1f;         // ~4px Figma
    public float shadowAlpha = 0.45f;

    [Header("Block - kéo")]
    [Range(0.05f, 1f)] public float followLerp = 0.35f;   // Mỗi khung hình (60fps) đi được bao nhiêu phần quãng còn lại

    [Header("Block - thả")]
    public Vector2 dropSquash = new Vector2(1.14f, 0.86f);
    public Vector2 dropStretch = new Vector2(0.94f, 1.07f);
    public float dropTime = 0.28f;
    public int dustMin = 4, dustMax = 6;

    [Header("Block - va chạm")]
    public float bumpSquash = 0.88f;
    public float bumpDistance = 0.15f;      // ~6px Figma
    public float bumpTime = 0.2f;
    public int bumpStars = 3;
    public float bumpCooldown = 0.2f;

    [Header("Block - vào cửa")]
    public float eatStretch = 1.1f;
    public float eatTime = 0.25f;
    public float eatEndScale = 0.6f;

    [Header("Block - nghỉ")]
    public float breatheAmount = 0.015f;
    public float breathePeriod = 2f;

    [Header("Block - sống động")]
    public float leanAngle = 7f;            // Kéo nhanh thì khối nghiêng theo hướng đi tối đa bao nhiêu độ
    public float moveStretch = 0.08f;       // Kéo nhanh thì khối dài ra theo hướng đi bao nhiêu
    public Vector2 idleHopWait = new Vector2(4f, 9f);   // Khối nằm yên thỉnh thoảng nhún "dẻo" 1 cái
    public float idleHop = 0.05f;

    [Header("Cửa")]
    public Vector2 blinkWait = new Vector2(3f, 6f);
    public float doorGlowTime = 0.15f;
    public int hearts = 3;
    public float wrongShakeAngle = 8f;
    public float wrongTime = 0.3f;
    public float screenShake = 0.05f;       // ~3px
    public float screenShakeTime = 0.15f;

    [Header("Booster")]
    public float buttonPunch = 0.15f;       // Nút booster phình thêm bao nhiêu khi bấm
    public float wandSpiralTime = 0.45f;    // Sao xoáy vào khối trong bao lâu
    public int wandStars = 8;
    public float shuffleSpinTime = 0.4f;    // Khối xoay 1 vòng khi xáo
    public float shuffleScale = 0.9f;       // Khối thu nhỏ còn bao nhiêu lúc bay
    public float magnetTrailTime = 0.3f;    // Vệt gió phía sau khối bị hút

    [Header("HUD")]
    public float timerPunch = 1.2f;         // Sắp hết giờ: số phình lên bao nhiêu mỗi giây
    public Color frozenColor = new Color(0.45f, 0.8f, 1f);   // Đồng hồ bị đóng băng (Hourglass): xanh băng
    public float frozenPulse = 1.06f;       // Lúc đóng băng đồng hồ phập phồng nhẹ bao nhiêu

    private static EffectsConfig current;
    public static EffectsConfig Current
    {
        get
        {
            if (current == null)
            {
                current = Resources.Load<EffectsConfig>("EffectsConfig");
                if (current == null) current = CreateInstance<EffectsConfig>();
            }
            return current;
        }
    }
}
