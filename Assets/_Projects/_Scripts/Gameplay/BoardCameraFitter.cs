using System.Collections;
using UnityEngine;

// Camera tự canh theo cỡ board:
// - Board (gồm khung, cửa, tai mèo) luôn nằm giữa vùng trống giữa HUD trên và hàng booster dưới.
// - Board to quá không lọt vùng đó thì camera lùi ra xa (tăng orthographicSize) cho vừa.
// - Board nhỏ thì giữ nguyên độ zoom gốc (không phóng to thêm), chỉ canh giữa.
// LevelManager gọi Fit() sau khi spawn xong level.
[RequireComponent(typeof(Camera))]
public class BoardCameraFitter : MonoBehaviour
{
    [Header("Thứ cần nằm trong khung hình")]
    [SerializeField] private Transform[] targets;          // boardContainer, doorContainer

    [Header("Vùng trống trên màn hình (lấy theo UI)")]
    [SerializeField] private RectTransform topLimit;       // Mép dưới của UI này là giới hạn trên (vd ô coin)
    [SerializeField] private RectTransform bottomLimit;    // Mép trên của UI này là giới hạn dưới (vd 1 nút booster)
    [SerializeField] private float edgePadding = 8f;       // Chừa thêm (px màn hình) ở mỗi phía
    [Range(0f, 0.2f)]
    [SerializeField] private float sideMargin = 0.02f;     // Lề trái/phải, theo bề ngang màn hình

    [Header("Zoom")]
    [SerializeField] private bool zoomInSmallBoards = false; // Bật: board nhỏ cũng phóng to cho đầy vùng trống

    private Camera cam;
    private float baseSize;
    private Vector3 basePos;
    private Bounds fittedBounds;
    private bool hasFittedBounds;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        baseSize = cam.orthographicSize;
        basePos = transform.position;
    }

    public void Fit(float tutorialClearance = 0f)
    {
        // Capture the board before LevelIntro scales the tiles and doors.
        hasFittedBounds = TryGetBounds(out fittedBounds);
        FitNow(tutorialClearance);
        // UI vừa bật có thể chưa dàn trang xong, canh lại thêm 1 lần ở frame sau cho chắc
        if (isActiveAndEnabled) StartCoroutine(FitNextFrame(tutorialClearance));
    }

    private IEnumerator FitNextFrame(float tutorialClearance)
    {
        yield return null;
        FitNow(tutorialClearance);
    }

    private void FitNow(float tutorialClearance)
    {
        if (!hasFittedBounds) return;
        Bounds bounds = fittedBounds;

        float w = Screen.width, h = Screen.height;
        float top = topLimit != null ? ScreenEdge(topLimit, false) : h;
        float bottom = bottomLimit != null ? ScreenEdge(bottomLimit, true) : 0f;
        top -= edgePadding;
        bottom += edgePadding;
        float left = w * sideMargin, right = w * (1f - sideMargin);
        if (top - bottom < 10f || right - left < 10f) return;   // UI chưa sẵn sàng

        // orthographicSize cần để bề ngang / bề dọc của board lọt vừa vùng trống
        float needW = bounds.size.x * h / (2f * (right - left));
        float needH = bounds.size.y * h / (2f * (top - bottom));
        float need = Mathf.Max(needW, needH);
        float size = zoomInSmallBoards ? need : Mathf.Max(baseSize, need);
        float centerY = (top + bottom) * 0.5f;
        if (tutorialClearance > 0f && topLimit != null && topLimit.GetComponentInParent<Canvas>() is Canvas ui)
        {
            float clearance = Mathf.Min(tutorialClearance * ui.rootCanvas.scaleFactor, (top - bottom) * 0.25f);
            float spare = top - bottom - bounds.size.y * h / (2f * size);
            if (spare < clearance)
            {
                float reservedBottom = bottom + clearance;
                float tutorialSize = bounds.size.y * h / (2f * (top - reservedBottom));
                size = Mathf.Max(size, tutorialSize);
                centerY = (top + reservedBottom) * 0.5f;
            }
            else
            {
                centerY += Mathf.Max(0, clearance - spare * 0.5f);
            }
        }
        cam.orthographicSize = size;

        // Dời camera để tâm board rơi đúng tâm vùng trống
        float unitPerPixel = 2f * size / h;
        Vector2 areaCenter = new Vector2((left + right) * 0.5f, centerY);
        Vector2 offset = (areaCenter - new Vector2(w, h) * 0.5f) * unitPerPixel;
        transform.position = new Vector3(bounds.center.x - offset.x, bounds.center.y - offset.y, basePos.z);
    }

    public bool TryGetBoardBottom(out Vector2 screenPoint)
    {
        screenPoint = default;
        if (!hasFittedBounds) return false;
        screenPoint = cam.WorldToScreenPoint(new Vector3(fittedBounds.center.x, fittedBounds.min.y, fittedBounds.center.z));
        return true;
    }

    // Gộp khung bao của mọi hình đang hiện trong các container
    private bool TryGetBounds(out Bounds bounds)
    {
        bounds = default;
        bool any = false;
        foreach (Transform t in targets)
        {
            if (t == null) continue;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
        }
        return any;
    }

    // Toạ độ y (px màn hình) của mép trên hoặc mép dưới một UI
    private static float ScreenEdge(RectTransform rt, bool topEdge)
    {
        Canvas canvas = rt.GetComponentInParent<Canvas>();
        Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector3[] corners = new Vector3[4];
        rt.GetWorldCorners(corners);   // 0: dưới trái, 1: trên trái
        Vector3 corner = topEdge ? corners[1] : corners[0];
        return RectTransformUtility.WorldToScreenPoint(uiCam, corner).y;
    }
}
