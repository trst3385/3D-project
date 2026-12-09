using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;


public class GameClearManager : MonoBehaviour
{
    private enum UpgradeChoice//강화로 뭘 선택했는지 보관
    {
        None,
        BulletDamage,
        HitCount,
        StartGold
    }

    [Header("UI 패널 연결")]
    [SerializeField] private GameObject gameClearPanel;
    [SerializeField] private GameObject upgradePanel;
    [SerializeField] private GameObject allClearPanel;//최종 클리어 전용 패널

    [Header("강화 확정 후 다음 씬 이동 버튼")]
    [SerializeField] private GameObject nextSceneButton;//처음엔 비활성화(false)로 세팅

    [Header("다음 씬 설정")]
    [SerializeField] private string nextSceneName;


    private UpgradeChoice selectedUpgrade = UpgradeChoice.None;

    void Awake()
    {
        FindPanels();//1. UI 자동 연결 (캐싱으로 Find()를 한번만 찾아 클래스 메모리에 저장, 잦은 Find() 사용은 CPU 부하 원인!)

        if (nextSceneButton != null)//다음씬 이동 버튼은 처음엔 비활성화
        {
            nextSceneButton.SetActive(false);
        }
    }

    void Start()
    {
        //2. 이벤트 구독
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameClear += Show;
        }
    }

    void OnDestroy()
    {
        //3. 구독 해제
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameClear -= Show;
        }
    }
    
    void FindPanels()
    {
        //UI Canvas 오브젝트를 찾아 그 자식 중 GameClearPanel과 UpgradePanel을 찾음
        GameObject canvasObj = GameObject.Find("UI Canvas");
        if (canvasObj == null)
        {
            Debug.LogError("씬에 'UI Canvas' 오브젝트가 없어!");
            return;
        }

        Transform clearTransform = canvasObj.transform.Find("GameClearPanel");
        if (clearTransform != null)
        {
            gameClearPanel = clearTransform.gameObject;
            gameClearPanel.SetActive(false);
        }
        else Debug.LogError("UI Canvas 자식에서 'GameClearPanel'을 찾을 수 없어!");

        Transform upgradeTransform = canvasObj.transform.Find("UpgradePanel");
        if (upgradeTransform != null)
        {
            upgradePanel = upgradeTransform.gameObject;
            upgradePanel.SetActive(false);
        }
        else Debug.LogWarning("UI Canvas 자식에서 'UpgradePanel'을 찾을 수 없어! (인스펙터 연결 확인)");

        Transform allClearTransform = canvasObj.transform.Find("AllClearPanel");
        if (allClearTransform != null)
        {
            allClearPanel = allClearTransform.gameObject;
            allClearPanel.SetActive(false);
        }
        else Debug.LogWarning("UI Canvas 자식에서 'AllClearPanel'을 찾을 수 없어! (인스펙터 연결 확인)");
    }

    void Show()
    {
        StartCoroutine(ShowRoutine());
    }
    IEnumerator ShowRoutine()
    {
        yield return new WaitForSeconds(1.0f);

        //1. 같은 씬에 다음 라운드가 남아 있으면 바로 강화 선택 창 표시
        if (GameManager.Instance != null && GameManager.Instance.HasNextRound)
        {
            if (upgradePanel != null)
            {
                upgradePanel.SetActive(true);
                Time.timeScale = 0f;
                Debug.Log("중간 라운드 종료 - 바로 강화 선택 창 표시!");
            }
            yield break;
        }

        //2. 더 이상 다음 라운드가 없을 때, 현재 라운드가 "last"이거나 다음 씬이 없으면 최종 완전 클리어
        RoundData currentRound = GameManager.Instance != null ? GameManager.Instance.currentRoundData : null;
        bool isLastRound = currentRound != null && currentRound.roundDisplayName == "last";
        if (isLastRound || string.IsNullOrEmpty(nextSceneName))
        {
            if (allClearPanel != null)
            {
                allClearPanel.SetActive(true);
                Time.timeScale = 0f;
                Debug.Log("전체 게임 완전 클리어!");
            }
            yield break;
        }

        //3. 그 외(예: 1씬 마지막 라운드 종료 후 2씬으로 넘어갈 때)는 기존 스테이지 클리어 창 표시
        if (gameClearPanel != null)
        {
            gameClearPanel.SetActive(true);
            Time.timeScale = 0f;
            Debug.Log("스테이지 클리어!");
        }
    }

    public void OnClickOpenUpgradePanel()//클리어 창의 다음 버튼 누른 후 강화 선택 창 등장
    {
        if (gameClearPanel != null)//강화 선택창이 뜨면 클리어 UI창은 뜨고 업그레이드UI창이 등장
        {
            gameClearPanel.SetActive(false);
        }

        if (upgradePanel != null)
        {
            upgradePanel.SetActive(true);
        }
    }

    //--- 강화 선택 버튼 3개 (임시 저장 + 다음 씬 버튼 표시) ---
    public void OnSelectBulletDamage()
    {
        selectedUpgrade = UpgradeChoice.BulletDamage;
        ShowNextSceneButton();
        Debug.Log("임시 선택: 공격력 강화");
    }
    public void OnSelectHitCount()
    {
        selectedUpgrade = UpgradeChoice.HitCount;
        ShowNextSceneButton();
        Debug.Log("임시 선택: 피격 내구도 강화");
    }
    public void OnSelectStartGold()
    {
        selectedUpgrade = UpgradeChoice.StartGold;
        ShowNextSceneButton();
        Debug.Log("임시 선택: 시작 골드 증가");
    }
    private void ShowNextSceneButton()
    {
        if (nextSceneButton != null)
        {
            nextSceneButton.SetActive(true);
        }
    }
    //---밑에 생기는 '다음 씬(or 라운드) 이동' 버튼 클릭 시 최종 확정---
    public void OnClickConfirmAndLoadNextScene()
    {
        if (UpgradeManager.Instance != null)
        {
            switch (selectedUpgrade)
            {
                case UpgradeChoice.BulletDamage:
                    UpgradeManager.Instance.AddBulletDamageUpgrade();
                    break;
                case UpgradeChoice.HitCount:
                    UpgradeManager.Instance.AddHitCountUpgrade();
                    break;
                case UpgradeChoice.StartGold:
                    UpgradeManager.Instance.AddStartGoldUpgrade();
                    //같은 씬 내 다음 라운드로 바로 이어질 경우, 선택한 1회분 골드를 즉시 지급
                    if (GameManager.Instance != null && GameManager.Instance.HasNextRound)
                    {
                        GameManager.Instance.AddGold(UpgradeManager.Instance.BonusStartGoldAmount);
                    }
                    break;
                case UpgradeChoice.None:
                    Debug.LogWarning("선택된 강화가 없어!");
                    break;
            }
        }
        else Debug.LogWarning("UpgradeManager.Instance가 없어!");

        //다음 라운드용 상태 초기화
        selectedUpgrade = UpgradeChoice.None;
        if (nextSceneButton != null)
        {
            nextSceneButton.SetActive(false);
        }

        //같은 씬에 다음 라운드가 있으면 씬 이동 대신 다음 라운드 시작
        if (GameManager.Instance != null && GameManager.Instance.HasNextRound)
        {
            Time.timeScale = 1f;
            if (upgradePanel != null)
            {
                upgradePanel.SetActive(false);
            }

            GameManager.Instance.StartNextRound();
            return;
        }
        LoadNextScene();
    }
    //---

    private void LoadNextScene()//강화 선택 후 실제 씬 전환만 처리하는 내부 함수 (버튼 직접 연결 X, OnClickConfirmAndLoadNextScene()에서 호출)
    {
        Time.timeScale = 1f;//일시정지된 시간 다시 흐르게 하기

        if (upgradePanel != null)//업그레이드 패널 끄기
        {
            upgradePanel.SetActive(false);
        }

        if (!string.IsNullOrEmpty(nextSceneName))//다음씬으로 이동
        {
            SceneManager.LoadScene(nextSceneName);
        }
        else Debug.LogWarning("nextSceneName이 비어 있어!");
    }

    //--- AllClearPanel 버튼용 (인스펙터 OnClick 연결)---
    public void OnClickGoToMainScene()//메인씬 이동
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainScene");//문자열 하드코딩 리스크는 인지함. 현재는 빠른 구현 우선으로 두고,
                                            //메인 씬명 변경이나 다른 씬 이동 필요 시 SerializeField/매개변수로 리팩토링
    }
    public void OnClickQuitGame()//게임 종료
    {
        Time.timeScale = 1f;
        Debug.Log("게임 종료 버튼 클릭!");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
