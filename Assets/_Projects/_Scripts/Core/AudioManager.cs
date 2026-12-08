using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class AudioManager : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;

    [Header("Pool")]
    [SerializeField] private AudioSource sfxSource;   // dùng làm mẫu (mixer group); không phát trực tiếp nữa
    [SerializeField] private int poolSize = 8;

    [Header("Clips")]
    [SerializeField] private AudioClip click;          // nút UI
    [SerializeField] private AudioClip tap;            // chạm chỗ trống
    [SerializeField] private AudioClip pick;           // nhấc block
    [SerializeField] private AudioClip[] moveVariants; // block_move_01..05
    [SerializeField] private AudioClip blocked;        // đi vào tường
    [SerializeField] private AudioClip eat;
    [SerializeField] private AudioClip tick;           // 10 giây cuối
    [SerializeField] private AudioClip win;
    [SerializeField] private AudioClip lose;

    [Header("FMOD SFX")]
    [SerializeField] private FMODUnity.EventReference meow;

    [Header("Logic")]
    [SerializeField] private float panAmount = 0.8f;     // 1 = sang hẳn một tai; 0.8 cho dễ nghe hơn
    [SerializeField] private float moveMinGap = 0.09f;   // kéo nhanh qua nhiều ô trong 1 frame thì không phát dồn
    [SerializeField] private float moveVolume = 0.35f;   // tiếng đi lặp rất nhiều nên để nhỏ
    [SerializeField] private float blockedCooldown = 0.25f;
    [SerializeField] private int tickFrom = 10;

    // Thang ngũ cung (nửa cung): đi liền nhiều ô thì tiếng move cao dần như chơi đàn, thả tay thì về đầu
    private static readonly int[] Scale = { 0, 1, 2, 3, 4 };   // tăng nhẹ, tối đa 4 nửa cung để không chói

    private AudioSource[] pool;
    private int next;
    private int chain;              // số ô đã đi trong lần kéo hiện tại
    private float lastMoveTime;
    private float nextBlockedTime;
    private int lastTickSec = -1;
    private bool liftedThisFrame;
    private readonly List<RaycastResult> hits = new List<RaycastResult>();

    private void Awake()
    {
        pool = new AudioSource[poolSize];
        for (int i = 0; i < poolSize; i++)
        {
            var go = new GameObject("SFX " + i);
            go.transform.SetParent(transform);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;
            pool[i] = s;
        }
    }

    private void OnEnable()
    {
        BlockInstance.OnLifted += HandleLifted;
        BlockInstance.OnMoved += HandleMove;
        DragController.OnBlocked += HandleBlocked;
        BlockEaterEffects.OnEnterDoor += HandleEnterDoor;
        BlockEaterEffects.OnBlockEaten += HandleEaten;
        gameManager.OnTimeChanged += HandleTime;
        gameManager.OnLevelStart += HandleLevelStart;
        gameManager.OnGameEnd += HandleGameEnd;
    }

    private void OnDisable()
    {
        BlockInstance.OnLifted -= HandleLifted;
        BlockInstance.OnMoved -= HandleMove;
        DragController.OnBlocked -= HandleBlocked;
        BlockEaterEffects.OnEnterDoor -= HandleEnterDoor;
        BlockEaterEffects.OnBlockEaten -= HandleEaten;
        gameManager.OnTimeChanged -= HandleTime;
        gameManager.OnLevelStart -= HandleLevelStart;
        gameManager.OnGameEnd -= HandleGameEnd;
    }

    // Phát 1 tiếng trên AudioSource kế tiếp trong pool, mỗi tiếng có pan/pitch riêng
    private void Play(AudioClip clip, float volume, float pan = 0f, float pitch = 1f)
    {
        if (clip == null) return;
        AudioSource s = pool[next];
        next = (next + 1) % pool.Length;
        s.clip = clip;
        s.volume = volume;
        s.panStereo = pan;
        s.pitch = pitch;
        s.Play();
    }

    // Vị trí trên màn hình -> pan: mép trái = -1, giữa = 0, mép phải = +1
    private float PanOf(Vector2 worldPos)
    {
        float x = Camera.main.WorldToViewportPoint(worldPos).x;
        return Mathf.Clamp(x * 2f - 1f, -1f, 1f) * panAmount;
    }

    // ----- Chạm màn hình -----
    // LateUpdate chạy sau mọi Update, lúc này đã biết lần chạm có nhấc block hay không
    private void LateUpdate()
    {
        bool pressed = Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
        if (pressed && !liftedThisFrame && !IsOverButton(Pointer.current.position.ReadValue()))
            Play(tap, 0.5f);
        liftedThisFrame = false;
    }

    // Thứ nằm trên cùng dưới ngón tay là nút (Button/Toggle...) thì để nút tự phát click
    private bool IsOverButton(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        var data = new PointerEventData(EventSystem.current) { position = screenPos };
        hits.Clear();
        EventSystem.current.RaycastAll(data, hits);
        return hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Selectable>() != null;
    }

    private void HandleLifted()
    {
        liftedThisFrame = true;
        chain = 0;                      // lần kéo mới thì chuỗi bước về đầu
        Play(pick, 0.8f);
    }

    // ----- Kéo block -----
    private void HandleMove(Vector2 pos)
    {
        int semis = Scale[Mathf.Min(chain, Scale.Length - 1)];
        chain++;
        if (moveVariants == null || moveVariants.Length == 0) return; // chưa gán file thì bỏ qua, không làm hỏng việc kéo block
        if (Time.unscaledTime - lastMoveTime < moveMinGap) return;   // giới hạn số tiếng move
        lastMoveTime = Time.unscaledTime;

        float pitch = Mathf.Pow(2f, semis / 12f) * Random.Range(0.98f, 1.02f);
        AudioClip clip = moveVariants[Random.Range(0, moveVariants.Length)];
        Play(clip, moveVolume, PanOf(pos), pitch);
    }

    private void HandleBlocked(Vector2 pos)
    {
        if (Time.unscaledTime < nextBlockedTime) return;
        nextBlockedTime = Time.unscaledTime + blockedCooldown;
        Play(blocked, 0.6f, PanOf(pos));
    }

    // ----- Cửa -----
    private void HandleEnterDoor(Vector2 pos) => Play(eat, 0.7f, PanOf(pos));   // ngay lúc chạm cửa
    private void HandleEaten() => FMODUnity.RuntimeManager.PlayOneShot(meow);  // mèo kêu khi ăn xong

    // ----- Đồng hồ -----
    private void HandleLevelStart() => lastTickSec = -1;

    private void HandleTime(float time)
    {
        int sec = Mathf.CeilToInt(time);
        if (sec > tickFrom || sec <= 0 || sec == lastTickSec) return;
        lastTickSec = sec;
        Play(tick, 0.7f);
    }

    private void HandleGameEnd(bool won) => Play(won ? win : lose, 1f);

    // Gắn vào On Click của mọi nút UI
    public void PlayClick() => Play(click, 1f);
}