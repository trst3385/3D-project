using UnityEngine;

[CreateAssetMenu(fileName = "New Upgrade Data", menuName = "ScriptableObject/Upgrade Data")]
public class UpgradeData : ScriptableObject
{
    [Header("강화 1회당 증가량")]
    public int BulletDamageIncrease;
    public int HitCountIncrease;
    public int StartGoldIncrease;
}