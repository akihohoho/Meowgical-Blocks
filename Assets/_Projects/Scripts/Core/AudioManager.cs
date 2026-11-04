using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [SerializeField] private InputHandler inputHandler;
    [SerializeField] private GameManager gameManager;

    [Header("Sources")]
    [SerializeField] private AudioSource bgmSource; 
    [SerializeField] private AudioSource sfxSource;

    [Header("Clips")]
    [SerializeField] private AudioClip bgm;
    [SerializeField] private AudioClip click;
    [SerializeField] private AudioClip pick;
    [SerializeField] private AudioClip move;
    [SerializeField] private AudioClip eat;
    [SerializeField] private AudioClip win;
    [SerializeField] private AudioClip lose;

    private void Start()
    {
        bgmSource.clip = bgm;
        bgmSource.loop = true;
        bgmSource.Play();
    }

    private void OnEnable()
    {
        inputHandler.OnPress += HandlePress;
        BlockInstance.OnMoved += HandleMove;
        BlockEaterEffects.OnBlockEaten += HandleEat;
        gameManager.OnGameEnd += HandleGameEnd;
    }

    private void OnDisable()
    {
        inputHandler.OnPress -= HandlePress;
        BlockInstance.OnMoved -= HandleMove;
        BlockEaterEffects.OnBlockEaten -= HandleEat;
        gameManager.OnGameEnd -= HandleGameEnd;
    }

    private void HandlePress(Vector2 pos)
    {
        sfxSource.PlayOneShot(pick);
    }

    private void HandleMove()
    {
        sfxSource.PlayOneShot(move, 0.6f);
    }

    private void HandleEat()
    {
        sfxSource.PlayOneShot(eat);
    }

    private void HandleGameEnd(bool won)
    {
        sfxSource.PlayOneShot(won ? win : lose);
    }

    // Gắn vào On Click của mọi nút UI
    public void PlayClick()
    {
        sfxSource.PlayOneShot(click);
    }
}