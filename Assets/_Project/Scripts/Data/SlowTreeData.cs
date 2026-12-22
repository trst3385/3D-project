using UnityEngine;

[CreateAssetMenu(fileName = "New SlowTreeData", menuName = "ScriptableObject/SlowTree Data")]

public class SlowTreeData : ScriptableObject
{
    [Header("방어 설정")]
    public int MaxHitCount = 5;//SlowTree가 몇 번 맞으면 파괴될 것인가?

    [Header("Slow 나무")]
    public float SlowAmount = 0.5f;//0.5면 50% 느려짐
    public float SlowRange = 5f;   //사거리 크기 조절용
}
