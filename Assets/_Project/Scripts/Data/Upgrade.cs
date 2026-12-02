using UnityEngine;


[CreateAssetMenu(fileName = "NewUpgrade", menuName = "Game/Upgrade Card")]
public class Upgrade : ScriptableObject
{
    public Sprite icon;
    public string cardName;
    public UpgradeKind kind;
    public float value;
    public string desc;
    public SkillKind skillKind;   
}
public enum UpgradeKind
{
    damage,speed,health,per,rebound,split,tracking,chain,Skill
}

public enum SkillKind
{
    no,dash,shoot
}