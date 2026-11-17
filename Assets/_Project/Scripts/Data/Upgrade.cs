using UnityEngine;


[CreateAssetMenu(fileName = "NewUpgrade", menuName = "Game/Upgrade Card")]
public class Upgrade : ScriptableObject
{
    public string cardName;
    public UpgradeKind kind;
    public float value;
    public string desc;
}
public enum UpgradeKind
{
    damage,speed,health,DashLv
}
