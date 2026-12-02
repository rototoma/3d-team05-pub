using System.Collections.Generic;
using UnityEngine;

// TODO : 한번 선택한 증강은 다시 안나온다면 Selected HashSet을 만들어 GetRandomAugmentations 메서드에서 제외하고 선정

// 증강 후보 선정과 보유량을 관리하는 Manager. 표시는 UI_AugmentationPanel(보드)이 맡는다.
// 고른 증강을 HUD에 보여 주던 보유 목록(UI_AugmentBar)은 쓰지 않기로 해 관련 호출을 주석 처리했다.
// 보유량(_augmentations)은 최대 중첩 판정에 계속 쓰므로 그대로 기록한다.
public class AugmentationManager : MonoBehaviour
{
    [SerializeField] private UI_AugmentationPanel _augmentationPanel;
    [Tooltip("보유 증강 목록 UI는 쓰지 않는다. 씬에 남아 있는 목록 오브젝트를 시작할 때 숨기는 데만 쓴다. 비워도 된다")]
    [SerializeField] private UI_AugmentBar _augmentBar;
    [SerializeField] private AugmentationDatabaseSO _augmentationDatabase; // 뽑을 수 있는 증강 후보 전체

    // 현재 보유중인 증강과 개수
    private Dictionary<AugmentationDataSO, int> _augmentations = new Dictionary<AugmentationDataSO, int>();

    // 보드가 뜬 직후 이 시간(초) 동안은 선택을 받지 않는다. 공격하던 입력이 그대로 증강 선택이 되는 것을 막는다.
    [SerializeField] private float _selectLockTime = 0.5f;

    private bool _isValid;
    private float _selectableTime;
    private bool _isPaused;
    private TimeScaleHandle _pauseHandle;
    private CursorLockMode _savedCursorLockState;
    private bool _savedCursorVisible;

    private void Awake()
    {
        _isValid = Validate();

        if (_augmentationPanel != null)
        {
            _augmentationPanel.Hide();
        }

        // 보유 목록 UI를 쓰지 않으므로 씬에 켜진 채 남은 목록은 숨겨 둔다
        if (_augmentBar != null)
        {
            _augmentBar.Hide();
        }
    }

    /// 증강 보드를 연다. 설정이 잘못됐거나 고를 증강이 없어 열지 못하면 false.
    public bool ShowAugmentationBoard()
    {
        if (!_isValid)
        {
            Debug.LogError($"[{nameof(AugmentationManager)}] Inspector 설정이 올바르지 않아 증강 보드를 열 수 없습니다.", this);
            return false;
        }

        // 증강 카드 UI만큼 데이터를 랜덤 선택
        List<AugmentationDataSO> candidates = GetRandomAugmentations(_augmentationPanel.CardCount);
        // 모든 증강이 최대 중첩이면 보드를 열지 않는다. PlayerManager가 이 선택을 건너뛴다.
        if (candidates.Count == 0)
        {
            return false;
        }

        // 시간이 멈춰 있어도 흐르도록 unscaled 시간을 쓴다.
        _selectableTime = Time.unscaledTime + _selectLockTime;
        _augmentationPanel.Show(candidates, GetStackCount, Select);
        Pause();
        return true;
    }

    // 증강을 고르는 동안 게임 시간을 멈춘다. 풀리면 TimeScaleManager가 남은 요청(슬로모션 등)으로 배율을 다시 정한다.
    private void Pause()
    {
        if (_isPaused)
        {
            return;
        }

        _isPaused = true;
        _pauseHandle = TimeScaleManager.Pause(this, "증강 선택");

        // 카드를 마우스로 누를 수 있도록 커서를 풀고 보이게 한다. 닫을 때 원래대로 되돌린다.
        _savedCursorLockState = Cursor.lockState;
        _savedCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Resume()
    {
        if (!_isPaused)
        {
            return;
        }

        _isPaused = false;
        _pauseHandle?.Release();
        _pauseHandle = null;
        Cursor.lockState = _savedCursorLockState;
        Cursor.visible = _savedCursorVisible;
    }

    // 보드가 열린 채로 매니저가 사라져도(씬 전환 등) 시간이 멈춘 채 남지 않게 한다.
    private void OnDestroy()
    {
        Resume();
    }

    private void Select(AugmentationDataSO augmentation)
    {
        // 보드가 뜬 직후에는 마우스 클릭과 1·2·3 키 모두 무시한다.
        if (Time.unscaledTime < _selectableTime)
        {
            return;
        }

        // 플레이어가 없는 UI 테스트 씬에서는 표시만 갱신한다.
        bool isApplied = PlayerManager.Instance == null || PlayerManager.Instance.ApplyAugmentation(augmentation);

        _augmentationPanel.Hide();
        // 보유 목록 UI 사용 안 함
        // _augmentBar.Show();
        // 밀린 선택이 있으면 아래 OnAugmentationSelected에서 보드가 다시 열리며 다시 멈춘다.
        Resume();

        // 적용하지 못한 증강(최대 중첩 등)은 보유량에 더하지 않는다.
        if (isApplied)
        {
            AddToBar(augmentation);
        }

        // 연속 레벨업으로 밀린 선택이 있으면 PlayerManager가 이어서 보드를 연다.
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.OnAugmentationSelected();
        }
    }

    /// 씬을 넘어온 뒤 이미 가진 증강의 보유량을 되돌린다. 효과는 PlayerAugmentation이 따로 복원한다.
    public void RestoreOwned(AugmentationDataSO augmentation, int count)
    {
        if (!_isValid || augmentation == null || count <= 0) return;

        // 보유 목록 UI 사용 안 함
        // _augmentBar.Show();
        if (_augmentations.ContainsKey(augmentation))
        {
            _augmentations[augmentation] = count;
            // _augmentBar.UpdateCount(augmentation, count);
        }
        else
        {
            _augmentations.Add(augmentation, count);
            // _augmentBar.CreateSlot(augmentation, count);
        }
    }

    // 고른 증강의 보유량을 1 늘린다. (보유 목록 UI 갱신은 사용하지 않아 주석 처리)
    private void AddToBar(AugmentationDataSO augmentation)
    {
        // 해당 증강이 보유 중이라면
        if (_augmentations.TryGetValue(augmentation, out int count))
        {
            count++;

            _augmentations[augmentation] = count;
            // _augmentBar.UpdateCount(augmentation, count);
        }
        else
        {
            count = 1;

            _augmentations.Add(augmentation, count);
            // _augmentBar.CreateSlot(augmentation, count);
        }
    }

    /// 그 증강을 지금까지 고른 횟수(현재 중첩 수). 아직 고르지 않았으면 0.
    public int GetStackCount(AugmentationDataSO augmentation)
    {
        if (augmentation == null) return 0;

        return _augmentations.TryGetValue(augmentation, out int count) ? count : 0;
    }

    // 이미 고른 횟수가 그 증강의 최대 중첩 이상이면 true
    private bool IsMaxStack(AugmentationDataSO data)
    {
        return GetStackCount(data) >= data.MaxStack;
    }

    // 인자로 받은 수만큼 증강 데이터 SO를 랜덤으로 선정하여 반환. 최대 중첩에 도달한 증강은 후보에서 뺀다.
    private List<AugmentationDataSO> GetRandomAugmentations(int length)
    {
        List<AugmentationDataSO> temps = new List<AugmentationDataSO>();
        foreach (AugmentationDataSO data in _augmentationDatabase.All)
        {
            if (!IsMaxStack(data))
            {
                temps.Add(data);
            }
        }

        List<AugmentationDataSO> results = new List<AugmentationDataSO>();

        int count = Mathf.Min(length, temps.Count);

        // TODO : 증강 생성 규칙 추가
        // TODO : Light, Dark, Common 타입의 확률에 따라 생성하는 코드 추가

        while (results.Count < count)
        {
            int random = Random.Range(0, temps.Count);
            results.Add(temps[random]);
            temps.RemoveAt(random);
        }

        return results;
    }

    // Inspector에서 할당해야 하는 참조를 검사하고, 빠진 항목을 모두 로그로 알린다.
    private bool Validate()
    {
        bool isValid = true;

        if (_augmentationPanel == null)
        {
            Debug.LogError($"[{nameof(AugmentationManager)}] {nameof(_augmentationPanel)}가 할당되지 않았습니다.", this);
            isValid = false;
        }
        else if (!_augmentationPanel.Validate())
        {
            isValid = false;
        }

        // 보유 목록 UI를 쓰지 않으므로 필수 참조가 아니다
        // if (_augmentBar == null)
        // {
        //     Debug.LogError($"[{nameof(AugmentationManager)}] {nameof(_augmentBar)}가 할당되지 않았습니다.", this);
        //     isValid = false;
        // }

        if (_augmentationDatabase == null)
        {
            Debug.LogError($"[{nameof(AugmentationManager)}] {nameof(_augmentationDatabase)}가 할당되지 않았습니다.", this);
            isValid = false;
        }
        else if (_augmentationDatabase.All.Count == 0)
        {
            Debug.LogError($"[{nameof(AugmentationManager)}] {_augmentationDatabase.name}에 증강이 없습니다.", _augmentationDatabase);
            isValid = false;
        }
        else
        {
            IReadOnlyList<AugmentationDataSO> datas = _augmentationDatabase.All;
            for (int i = 0; i < datas.Count; i++)
            {
                if (datas[i] == null)
                {
                    Debug.LogError($"[{nameof(AugmentationManager)}] {_augmentationDatabase.name}[{i}]이 비어 있습니다.", _augmentationDatabase);
                    isValid = false;
                }
            }
        }

        return isValid;
    }
}
