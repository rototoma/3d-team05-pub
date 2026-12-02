using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 튜토리얼 한 단계. 안내 문구를 띄우고, 조건(Goal)을 채우면 장벽을 치우고 다음 단계로 넘어간다.
/// 방 하나에 단계 여러 개를 둘 수 있다(예: "우클릭으로 마나 채우기" → "Shift로 전환" → "Q").
/// </summary>
[Serializable]
public class TutorialStep
{
    [Tooltip("인스펙터·로그에서 알아보기 위한 이름")]
    [SerializeField] private string _name = "새 단계";

    [Header("안내")]
    [TextArea(1, 3)]
    [SerializeField] private string _prompt;
    [Tooltip("문구 옆에 크게 보여 줄 키 (예: Shift, Q, 우클릭). 비우면 표시하지 않는다")]
    [SerializeField] private string _keyHint;

    [Header("완료 조건")]
    [SerializeField] private TutorialGoalType _goal = TutorialGoalType.ReachZone;
    [Tooltip("채워야 하는 횟수. KillMonsters에서 0이면 대상 몬스터 전부, GainMana에서는 채워야 하는 마나 양")]
    [SerializeField, Min(0)] private int _requiredCount = 1;
    [Tooltip("ReachZone: 들어가야 하는 구역")]
    [SerializeField] private TutorialTriggerZone _zone;
    [Tooltip("KillMonsters: 처치 대상. 비우면 Activate On Start 오브젝트 아래의 몬스터를 모두 대상으로 삼는다")]
    [SerializeField] private Monster[] _targetMonsters = Array.Empty<Monster>();
    [Tooltip("SwitchMode: 이 모드로 바꿀 때만 센다")]
    [SerializeField] private TutorialModeRequirement _requiredMode = TutorialModeRequirement.Any;
    [Tooltip("UseSkill: 이 중 하나를 쓰면 센다 (예: LightUltimate, DarkUltimate). GainMana: 이 스킬로 채운 마나만 센다 (예: LightBasic)")]
    [SerializeField] private PlayerSkillType[] _skills = Array.Empty<PlayerSkillType>();
    [Tooltip("Wait: 기다리는 시간(초)")]
    [SerializeField, Min(0f)] private float _waitDuration = 2f;

    [Header("시작할 때")]
    [Tooltip("단계를 시작할 때 켤 오브젝트 (몬스터 무리, 안내 화살표 등)")]
    [SerializeField] private GameObject[] _activateOnStart = Array.Empty<GameObject>();
    [Tooltip("시작할 때 비울 마나. 게이지가 0부터 차오르는 모습을 보여 줄 때 쓴다 (예: 빛 기본 공격 단계에서 Dark)")]
    [SerializeField] private TutorialManaTarget _emptyManaOnStart = TutorialManaTarget.None;
    [Tooltip("켜면 시작할 때 다음 레벨까지 남은 경험치를 바로 준다. 증강 선택을 반드시 한 번 보여 줄 때 쓴다")]
    [SerializeField] private bool _grantLevelUpOnStart;
    [Tooltip("1보다 작으면 이 단계 동안 게임 시간을 이 배율로 느리게 한다 (예: Shift 전환을 기다리는 동안 0.3)")]
    [SerializeField, Range(0.05f, 1f)] private float _timeScale = 1f;
    [SerializeField] private UnityEvent _onStarted = new UnityEvent();

    [Header("끝났을 때")]
    [Tooltip("조건을 채운 뒤 다음 단계로 넘어가기까지 기다리는 시간(초, 실제 시간)")]
    [SerializeField, Min(0f)] private float _completeDelay = 0.6f;
    [Tooltip("끝나면 끌 오브젝트 (빛 장벽 등)")]
    [SerializeField] private GameObject[] _deactivateOnComplete = Array.Empty<GameObject>();
    [Tooltip("끝나면 켤 오브젝트 (다음 방 안내 등)")]
    [SerializeField] private GameObject[] _activateOnComplete = Array.Empty<GameObject>();
    [SerializeField] private UnityEvent _onCompleted = new UnityEvent();

    public string Name => _name;
    public string Prompt => _prompt;
    public string KeyHint => _keyHint;
    public TutorialGoalType Goal => _goal;
    public int RequiredCount => _requiredCount;
    public TutorialTriggerZone Zone => _zone;
    public Monster[] TargetMonsters => _targetMonsters;
    public TutorialModeRequirement RequiredMode => _requiredMode;
    public PlayerSkillType[] Skills => _skills;
    public float WaitDuration => _waitDuration;
    public GameObject[] ActivateOnStart => _activateOnStart;
    public TutorialManaTarget EmptyManaOnStart => _emptyManaOnStart;
    public bool GrantLevelUpOnStart => _grantLevelUpOnStart;
    public float TimeScale => _timeScale;
    public UnityEvent OnStarted => _onStarted;
    public float CompleteDelay => _completeDelay;
    public GameObject[] DeactivateOnComplete => _deactivateOnComplete;
    public GameObject[] ActivateOnComplete => _activateOnComplete;
    public UnityEvent OnCompleted => _onCompleted;
}
