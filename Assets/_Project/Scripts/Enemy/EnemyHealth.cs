using UnityEngine;
using UnityEngine.UI;

public class EnemyHealth : MonoBehaviour
{
    [Header("이 오브젝트가 보스 몬스터면 체크")]
    [Tooltip("지금 이 오브젝트가 보스면 체크(이 오브젝트가 보스인걸 확인")]
    public bool isBoss = false;//인스펙터에서 보스 프리팹만 체크해줘(보스는 카운트에 포함 되지 않게)
    public event System.Action<bool> OnEnemyDie;//(GameManager 등) 몬스터 사망 이벤트 구독

    [Header("획득 골드 팝업 설정")]
    public GameObject goldPopupPrefab;//여기에 인스펙터에서 골드 팝업 프리팹을 넣어주기

    [Header("체력바 UI 설정")]
    public GameObject hpBarPrefab;           //인스펙터에서 체력바 프리팹 연결(수동연결)
    private GameObject spawnedHpBar;         //생성된 체력바 인스턴스
    private Slider hpSlider;                 //생성된 체력바의 슬라이더 컴포넌트
    private RectTransform hpBarRectTransform;//위치 조작을 위한 RectTransform

    private Enemy enemyStats;//중심 스크립트의 SO 참조
    private int currentHealth;//현재 체력
    private bool isDamaged = false;//첫 피격 여부 기록(체력바 생성)

    void Awake()
    {
        enemyStats = GetComponent<Enemy>();//중심 스크립트(Enemy) 가져오기
        if (enemyStats == null) Debug.LogError($"{gameObject.name}에 Enemy 스크립트가 붙어있지 않아!");
    }

    public void Init(EnemyData data)//8.10 체력도 외부에서 데이터가 확실히 주입된 뒤에 초기화할 수 있도록 함수 분리
    {
        currentHealth = data.MaxHealth;
        CreateHpBar(data);
    }

    void Update()
    {
        UpdateHpBarPosition();//몬스터가 살아있는 동안 매 프레임 머리 위 위치를 쫓아다니도록 갱신
    }

    void CreateHpBar(EnemyData data)
    {
        if (hpBarPrefab != null)
        {
            GameObject mainCanvas = GameObject.Find("UI Canvas");
            if (mainCanvas != null)
            {
                //몬스터가 생성될 때마다 "UI Canvas"의 자식으로 체력바 프리팹을 생성(Instantiate)함
                spawnedHpBar = Instantiate(hpBarPrefab, mainCanvas.transform);
                hpSlider = spawnedHpBar.GetComponent<Slider>();
                hpBarRectTransform = spawnedHpBar.GetComponent<RectTransform>();

                if (hpSlider != null)
                {
                    hpSlider.maxValue = enemyStats.enemyData.MaxHealth;
                    hpSlider.minValue = 0;
                    hpSlider.value = currentHealth;
                }
                else Debug.LogError("생성된 체력바 프리팹에 Slider 컴포넌트가 없어!");

                spawnedHpBar.SetActive(false);//생성되자마자 체력바 꺼두기(첫 피격 전까지 숨김)
            }
            else Debug.LogWarning("이름이 'UI Canvas'인 오브젝트를 찾을 수 없어!");
        }
        else Debug.LogWarning("EnemyHealth에 hpBarPrefab이 연결되지 않았어!");
    }
    void UpdateHpBarPosition()
    {
        //얼리리턴. 아직 한 번도 안 맞았으면 체력바가 위치 갱신도 켜지도 않음
        if (!isDamaged || spawnedHpBar == null || Camera.main == null) return;

        Vector3 worldPos = transform.position + Vector3.down * 1.5f;//몬스터 몸 아래 월드 좌표 (Vector3.up 뒤의 숫자로 높이 조절 가능)
        Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);//3D 월드 좌표를 모니터 화면(Screen) 기준의 2D 픽셀 좌표로 변환 (몬스터를 따라다니게 하기 위함)

        if (screenPos.z < 0)//카메라 뒤로 갔을 때 UI가 이상하게 튀는 현상 방지
        {
            spawnedHpBar.SetActive(false);
        }
        else
        {
            spawnedHpBar.SetActive(true);
            hpBarRectTransform.position = screenPos;
        }
    }

    public void TakeDamage(int amount)//데미지를 입는 함수
    {
        currentHealth -= amount;
        Debug.Log($"[EnemyHealth] {gameObject.name} 받은 데미지: {amount}, 남은 체력: {currentHealth}");
        isDamaged = true;//첫 피격 기록

        if (hpSlider != null)//체력바UI에게 현재 체력을 전달
        {
            hpSlider.value = currentHealth;
        }

        if (spawnedHpBar != null && !spawnedHpBar.activeSelf)//첫 데미지를 입었을 때 체력바가 꺼져있다면 켜주기
        {
            spawnedHpBar.SetActive(true);
        }

        if (currentHealth <= 0)//체력이 0 이하면 파괴
        {
            Die();
        }
    }

    void Die()
    {
        //1. 몬스터 SO에 설정된 보상 골드 가져오기 (EnemyData에 RewardGold가 있다고 가정)
        //만약 EnemyData에 아직 RewardGold가 없다면 임시로 숫자로 넣어도 돼 (예: 10)
        int rewardGold = enemyStats != null && enemyStats.enemyData != null ? enemyStats.enemyData.RewardGold : 10;

        if (GameManager.Instance != null)//2. GameManager에 골드 추가 요청
        {
            GameManager.Instance.AddGold(rewardGold);//GameManager에 AddGold 함수가 있어야 해
        }

        //3. 골드 팝업 텍스트 생성
        SpawnGoldPopup(rewardGold);

        //4. 기존 사망 이벤트 및 파괴
        OnEnemyDie?.Invoke(isBoss);//(옵저버)구독자가 있다면 이벤트를 실행(Invoke)함, 보스면 true, 아니면 false를 전달
        Destroy(gameObject);
    }
    void OnDestroy()//몬스터 오브젝트가 어떤 이유로든 파괴될 때(사망, 도착지 도달 등) UI도 제거
    {
        if (spawnedHpBar != null)
        {
            Destroy(spawnedHpBar);
        }
    }

    void SpawnGoldPopup(int goldAmount)//처치시 획득 골드 팝업 생성 함수
    {
        if (goldPopupPrefab != null)
        {
            GameObject mainCanvas = GameObject.Find("UI Canvas");//아무 캔버스나 찾지 말고, 이름이 "UI Canvas"인 메인 캔버스를 콕 집어서 찾기

            if (mainCanvas != null)
            {
                //캔버스의 자식으로 팝업 생성 (위치 계산은 더 이상 여기서 안 함, GoldPopupText 스크립트에서 처리)
                GameObject popupObj = Instantiate(goldPopupPrefab, mainCanvas.transform);
                GoldPopupText popup = popupObj.GetComponent<GoldPopupText>();

                if (popup != null)//몬스터의 현재 3D 월드 좌표와 골드 양을 함께 전달
                {
                    popup.Setup(goldAmount, transform.position);
                }
            }
            else Debug.LogWarning("이름이 'UI Canvas'인 오브젝트를 찾을 수 없어! 캔버스 이름이 맞는지 확인해줘!");
        }       
    }
}