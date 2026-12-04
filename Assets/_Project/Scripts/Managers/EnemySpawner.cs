using UnityEngine;
using System.Collections;

public class EnemySpawner : MonoBehaviour
{
    [Header("몬스터 이동 방향 설정")]
    public Transform spawnPoint;//Waypoint 1번 위치에서 첫 등장(지금은 인스펙터 연결로)

    private bool isBossSpawned = false;//보스 몬스터 중복 소환 방지

    public GameObject waypointGroup;//웨이포인트 그룹 연결

    void Start()
    {
        RoundData data = GameManager.Instance.currentRoundData;//GameManager에 연결된 SO값 받아옴
        if (data != null)
        {
            Debug.Log("스폰 간격: " + data.spawnInterval);
        }

        GameManager.Instance.OnBossSpawn += SpawnBoss;//보스 소환 이벤트 구독
        GameManager.Instance.OnRoundChanged += StartNewRound;//새로운 라운드 이벤트 구독
        //Start()에서 바로 SpawnRoutine()을 부르지 않고, GameManager의 GameReadyRoutine() 종료 후 OnRoundChanged로 시작
    }
    private void OnDestroy()//스포너 오브젝트가 파괴되거나 씬이 전환될 때 이벤트 구독 해제 (메모리 누수 및 중복 호출 방지)
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnBossSpawn -= SpawnBoss;
            GameManager.Instance.OnRoundChanged -= StartNewRound;
        }
    }


    private void SpawnBoss()//보스 생성
    {
        //1. 사전 조건 검사 (실패 시 즉시 종료)
        RoundData currentData = GameManager.Instance.currentRoundData;
        if (currentData.bossPrefab == null)
        {
            Debug.LogError($"[EnemySpawner] 현재 라운드({currentData.name})에 설정된 보스 프리팹(bossPrefab)이 없습니다! 인스펙터를 확인해!");
            return;
        }
        if (isBossSpawned)//이미 이 라운드에서 보스를 한 번 소환해 true가 된 상태라면, 이후 중복 호출 시 추가 소환을 막고 종료
        {
            return;
        }

        //2. 소환 상태 변경 및 재료(오브젝트·컴포넌트) 준비
        isBossSpawned = true;
        GameObject bossObj = Instantiate(currentData.bossPrefab, spawnPoint.position, Quaternion.identity);

        Enemy bossEnemy = bossObj.GetComponent<Enemy>();
        EnemyHealth bossHealth = bossObj.GetComponent<EnemyHealth>();
        EnemyMovement bossMovement = bossObj.GetComponent<EnemyMovement>();

        //3. 실제 세팅 및 등록
        if (bossEnemy != null)//보스 몬스터가 길 끝에 도달했을 때 즉시 게임 오버를 띄울 수 있도록 보스 여부 플래그 활성화
        {
            bossEnemy.SetBoss(true);
        }

        if (currentData.bossData != null)
        {
            if (bossEnemy != null) bossEnemy.Init(currentData.bossData);
            if (bossHealth != null) bossHealth.Init(currentData.bossData);
        }

        if (bossMovement != null)//보스 이동 경로
        {
            bossMovement.Init(waypointGroup);
        }

        if (GameManager.Instance != null && bossHealth != null)
        {
            GameManager.Instance.RegisterEnemy(bossHealth);
        }
    }

    private void SpawnEnemy()
    {
        RoundData currentData = GameManager.Instance.currentRoundData;//GameManager가 가진 현재 RoundData SO에서 값을 꺼내옴
        if (currentData == null || spawnPoint == null) return;//얼리리턴

        //1. 이번에 소환할 몬스터 종류 결정 (기본은 normal, 확률에 따라 weak 러시 몬스터 선택)
        GameObject targetPrefab = currentData.enemyPrefab;
        EnemyData targetData = currentData.enemyData;

        //rush 프리팹과 데이터가 연결되어 있고, 설정한 확률(rushSpawnChance) 안에 들면 weak 몬스터로 교체
        if (currentData.WeaknemyPrefab != null &&
            currentData.WeakEnemyData != null &&
            Random.value < currentData.WeakSpawnChance)
        {
            targetPrefab = currentData.WeaknemyPrefab;
            targetData = currentData.WeakEnemyData;
        }

        if (targetPrefab != null && spawnPoint != null)
        {
            //Waypoint 1번 위치에, 회전값 없이 몬스터 생성
            GameObject enemyObj = Instantiate(targetPrefab, spawnPoint.position, Quaternion.identity);

            //2. 필요한 컴포넌트들 가져오기
            Enemy enemy = enemyObj.GetComponent<Enemy>();
            EnemyHealth enemyHealth = enemyObj.GetComponent<EnemyHealth>();
            EnemyMovement movement = enemyObj.GetComponent<EnemyMovement>();

            //3. 스포너가 직접 데이터를 넘겨주어 초기화 실행 (Awake나 Start에서 찾지 않도록!)
            if (targetData != null)
            {
                if (enemy != null) enemy.Init(targetData);
                if (enemyHealth != null) enemyHealth.Init(targetData);
            }

            if (movement != null)//이동 경로 초기화: 데이터 유무와 상관없이 몬스터가 웨이포인트를 따라 이동할 수 있도록 별도 분리
            {
                movement.Init(waypointGroup);
            }

            //GameManager에게 등록 (이 과정이 있어야 GameManager가 사망을 인지)
            if (GameManager.Instance != null && enemyHealth != null)
            {
                GameManager.Instance.RegisterEnemy(enemyHealth);
            }
        }
    }

    private void StartNewRound(RoundData newData)//새로운 라운드 시작
    {
        ClearAllEnemies();     //이전 라운드 몬스터 정리
        isBossSpawned = false; //보스 잡힌 상태 초기화
        StopAllCoroutines();   //이전 라운드의 코루틴 멈춤
        StartCoroutine(SpawnRoutine());//새로운 코루틴 시작
        Debug.Log("새로운 라운드 시작! 데이터 적용 완료!");
    }

    private IEnumerator SpawnRoutine()
    {
        while (!isBossSpawned)//보스가 등장하기 전까지는 계속 일반 몬스터 생성
        {
            SpawnEnemy();

            float waitTime = GameManager.Instance.currentRoundData.spawnInterval;//SO에 적힌 시간만큼 몬스터 생성
            yield return new WaitForSeconds(waitTime);
        }
    }

    public void ClearAllEnemies()//다음 라운드로 넘어갈때 남아있을 수도 있는 몬스터들 전부 삭제
    {
        EnemyHealth[] allEnemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);//맵에 있는 모든 적을 찾아 삭제
        foreach (EnemyHealth enemy in allEnemies)
        {
            if (enemy != null) Destroy(enemy.gameObject);
        }
    }
}