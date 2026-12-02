using UnityEngine;

public class CharacterUI : MonoBehaviour
{
    SpriteRenderer playerSprite;
    Player player;
    public Sprite icon;
    public Sprite Weaponsprite;
    public int ID;
    public float MaxHealth;
    public float speed;
    public float damage;
    void Awake()
    {
        playerSprite = GameManager.instance.playerSprite;
        player = GameManager.instance.player;
    }
    public void Input()
    {
        if (player != null)
        {
            if (playerSprite != null && icon != null) playerSprite.sprite = icon;
            if (player.weaponSprite != null && Weaponsprite != null) player.weaponSprite.sprite = Weaponsprite;
            player.MaxHealth = MaxHealth;
            player.Health = MaxHealth;
            player.speed = speed;
            player.damage = damage;
        }
        if (GameManager.instance != null && GameManager.instance.characterUI != null)
            GameManager.instance.characterUI.SetActive(false);
    }
}