using UnityEngine;

public class TreeHealth : MonoBehaviour
{
    private int _baseMaxHitCount;
    private bool _hasValidData;
    private int _currentHitCount = 0;//현재 맞은 횟수
    private TreeSlot _mySlot;//나무가 심어진 슬롯 정보

    void Awake()
    {
        //만약 새로운 나무가 더 추가 되서 else if가 길어질때 12.22일 이전처럼 인터페이스를 구현은 고려하도록 하자

        // TryGetComponent<T>(out 변수):
        // 이 오브젝트에 해당 컴포넌트가 있는지 확인하고, 있으면 out 변수에 담아 true를 반환함.
        // GetComponent와 달리 없을 때 에러나 불필요한 GC(가비지 컬렉션)를 줄여 안전하게 확인 가능.
        // Awake()에서 딱 1번만 실행해 기본 체력(MaxHitCount)을 캐싱해 둠.
        if (TryGetComponent(out AttackTree attackTree) && attackTree.treeData != null)
        {
            _baseMaxHitCount = attackTree.treeData.MaxHitCount;
            _hasValidData = true;
        }
        //AttackTree가 아닐 때만 SlowTree를 확인해 불필요한 탐색을 피하고, 둘 다 없으면 에러를 띄우려고 else if 사용
        else if (TryGetComponent(out SlowTree slowTree) && slowTree.treeData != null)
        {
            _baseMaxHitCount = slowTree.treeData.MaxHitCount;
            _hasValidData = true;
        }
        else Debug.LogError($"{gameObject.name}에 유효한 TreeData를 가진 AttackTree 또는 SlowTree가 없어!");
    }

    public void TakeDamage()//몬스터가 공격했을 때 호출될 함수
    {
        if (!_hasValidData) return;

        _currentHitCount++;

        int bonusHit = UpgradeManager.Instance != null ? UpgradeManager.Instance.BonusHitCount : 0;//강화로 체력이 증가 시 적용
        int maxAllowedHitCount = _baseMaxHitCount + bonusHit;
        Debug.Log($"{gameObject.name}이 공격당함! 맞은 횟수: {_currentHitCount} / 최대 버티는 횟수: {maxAllowedHitCount} (기본 {_baseMaxHitCount} + 보너스 +{bonusHit})");
        if (_currentHitCount >= maxAllowedHitCount)
        {
            DestroyTower();//0이 되면 파괴
        }
    }

    public void SetSlot(TreeSlot slot)//TreeSlot이 나무를 심을 때 이 함수를 호출해줌
    {
        _mySlot = slot;
    }

    private void DestroyTower()
    {
        if (_mySlot != null)//파괴되기 직전에 슬롯에게 "나 이제 사라져, 자리 비워줘!"라고 알려줌
        {
            _mySlot.ClearSlot();//TreeSlot 스크립트의 ClearSlot()에게 슬롯에 자리가 비었다 알림
        }

        Debug.Log("타워가 파괴됐어!");
        Destroy(gameObject);
    }
}
