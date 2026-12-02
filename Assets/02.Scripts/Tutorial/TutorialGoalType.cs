/// <summary>튜토리얼 한 단계를 끝내는 조건의 종류. 단계마다 하나를 고른다(TutorialStep.Goal).</summary>
public enum TutorialGoalType
{
    /// <summary>지정한 TutorialTriggerZone에 플레이어가 들어가면 끝난다.</summary>
    ReachZone,

    /// <summary>대상 몬스터를 RequiredCount마리(0이면 전부) 처치하면 끝난다.</summary>
    KillMonsters,

    /// <summary>빛·어둠 모드를 RequiredCount번 바꾸면 끝난다. RequiredMode를 정하면 그 모드로 바꿀 때만 센다.</summary>
    SwitchMode,

    /// <summary>
    /// Skills에 넣은 스킬 중 하나를 RequiredCount번 쓰면 끝난다(TutorialPlayerWatcher).
    /// 셀 수 있는 스킬: LightBasic(좌클릭으로 쏜 횟수), Dodge, LightStrong, DarkStrong, LightUltimate, DarkUltimate.
    /// </summary>
    UseSkill,

    /// <summary>단계를 시작할 때보다 레벨이 오르면 끝난다.</summary>
    LevelUp,

    /// <summary>증강을 RequiredCount개 고르면 끝난다.</summary>
    AcquireAugment,

    /// <summary>WaitDuration초가 지나면 끝난다. 안내 문구만 보여 줄 때 쓴다.</summary>
    Wait,

    /// <summary>다른 스크립트가 TutorialDirector.CompleteCurrentStep을 부르면 끝난다.</summary>
    Manual,

    // 씬에 저장된 단계가 정수 값으로 enum을 기억하므로 새 항목은 항상 끝에 더한다.

    /// <summary>
    /// Skills에 넣은 기본 공격(LightBasic·DarkBasic)으로 반대 모드 마나를 RequiredCount만큼 채우면 끝난다(TutorialPlayerWatcher).
    /// 진행 표시는 채운 양이다.
    /// </summary>
    GainMana,
}

/// <summary>단계를 시작할 때 비울 마나. 게이지가 차오르는 모습을 처음부터 보여 줄 때 쓴다.</summary>
public enum TutorialManaTarget
{
    None,
    Light,
    Dark,
    Both,
}

/// <summary>SwitchMode 단계에서 어느 모드로 바꿔야 세는지.</summary>
public enum TutorialModeRequirement
{
    Any,
    Light,
    Dark,
}
