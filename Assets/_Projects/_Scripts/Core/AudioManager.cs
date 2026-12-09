using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 1 dòng trong bảng tiếng sự kiện: loại tiếng -> file + âm lượng
[System.Serializable]
public class SfxClip
{
    public SfxType type;
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 0.8f;
}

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

    [Header("Tiếng sự kiện (mechanic, booster, mua bán)")]
    [SerializeField] private SfxClip[] eventClips;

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
    private const float UiClickGain = 1.35f;

    private AudioSource[] pool;
    private int next;
    private int chain;              // số ô đã đi trong lần kéo hiện tại
    private float lastMoveTime;
    private float nextBlockedTime;
    private int lastTickSec = -1;
    private AudioClip tock;
    private int eatChain;
    private float lastEatTime = float.NegativeInfinity;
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

        tock = Resources.Load<AudioClip>("UI/TimerTock");
        // Clip kết quả (win/lose) để "Preload Audio Data" = tắt => lần đầu Play có thể bị im.
        // Nạp sẵn ngay lúc mở game cho chắc
        foreach (AudioClip c in new[] { win, lose, tick, tock, eat })
        {
            if (c != null && c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
        }
    }

    private void OnEnable()
    {
        Sfx.OnPlay += HandleSfx;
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
        Sfx.OnPlay -= HandleSfx;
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
        if (clip == null || !GameSettings.SoundOn) return;   // Tắt "Sound" trong Settings
        AudioSource s = pool[next];
        next = (next + 1) % pool.Length;
        s.Stop();
        s.volume = GameSettings.SfxVolume;
        s.panStereo = pan;
        s.pitch = pitch;
        s.PlayOneShot(clip, volume);
    }

    // Vị trí trên màn hình -> pan: mép trái = -1, giữa = 0, mép phải = +1
    private float PanOf(Vector2 worldPos)
    {
        float x = Camera.main.WorldToViewportPoint(worldPos).x;
        return Mathf.Clamp(x * 2f - 1f, -1f, 1f) * panAmount;
    }

    // ----- Tiếng sự kiện: tìm dòng đúng loại trong bảng rồi phát, lệch trái/phải theo vị trí -----
    private void HandleSfx(SfxType type, Vector2 pos)
    {
        if (eventClips == null) return;

        // Lớp ngoài của khối Layer bị ăn: giống ăn khối thường => sau tiếng ăn có tiếng mèo kêu
        if (type == SfxType.LayerPeel) Invoke(nameof(HandleEaten), 0.3f);

        foreach (SfxClip e in eventClips)
        {
            if (e.type != type) continue;
            float gain = type switch
            {
                SfxType.Click => UiClickGain,
                SfxType.IceCrack or SfxType.IceBreak or SfxType.LockTick or SfxType.Unlock
                    or SfxType.KeyCollect or SfxType.LayerPeel or SfxType.WrongDoor => 1.25f,
                _ => 1f
            };
            float volume = e.volume * gain;
            Play(e.clip, volume, pos == Vector2.zero ? 0f : PanOf(pos));
            return;
        }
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
    private void HandleEnterDoor(Vector2 pos)
    {
        float now = Time.unscaledTime;
        eatChain = now - lastEatTime <= 1.2f ? Mathf.Min(eatChain + 1, Scale.Length - 1) : 0;
        lastEatTime = now;
        float pitch = Mathf.Pow(2f, Scale[eatChain] / 12f);
        Play(eat, 0.7f, PanOf(pos), pitch);
    }
    private void HandleEaten()   // mèo kêu khi ăn xong
    {
        if (!GameSettings.SoundOn || meow.IsNull) return;
        // Tạo instance thay cho PlayOneShot để đặt được âm lượng theo thanh trượt SFX; release để FMOD tự dọn khi kêu xong
        FMOD.Studio.EventInstance e = FMODUnity.RuntimeManager.CreateInstance(meow);
        e.setVolume(GameSettings.SfxVolume);
        e.start();
        e.release();
    }

    // ----- Đồng hồ -----
    private void HandleLevelStart()
    {
        lastTickSec = -1;
        eatChain = 0;
        lastEatTime = float.NegativeInfinity;
    }

    private void HandleTime(float time)
    {
        int sec = Mathf.CeilToInt(time);
        if (sec > tickFrom)
        {
            lastTickSec = -1;
            return;
        }
        if (sec <= 0 || sec == lastTickSec) return;
        lastTickSec = sec;
        bool tack = sec % 2 != 0;
        AudioClip beat = tack && tock != null ? tock : tick;
        Play(beat, sec <= 3 ? 1.1f : 1f, pitch: tack ? 0.94f : 1.02f);
    }

    // Thắng: chờ tiếng mèo kêu (FMOD) xong 1 nhịp rồi mới phát nhạc thắng, khỏi bị lấp tiếng
    private void HandleGameEnd(bool won)
    {
        if (won) Invoke(nameof(PlayWin), 0.35f);
        else Play(lose, 1f);
    }

    private void PlayWin() => Play(win, 1f);

    // Gắn vào On Click của mọi nút UI
    public void PlayClick() => Play(click, UiClickGain);
}
