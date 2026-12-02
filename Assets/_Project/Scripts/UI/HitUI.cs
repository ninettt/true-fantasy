using System;
using UnityEngine;
using UnityEngine.InputSystem;
public class HitUI : MonoBehaviour
{
    public UIKind UIkind;
    public GameObject hitUI;
    public bool TureTriggered;
    void Update()
    {
        if (TureTriggered && hitUI.activeSelf)
        {
            switch (UIkind)
            {
                case UIKind.gameStart:
                    GameManager.instance.player.transform.position = Vector2.zero;
                    GameManager.instance.Game = true;
                    break;
                case UIKind.select:
                    GameManager.instance.characterUI.SetActive(true);
                    break;
            }
        }
        TureTriggered = false;
    }
    void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        hitUI.SetActive(true);
    }
    void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        hitUI.SetActive(false);
    }

    void OnTureButton(InputValue input)
    {
        if (input.isPressed) TureTriggered = true;
    }
}
public enum UIKind
{
    gameStart, select
}
