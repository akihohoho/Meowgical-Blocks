using DG.Tweening;
using TMPro;
using UnityEngine;

// Hướng dẫn Level 1: chân mèo kéo bóng mờ của 1 khối vào cửa cùng màu, lặp lại tới khi người chơi tự làm được.
//  - Người chơi nhấc khối: chân ẩn đi. Thả sớm thì chân hiện lại.
//  - Khối đầu tiên vào cửa: trả màn chơi về sáng bình thường.
// GameUI tự gắn script này lúc Awake.
public class Level1Tutorial : MonoBehaviour
{
    private GameManager gameManager;
    private LevelManager levelManager;
    private InputHandler input;
    private TutorialSpotlight spotlight;
    private BoardTutorialHint hint;
    private RectTransform gameplayLayer;
    private bool active;   // Đang hướng dẫn trong level này

    public void Init(GameManager gm, LevelManager lm, RectTransform gameplay, TextMeshProUGUI textStyle)
    {
        gameManager = gm;
        levelManager = lm;
        var guide = new GameObject("Level 1 Guide", typeof(RectTransform));
        guide.layer = gameplay.gameObject.layer;
        gameplayLayer = (RectTransform)guide.transform;
        gameplayLayer.SetParent(gameplay, false);
        Transform hud = gameplay.Find("HUD");
        if (hud != null) gameplayLayer.SetSiblingIndex(hud.GetSiblingIndex() + 1);
        gameplayLayer.anchorMin = Vector2.zero;
        gameplayLayer.anchorMax = Vector2.one;
        gameplayLayer.offsetMin = gameplayLayer.offsetMax = Vector2.zero;
        spotlight = guide.AddComponent<TutorialSpotlight>();
        hint = BoardTutorialHint.Create(gameplayLayer, textStyle);
        guide.SetActive(false);
        gameManager.OnLevelStart += HandleLevelStart;
        gameManager.OnGameEnd += HandleGameEnd;
        gameManager.OnLevelStop += Stop;
        BlockInstance.OnLifted += HandleLifted;
        BlockEaterEffects.OnEnterDoor += HandleEnterDoor;
        input = FindFirstObjectByType<InputHandler>();
        if (input != null) input.OnRelease += HandleRelease;
    }

    private void OnDestroy()
    {
        if (gameManager != null)
        {
            gameManager.OnLevelStart -= HandleLevelStart;
            gameManager.OnGameEnd -= HandleGameEnd;
            gameManager.OnLevelStop -= Stop;
        }
        BlockInstance.OnLifted -= HandleLifted;
        BlockEaterEffects.OnEnterDoor -= HandleEnterDoor;
        if (input != null) input.OnRelease -= HandleRelease;
    }

    internal static bool NeedsIntro(int level) => level == 1;

    private void HandleLevelStart()
    {
        Stop();
        if (!NeedsIntro(levelManager.CurrentLevelNumber)) return;
        active = true;
        ShowLater(1.2f);   // Đợi khối rơi xuống xong
    }

    private void HandleGameEnd(bool win) => Stop();

    // Người chơi đã cầm khối: ẩn chân
    private void HandleLifted()
    {
        if (!active) return;
        DOTween.Kill(this);
        TutorialPaw.Hide();
    }

    // Thả tay mà vẫn chưa xong: lát nữa chỉ lại
    private void HandleRelease(Vector2 pos)
    {
        if (active) ShowLater(0.65f);
    }

    // Khối đầu tiên vào cửa: xong hướng dẫn
    private void HandleEnterDoor(Vector2 pos)
    {
        if (!active) return;
        Stop();
    }

    private void ShowLater(float delay)
    {
        DOTween.Kill(this);
        DOVirtual.DelayedCall(delay, ShowDemo, false).SetTarget(this);
    }

    private void Stop()
    {
        active = false;
        DOTween.Kill(this);
        if (gameplayLayer != null && gameplayLayer.gameObject.activeSelf)
        {
            TutorialPaw.Hide();
            hint.Hide();
            gameplayLayer.gameObject.SetActive(false);
        }
    }

    // Tìm 1 cặp khối - cửa cùng màu rồi cho chân mèo kéo mẫu
    private void ShowDemo()
    {
        if (!active || !gameManager.IsPlaying) return;
        DoorManager doors = FindFirstObjectByType<DoorManager>();
        if (doors == null) return;

        foreach (BlockInstance block in FindObjectsByType<BlockInstance>(FindObjectsSortMode.None))
        {
            BlockMechanic m = block.GetComponent<BlockMechanic>();
            if (m != null && !m.CanMove) continue;
            foreach (DoorInstance door in doors.Doors)
            {
                if (door.ColorType != block.ColorType ||
                    door.TryGetComponent(out DoorMechanic mechanic) && mechanic.IsFrozen) continue;

                if (MechanicVisual.FindBlockMesh(block) is not SpriteRenderer mesh) continue;
                Transform cat = door.transform.Find("Cat");
                Vector3 doorPos = cat != null ? cat.position : door.transform.position;
                SpriteRenderer[] doorRenderers = cat != null
                    ? cat.GetComponentsInChildren<SpriteRenderer>(true)
                    : door.GetComponentsInChildren<SpriteRenderer>(true);
                gameplayLayer.gameObject.SetActive(true);
                spotlight.Focus(block.GetComponentsInChildren<SpriteRenderer>(), doorRenderers);
                if (!hint.gameObject.activeSelf)
                    hint.Show("Drag this block to the cat door\nof the same color.");

                // Kích thước khối trên màn hình (pixel) để bóng mờ to đúng bằng khối
                Bounds b = mesh.bounds;
                Vector2 size = TutorialPaw.WorldToScreen(b.max) - TutorialPaw.WorldToScreen(b.min);
                Sprite sprite = mesh.sprite;

                Vector2 center = TutorialPaw.WorldToScreen(b.center);
                Vector3 grip = block.transform.TransformPoint(MechanicVisual.CenterCellPosition(block));
                Vector2 from = TutorialPaw.WorldToScreen(grip);
                TutorialPaw.DragDemo(from, TutorialPaw.WorldToScreen(doorPos), sprite, size, center - from, gameplayLayer);
                return;
            }
        }
        Stop();
    }
}
