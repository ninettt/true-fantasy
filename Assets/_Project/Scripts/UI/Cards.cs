using System.Collections.Generic;
using UnityEngine;

public class Cards : MonoBehaviour
{
    public Upgrade upgrade;
    Player player;
    public List<Upgrade> upgrades;

    private void Start()
    {
        player = GameManager.instance.player;
    }
    public void OnPut()
    {
        switch (upgrade.kind)
        {
            case UpgradeKind.damage:
                player.damage += upgrade.value;
                break;
            case UpgradeKind.speed:
                player.speed += upgrade.value;
                break;
            case UpgradeKind.health:
                player.Health += upgrade.value;
                break;
            case UpgradeKind.DashLv:
                player.DashLv += 1;
                break;
        }
    }
}

public enum UpgradeKind
{
    damage,speed,health,DashLv
}

[CreateAssetMenu(fileName = "NewUpgrade", menuName = "Game/Upgrade Card")]
public class Upgrade : ScriptableObject
{
    public string cardName;
    public UpgradeKind kind;
    public float value;
    public string desc;
}