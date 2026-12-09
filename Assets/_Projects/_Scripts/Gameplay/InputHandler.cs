using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputHandler : MonoBehaviour
{
    private GameInputActions gameInputActions;
    private Camera mainCamera;
    private bool pressState = false;

    //Event Action
    public event Action<Vector2> OnPress;
    public event Action<Vector2> OnRelease;
    public event Action<Vector2> OnHold;

    private Vector2 startPos = Vector2.zero;
    private Vector2 lastPos = Vector2.zero;

    private void Awake()
    {
        gameInputActions = new GameInputActions();
        mainCamera = Camera.main;

        gameInputActions.Gameplay.Touch.started += OnStartPress;
        gameInputActions.Gameplay.Touch.canceled += OnCanceledPress;
    }

    private void Update()
    {
        if (pressState)
        {
            lastPos = PointerToWorld();
            OnHold?.Invoke(lastPos);
        }
        //Debug.Log("Vị trí hiện tại: " + updatePos);
    }

    private void OnEnable()
    {
        if (gameInputActions == null) return;
        gameInputActions.Enable();
    }

    private void OnDisable()
    {
        if (gameInputActions == null) return;   // Unity nạp lại script giữa lúc Play thì biến này mất => bỏ qua
        gameInputActions.Disable();
        // Bị tắt khi ngón tay còn đang nhấn (hết giờ, thắng, pause, về Home) thì sẽ không nhận được sự kiện thả tay.
        // Tự thả luôn để lần bật lại không bị kẹt trạng thái "đang nhấn"
        if (pressState)
        {
            pressState = false;
            OnRelease?.Invoke(lastPos);
        }
    }

    private Vector2 PointerToWorld()
    {
        Vector2 screenPos = gameInputActions.Gameplay.Position.ReadValue<Vector2>();
        return mainCamera.ScreenToWorldPoint(screenPos);
    }

    private void OnStartPress(InputAction.CallbackContext txt)
    {
        //Debug.Log("Start Press thành công!");
        if (MiniPopup.IsOpen) return;   // Đang có popup che: không nhận chạm xuống bàn chơi
        pressState = true;
        startPos = PointerToWorld();
        lastPos = startPos; // Đề phòng trường hợp press nhanh không cập nhật lastpos
        OnPress?.Invoke(startPos);
        //Debug.Log("Vị trí bắt đầu: " + startPos);
    }

    private void OnCanceledPress(InputAction.CallbackContext txt)
    {
        //Debug.Log("Canceled Press thành công");
        pressState = false;
        OnRelease?.Invoke(lastPos);
        //Debug.Log("Vị trí kết thúc: " + lastPos);
    }
}
