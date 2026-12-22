using UnityEngine;

[CreateAssetMenu(fileName = "New AttackTreeData", menuName = "ScriptableObject/AttackTree Data")]
public class TreeData : ScriptableObject
{
    [Header("방어 설정")]
    public int MaxHitCount = 3;//AttackTree가 몇 번 맞으면 파괴될 것인가?
  
    [Header("Attack 나무")]
    public float AttackInterval = 1f;//n초마다 공격
    public float Range = 10f;//사거리 범위 조절용

    [Header("발사체 설정")]
    public GameObject BulletPrefab;
    public float BulletSpeed = 10f;
    public int BulletDamage = 5;
}
