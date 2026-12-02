using System;
using UnityEngine;

public class PlacementManager : MonoBehaviour
{
    public static PlacementManager Instance;//싱글톤

    public event Action OnGoldShortage;//[옵저버 패턴] 골드 부족 시 외부(UIManager 등)에 알릴 이벤트

    [Header("인스펙터에서 TreeSlot 레이어 선택")]
    [SerializeField] private LayerMask treeSlotLayerMask;//인스펙터에서 TreeSlot 레이어 선택

    public GameObject[] treePrefabs;//여러 나무를 인스펙터에서 리스트로 관리
    public int currentSelectedTreeIndex = 0;//지금 선택된 나무 인덱스

    private bool isTreeSelected = false;//나무를 선택했는지 확인하는 상태 변수
    private GameObject currentPreview;//나무 아이콘 클릭 시 나무 이미지가 마우스를 따라 움직임

    void Awake()
    {
        if (Instance != null && Instance != this)//인스턴스가 이미 존재하면 파괴하고, 처음이면 자신을 인스턴스로 설정
        {
            Destroy(gameObject);//싱글톤 중복 생성 방지 및 인스턴스 초기화
            return;
        }
        Instance = this;
    }


    void Update()
    {
        UpdatePreviewPosition();//나무 선택 시 마우스 커서에 나무가 따라다니게 함

        //입력 처리 (입력만 감지해서 함수로 넘기기)
        if (Input.GetMouseButtonDown(1)) CancelPlacement();//마우스 오른쪽 버튼: 나무 선택 취소
        if (Input.GetMouseButtonDown(0)) TryPlantTree();//마우스 왼쪽 버튼: 나무 배치 시도      
    }

    private void UpdatePreviewPosition()//나무 선택 시 미리보기 이미지가 마우스를 따라다님
    {
        if (!isTreeSelected || currentPreview == null)//나무가 선택되지 않았거나 미리보기 오브젝트가 없으면 종료
        {
            return;
        }

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);//1. 마우스 위치에서 카메라 뷰 방향으로 레이 생성
        Plane groundPlane = new Plane(Vector3.up, Vector3.zero);//2. 바닥 높이(Y=0)의 가상 평면 정의
        if (groundPlane.Raycast(ray, out float rayDistance))//3. 레이와 평면이 만나는 지점을 계산하여 위치 업데이트
        {
            currentPreview.transform.position = ray.GetPoint(rayDistance);
        }
    }

    private void CancelPlacement()//우클릭으로 나무 선택 취소
    {
        if (!isTreeSelected)//상태 초기화: 선택 해제 및 미리보기 오브젝트 삭제
        {
            return;
        }

        isTreeSelected = false;//나무 선택 상태 해제

        if (currentPreview != null)//미리보기 이미지 삭제(파괴)
        {
            Destroy(currentPreview);
        }
        currentPreview = null;//참조 초기화
        Debug.Log("나무 선택 취소!");
    }
    
    private void TryPlantTree()
    {
        //게임 시작 전(대기 시간)에는 아예 나무 선택 및 미리보기 생성을 차단
        if (Time.timeScale == 0f)
        {
            return;
        }

        //UI 클릭 방어: UI를 클릭했을 때는 게임 월드 레이캐스트가 작동하지 않게 함 (클릭 관통 현상 방지)
        if (UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }   
        if (!isTreeSelected)//나무가 선택되지 않았으면 로직 중단
        {
            Debug.Log("나무를 먼저 선택해!");
            return;
        }

        int cost = GameManager.Instance.gamegold.treeCost;//GameManager에 있는 GameGold(so)를 받아옴
        if (GameManager.Instance.CurrentGold < cost)//현재 보유한 골드가 나무 비용보다 적으면 중단
        {
            Debug.Log("골드가 부족해! 나무를 심을 수 없어!");
            return;
        }


        //배치 대상 레이어(TreeSlot)만 감지하여 레이 발사
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

        RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity, treeSlotLayerMask);
        Debug.Log($"클릭 위치 TreeSlot hit 수: {hits.Length}");
        foreach (RaycastHit hit in hits)
        {
            TreeSlot slot = hit.collider.GetComponentInParent<TreeSlot>();
            if (slot != null)
            {
                if (treePrefabs[currentSelectedTreeIndex] == null)//나무 프리팹이 연결되지 않았을 경우 오류 처리
                {
                    Debug.LogError("[시스템 오류] 배치할 나무 프리팹이 연결되지 않았어! 인스펙터를 확인해!");
                    return;
                }
    
                //TreeSlot의 PlantTree()가 배치 실패 시 false를 반환 -> !false가 true가 되어 안쪽 return 실행(골드 미차감)
                if (!slot.PlantTree(treePrefabs[currentSelectedTreeIndex]))//먼저 나무 배치 시도
                {           //PlantTree() 실행 후:                                                
                    return; //false 반환(이미 심어짐) -> !false == true -> 안쪽 return 실행해 여기서 종료(골드 미차감)
                }           //true 반환(배치 성공) -> !true == false -> 안쪽 return 건너뛰고 아래 골드 차감으로 진행

                if (!GameManager.Instance.UseGold(cost))//배치 성공 후 실제로 골드를 차감
                {
                    Debug.LogWarning("배치는 됐는데 골드 차감 실패! 확인 필요!");
                    return;
                }

                //배치 완료 후 초기화
                isTreeSelected = false;
                Destroy(currentPreview);
                currentPreview = null;
                Debug.Log($"배치 완료! 현재 남은 골드: {GameManager.Instance.CurrentGold}");
                return;
            }
        }
    }
    
    public void SelectTree(int index)//나무 UI버튼에 연결할 함수(OnClick)
    {
        if (Time.timeScale == 0f) return;//게임 시작 전(대기 시간)에는 나무 선택 및 미리보기 생성을 차단


        int cost = GameManager.Instance.gamegold.treeCost;//GameManager의 SO에서 비용 가져오기

        if (GameManager.Instance.CurrentGold < cost)//만약 골드가 부족하면 미리보기 생성 및 선택 진입을 차단!
        {
            //여기에 UI 텍스트로 골드가 없다는걸 게임 내 화면에 띄우게 해보자 7/21 (아니면 만약 여러 오류 뜨는걸 하나의 함수에 몰아넣던지)
            Debug.Log("골드가 부족합니다! 나무를 선택할 수 없습니다.");

            OnGoldShortage?.Invoke();//[핵심!] UIManager를 직접 찾거나 알 필요 없이, 이벤트 신호만 던짐(UIManager가 이 신호를 받아 텍스트 출력)

            return;//나중에 여기에 화면 UI 텍스트(예: "골드가 부족합니다!")를 띄우는 코드를 붙이면 돼
        }

        //버튼에서 들어온 인덱스로 현재 선택된 나무를 바꿈
        currentSelectedTreeIndex = index;
        isTreeSelected = true;//버튼을 누르면 선택된 상태로 변경

        if (currentPreview != null)//나무 선택 시 미리보기 생성
        {
            Destroy(currentPreview);
        }
        currentPreview = Instantiate(treePrefabs[currentSelectedTreeIndex]);//변수에 미리보기 이미지 오브젝트가 생성

        //==========================================================
        //2.미리보기 나무가 공격하거나 슬로우를 걸지 못하도록 AttackTree, SlowTree 같은 컴포넌트들을 전부 비활성화(Disable) 시키기
        AttackTree attackTreeComponent = currentPreview.GetComponent<AttackTree>();
        if (attackTreeComponent != null)
        {
            attackTreeComponent.enabled = false;
        }
        SlowTree slowTreeComponent = currentPreview.GetComponent<SlowTree>();
        if (slowTreeComponent != null)
        {
            slowTreeComponent.enabled = false;
        }
        TreeHealth previewHealth = currentPreview.GetComponent<TreeHealth>();//미리보기 전용이므로 체력 컴포넌트는 파괴(몬스터가 공격 못하게)
        if (previewHealth != null)
        {
            Destroy(previewHealth);
        }
        //==========================================================

        Debug.Log($"{treePrefabs[currentSelectedTreeIndex].name}을(를) 선택했어!");
    }
}
