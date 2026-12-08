using System;
using UnityEngine;

public class TestListener : MonoBehaviour
{
    private InputHandler inputHandler;

    private void Awake()
    {
        inputHandler = GetComponent<InputHandler>();
    }

    private void OnEnable()
    {
        inputHandler.OnPress += HandlePress;
        inputHandler.OnHold += HandleHold;
        inputHandler.OnRelease += HandleRelease;
    }

    private void OnDisable()
    {
        inputHandler.OnPress -= HandlePress;
        inputHandler.OnHold -= HandleHold;
        inputHandler.OnRelease -= HandleRelease;
    }

    private void HandlePress(Vector2 pos)
    {
        Debug.Log("Event Press được gọi!");
    }
    
    private void HandleRelease(Vector2 pos)
    {
        Debug.Log("Event Release được gọi!");
    }
    
    private void HandleHold(Vector2 pos)
    {
        Debug.Log("Event Hold được gọi!");
    }
}
