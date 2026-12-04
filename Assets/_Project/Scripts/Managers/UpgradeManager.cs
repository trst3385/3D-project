using UnityEngine;

public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    [Header("강화 증가량 기본값")]
    [SerializeField] private int attackTreedamageIncreaseAmount = 5;
    [SerializeField] private int hitCountIncreaseAmount = 3;
    [SerializeField] private int bonusStartGoldAmount = 50;

    public int BonusBulletDamage { get; private set; }
    public int BonusHitCount { get; private set; }
    public int BonusStartGold { get; private set; } 
    public int BonusStartGoldAmount => bonusStartGoldAmount;//외부에서 골드 1회 지급량 읽기용

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void AddBulletDamageUpgrade()
    {
        BonusBulletDamage += attackTreedamageIncreaseAmount;
        Debug.Log($"공격력 강화 누적: +{BonusBulletDamage}");
    }

    public void AddHitCountUpgrade()
    {
        BonusHitCount += hitCountIncreaseAmount;
        Debug.Log($"피격 내구도 강화 누적: +{BonusHitCount}");
    }

    public void AddStartGoldUpgrade()
    {
        BonusStartGold += bonusStartGoldAmount;
        Debug.Log($"시작 골드 보너스 누적: +{BonusStartGold}");
    }

    public void ResetAllUpgrades()
    {
        BonusBulletDamage = 0;
        BonusHitCount = 0;
        BonusStartGold = 0;
    }
}
