using UnityEngine;

public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    [Header("강화 밸런스 데이터 (SO)")]
    [SerializeField] private UpgradeData upgradeData;

    public int BonusBulletDamage { get; private set; }
    public int BonusHitCount { get; private set; }
    public int BonusStartGold { get; private set; }
    public int BonusStartGoldAmount => upgradeData != null ? upgradeData.StartGoldIncrease : 0;//외부에서 골드 1회 지급량 읽기용 (SO 미연결 시 안전하게 0 반환)

    void Awake()
    {
        if (Instance != null && Instance != this)//같은 씬에 중복으로 배치된 경우만 정리
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (upgradeData == null)
        {
            Debug.LogWarning("[UpgradeManager] UpgradeData SO가 연결되지 않았어!");
        }
    }

    public void AddBulletDamageUpgrade()
    {
        BonusBulletDamage += upgradeData.BulletDamageIncrease;
        Debug.Log($"공격력 강화 누적: +{BonusBulletDamage}");
    }

    public void AddHitCountUpgrade()
    {
        BonusHitCount += upgradeData.HitCountIncrease;
        Debug.Log($"피격 내구도 강화 누적: +{BonusHitCount}");
    }

    public void AddStartGoldUpgrade()
    {
        BonusStartGold += upgradeData.StartGoldIncrease;
        Debug.Log($"시작 골드 보너스 누적: +{BonusStartGold}");
    }

    public void ResetAllUpgrades()
    {
        BonusBulletDamage = 0;
        BonusHitCount = 0;
        BonusStartGold = 0;
    }
}
