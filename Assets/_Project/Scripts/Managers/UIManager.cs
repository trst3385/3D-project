using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;


public class UIManager : MonoBehaviour
{
    public static UIManager Instance;//싱글톤 선언

    [Header("SniperAmmoText 연결. 자동연결")]
    public TextMeshProUGUI SniperAmmoText;//조준 모드때 남은 현재 탄수 텍스트

    [Header("PauseWarningText 연결. 자동연결")]
    public TextMeshProUGUI PauseWarningText;//일시정지 불가 등 시스템 경고 텍스트
    private Coroutine warningMessageCoroutine;//일시정지 창 만의 중복 실행 방지용 코루틴 변수

    [Header("WaveText연결. 자동연결")]
    public TextMeshProUGUI WaveText;//현재/최대 처치 수 텍스트

    [Header("GoldText 연결. 자동연결")]
    public TextMeshProUGUI GoldText;//보유 골드 텍스트

    [Header("GoldWarningText 연결. 자동연결")] 
    public TextMeshProUGUI GoldWarningText;//골드 부족 시 뜰 텍스트

    [Header("RoundBannerText 연결. 자동연결")]
    public TextMeshProUGUI RoundBannerText;//현재 라운드 알림 텍스트

    [Header("BossBannerText 연결. 자동연결")]
    public TextMeshProUGUI BossBannerText;//보스 등장 중앙 알림 텍스트
    public Color bossBannerColor = Color.red;//인스펙터에서 조절할 보스 배너 색상
    private Coroutine bossBannerCoroutine;//중복 실행 방지용 코루틴 변수

    private Coroutine warningCoroutine;//중복 실행 방지용 코루틴 변수


    void Awake()
    {
        //싱글톤 초기화
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        FindUI();//UI 자동찾기

        if (GameManager.Instance != null)//GameManager의 골드 이벤트 구독 및 초기값 셋팅(10.29)
        {
            GameManager.Instance.OnGoldChanged += UpdateGoldUI;
            GameManager.Instance.OnEnemyCountChanged += UpdateEnemyCountUI;//GameManager가 던지는 신호를 구독
            GameManager.Instance.OnRoundChanged += HandleRoundChanged;//라운드가 바뀌면 WaveText UI도 새 데이터에 맞게 초기화
            GameManager.Instance.OnBossSpawn += ShowBossBanner;//보스 등장 신호를 구독
            UpdateGoldUI(GameManager.Instance.CurrentGold);//시작할 때 현재 골드 한 번 그려주기

            if (GameManager.Instance.currentRoundData != null)
            {
                UpdateEnemyCountUI(0, GameManager.Instance.currentRoundData.enemyCount);//GameManager의 SO 데이터의 enemyCount를 가져와서 실행할 때 초기값 전달
                UpdateRoundBannerUI(GameManager.Instance.currentRoundData);
            }
        }

        if (PlacementManager.Instance != null)//PlacementManager의 '골드 부족 신호'를 구독
        {
            PlacementManager.Instance.OnGoldShortage += HandleGoldShortage;
        }
        if (GoldWarningText != null)//게임 시작 시 골드 부족 경고 텍스트는 비활성화(작동 시에만 활성화 되게)
        {
            GoldWarningText.gameObject.SetActive(false);
        }

        if (BossBannerText != null)//게임 시작 시 보스 등장 텍스트 배너 숨김
        {
            BossBannerText.gameObject.SetActive(false);
        }
    }

    void OnDestroy()
    {
        //등록한 모든 이벤트의 구독 해제 짝 맞추기 (메모리 누수 방지), 이거 안 하면 나중에 버그 발생!
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnEnemyCountChanged -= UpdateEnemyCountUI;
            GameManager.Instance.OnRoundChanged -= HandleRoundChanged;
            GameManager.Instance.OnGoldChanged -= UpdateGoldUI;
            GameManager.Instance.OnBossSpawn -= ShowBossBanner;
        }

        if (PlacementManager.Instance != null)
        {
            PlacementManager.Instance.OnGoldShortage -= HandleGoldShortage;
        }
    }

    public void ShowBossBanner()//보스 등장 시 중앙 텍스트 표시
    {
        if (BossBannerText != null)
        {
            BossBannerText.text = "보스 등장!";
            BossBannerText.color = bossBannerColor;//텍스트 색상(인스펙터에서 설정)

            if (bossBannerCoroutine != null)
            {
                StopCoroutine(bossBannerCoroutine);
            }
            if (bossBannerCoroutine != null)
            {
                StopCoroutine(bossBannerCoroutine);
            }

            bossBannerCoroutine = StartCoroutine(ShowBossBannerRoutine());
        }
    }
    private IEnumerator ShowBossBannerRoutine()
    {
        BossBannerText.gameObject.SetActive(true);
        yield return new WaitForSeconds(2.0f);
        BossBannerText.gameObject.SetActive(false);
        bossBannerCoroutine = null;
    }


    private void HandleRoundChanged(RoundData newData)//9.10 람다식을 대체하기 위해 OnRoundChanged를 위해 추가된 일반 메서드
    {   //HandleRoundChanged() 만든 이유?: 기존에 쓰던 UpdateUI()와 데이터 형태가 안 맞아서 중간에서 데이터를 바꿔줄 메서드가 필요한데,
        //그 메서드에'이름표'를 붙여줘야 메모리 누수를 방지하고 안전하게 해제할 수 있기 때문이야
        UpdateEnemyCountUI(0, newData.enemyCount);//람다식(이름 없는 일회용 함수)을 쓰면 해제할 때 주소가 달라져서 버그가 생기므로,
                                                  //이렇게 고유한 이름을 가진 일반 메서드로 만들어야 컴퓨터가 정확히 찾아서 구독을 끊을 수 있음
                                                  //OnRoundChanged는 각 라운드 SO의 enemyCount(목표 처치 수)를 알려주는 역할

        UpdateRoundBannerUI(newData);//현재 라운드가 몇인지 확인 후 RoundBannerText UI에 전달
    }

    private void UpdateRoundBannerUI(RoundData roundData)//현재 라운드가 몇인지 RoundBannerText에 전달(라운드SO 인스펙터에 적힌 라운드 이름)
    {
        if (RoundBannerText != null && roundData != null)
        {   //SO에 설정된 라운드별 텍스트, 글자색 적용
            RoundBannerText.text = roundData.roundDisplayName;
            RoundBannerText.color = roundData.roundTextColor;
        }
    }

    //외부(PauseManager 등)에서 호출할 수 있는 공용 메서드
    public void ShowPauseWarning()
    {
        if (PauseWarningText != null)
        {
            PauseWarningText.text = "카운트다운 중에는 일시정지할 수 없습니다.";

            if (warningMessageCoroutine != null)
            {
                StopCoroutine(warningMessageCoroutine);
            }
            warningMessageCoroutine = StartCoroutine(ShowPauseWarningRoutine());
        }
    }
    private IEnumerator ShowPauseWarningRoutine()
    {
        PauseWarningText.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(1.5f);//일시정지(timeScale=0) 중에도 텍스트는 작동해야 하므로 Realtime 사용
        PauseWarningText.gameObject.SetActive(false);
        warningMessageCoroutine = null;
    }

    private void HandleGoldShortage()//신호가 도착했을 때 실행될 메서드
    {
        if (GoldWarningText != null)
        {
            GoldWarningText.text = "골드가 부족합니다!";

            //만약 이미 경고 텍스트가 떠 있는 상태에서 또 골드를 클릭했다면?
            //기존에 돌고 있던 n초짜리 타이머를 멈추고 새로 n초를 세게 만들어야 글자가 끊기지 않고 자연스러움!
            if (warningCoroutine != null)
            {
                StopCoroutine(warningCoroutine);
            }

            warningCoroutine = StartCoroutine(ShowWarningRoutine());//텍스트를 켜고, n초 뒤에 끄는 코루틴 시작
        }
    }
    private IEnumerator ShowWarningRoutine()//n초 동안 텍스트를 띄우고 다시 숨기는 코루틴
    {
        GoldWarningText.gameObject.SetActive(true);//텍스트 켜기

        yield return new WaitForSeconds(1.5f);//(n)f초 동안 출력

        GoldWarningText.gameObject.SetActive(false);//텍스트 끄기
        warningCoroutine = null;//코루틴 변수 초기화
    }

    public void UpdateSniperAmmo(int current, int max)//외부(SniperSkill)에서 호출할 공용 메서드 1: 탄수 갱신 및 텍스트 켜기
    {
        if (SniperAmmoText != null)
        {
            SniperAmmoText.gameObject.SetActive(true);
            SniperAmmoText.text = $"{current} / {max}";

            if (current == 1)//마지막 1발 남았을 때 빨간색 강조 연출
                SniperAmmoText.color = Color.red;
            else
                SniperAmmoText.color = Color.white;
        }
    }
    public void HideSniperAmmo()//외부(SniperSkill)에서 호출할 공용 메서드 2: 스킬 끝나면 텍스트 숨기기
    {
        if (SniperAmmoText != null)
        {
            SniperAmmoText.gameObject.SetActive(false);
        }
    }
    public void UpdateSniperCooldown(float remainingTime)//조준 종료 후 남은 재사용 대기시간을 SniperAmmoText에 표시
    {
        if (SniperAmmoText != null)
        {
            SniperAmmoText.gameObject.SetActive(true);
            SniperAmmoText.color = Color.white;//탄수 1발 남았을 때 빨간색 강조가 남아있을 수 있으므로 흰색으로 복구
            SniperAmmoText.text = $"{Mathf.CeilToInt(remainingTime)}초";
        }
    }
    public void HideSniperCooldown()//대기시간 끝나면 텍스트 숨기기
    {
        if (SniperAmmoText != null)
        {
            SniperAmmoText.gameObject.SetActive(false);
        }
    }


    void UpdateEnemyCountUI(int current, int total)//처치할/등장 수 몬스터, 전부 처치 시 보스 몬스터 등장 텍스트
    {
        if (current >= total)
        {
            WaveText.text = "보스 등장!";
        }
        else
        {
            WaveText.text = $"처치: {current} / {total}";
        }
    }

    private void UpdateGoldUI(int currentGold)//골드가 바뀔 때만 실행될 가벼운 메서드 (10/29 Update 대체)
    {
        if (GoldText != null)
        {
            GoldText.text = $"Gold: {currentGold}";
        }
    }

    void FindUI()//UI 자동으로 찾기
    {
        //SniperAmmoText 자동 찾기
        GameObject sniperAmmoObj = GameObject.Find("SniperAmmoText");
        if (sniperAmmoObj != null) SniperAmmoText = sniperAmmoObj.GetComponent<TextMeshProUGUI>();
        else Debug.LogWarning("SniperAmmoText를 찾을 수 없어!");
        if (SniperAmmoText != null) SniperAmmoText.gameObject.SetActive(false);//게임 시작할 때는 조준 모드가 아니니까 숨겨두기

        //PauseWarningText 자동 찾기
        GameObject PauseWarningTextObj = GameObject.Find("PauseWarningText");
        if (PauseWarningTextObj != null) PauseWarningText = PauseWarningTextObj.GetComponent<TextMeshProUGUI>();
        else Debug.LogWarning("PauseWarningText를 찾을 수 없어!");

        if (PauseWarningText != null) PauseWarningText.gameObject.SetActive(false);//시작할 때는 숨기기

        //WaveText 자동 찾기
        GameObject waveObj = GameObject.Find("WaveText");
        if (waveObj != null) WaveText = waveObj.GetComponent<TextMeshProUGUI>();
        else Debug.LogWarning("WaveText를 찾을 수 없어!");

        //GoldText 자동 찾기
        GameObject goldObj = GameObject.Find("GoldText");
        if (goldObj != null) GoldText = goldObj.GetComponent<TextMeshProUGUI>();
        else Debug.LogWarning("GoldText를 찾을 수 없어! 씬에 오브젝트가 있는지 확인해!");
        
        //GoldWarningText 자동 찾기(UI가 비활성화면 찾지 못해)
        GameObject warningObj = GameObject.Find("GoldWarningText");
        if (warningObj != null) GoldWarningText = warningObj.GetComponent<TextMeshProUGUI>();
        else Debug.LogWarning("GoldWarningText를 찾을 수 없어! 씬에 오브젝트가 있는지 확인해!");

        //RoundBannerText 자동찾기
        GameObject roundBannerObj = GameObject.Find("RoundBannerText");
        if (roundBannerObj != null) RoundBannerText = roundBannerObj.GetComponent<TextMeshProUGUI>();
        else Debug.LogWarning("RoundBannerText를 찾을 수 없어! 씬에 오브젝트가 있는지 확인해!");

        //보스 등장 시 텍스트 찾기(인스펙터에 직접 연결)
        if (BossBannerText == null)
        {
            GameObject bossBannerObj = GameObject.Find("BossBannerText");
            if (bossBannerObj != null) BossBannerText = bossBannerObj.GetComponent<TextMeshProUGUI>();
            else Debug.LogWarning("BossBannerText를 찾을 수 없어! (비활성 상태면 인스펙터에 직접 연결해)");
        }
        if (BossBannerText != null) BossBannerText.gameObject.SetActive(false);
    }
}