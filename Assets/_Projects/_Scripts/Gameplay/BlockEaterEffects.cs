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

    // door: cửa sẽ ăn khối. Bỏ trống thì tự tìm cửa khối đang chạm (booster Magnet truyền cửa vào vì khối không đứng ở cửa)
    public void Play(DoorInstance door = null)
    {
        // Tắt Collide của các obj con trong blocks
        foreach (Collider2D blockCollide in GetComponentsInChildren<Collider2D>())
        {
            blockCollide.enabled = false;
        }

        // Normal blocks reach the door lip before playing the arrival effects.
        BlockInstance block = GetComponent<BlockInstance>();
        if (door == null) door = FindDoor(block);
        if (block.Feel != null && door != null)
        {
            DoorFeel doorFeel = door.GetComponent<DoorFeel>();
            block.Feel.PlayEat(door,
                onDone: () =>
                {
                    block.Deactivate();
                    OnBlockEaten?.Invoke();
                },
                onArrive: () =>
                {
                    OnEnterDoor?.Invoke(door.MouthPosition);
                    if (doorFeel != null) doorFeel.Happy(ateBlock: true);
                    Haptics.Light();
                });   // Mèo vui khi khối thật sự tới cửa
            return;
        }

        // Không có thì thu nhỏ dần như cũ
        OnEnterDoor?.Invoke(transform.position);
        startScale = transform.localScale;
        timer = 0f;
        isPlaying = true;
    }

    // Cửa mà block đang chạm vào (block đã bước vào ô cửa)
    public static DoorInstance FindDoor(BlockInstance block)
    {
        DoorManager doors = FindAnyObjectByType<DoorManager>();
        if (doors == null) return null;
        foreach (Vector2Int c in block.GetOccupiedCells())
        {
            DoorInstance door = doors.FindDoorAt(c);
            if (door != null) return door;
        }
        return null;
    }

}
