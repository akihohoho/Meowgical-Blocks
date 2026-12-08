using System;
using UnityEngine;

public class BlockEaterEffects : MonoBehaviour
{
    [SerializeField] private float duration = 2f;

    [SerializeField]private bool isPlaying = false;
    
    public static event Action OnBlockEaten;
    public static event Action<Vector2> OnEnterDoor;  
    
    private float timer = 0;
    private Vector3 startScale;

    private void Update()
    {
        if (!isPlaying) return;

        timer += Time.deltaTime;
        float t = timer / duration;

        transform.localScale = startScale * (1f - t);

        if (t >= 1)
        {
            isPlaying = false;
            GetComponent<BlockInstance>().Deactivate();
            OnBlockEaten?.Invoke();;
        }
    }

    public void Play()
    {
        // Tắt Collide của các obj con trong blocks
        foreach (Collider2D blockCollide in GetComponentsInChildren<Collider2D>())
        {
            blockCollide.enabled = false;
        }

        startScale = transform.localScale;
        timer = 0f;
        isPlaying = true;
        
        OnEnterDoor?.Invoke(transform.position);
    }
}
