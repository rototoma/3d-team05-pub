using System.Collections;
using UnityEngine;

// 거미 엘리트 전용 피드백
// 거미는 평소 IK로 걷고 Animator가 꺼져 있으므로, 트리거만 걸어서는 애니메이션이 재생되지 않는다.
// 패턴·사망 애니메이션은 SpiderRigSwitcher로 IK를 끄고 Animator 스테이트를 직접 재생하며, 공격이 끝나면 IK로 되돌린다
[RequireComponent(typeof(SpiderRigSwitcher))]
public class SpiderEliteFeedback : MonsterFeedback
{
    [Header("거미 패턴 애니메이션")]
    [Tooltip("도약 낙하 선딜에 재생할 Animator State 이름 (Base Layer). 거미줄을 쏘고 위로 끌려 올라간다. 컨트롤러에 없으면 IK 걷기 자세를 유지")]
    [SerializeField] private string _jumpSlamRiseStateName = "WebPullUp";
    [Tooltip("도약 낙하 체공 시작(선딜이 끝난 순간)에 이어서 재생할 Animator State 이름. 공중에서 수직 낙하해 착지한다")]
    [SerializeField] private string _jumpSlamDropStateName = "AerialDrop";
    [Tooltip("상승 → 낙하 애니메이션을 섞는 시간(초)")]
    [SerializeField, Min(0f)] private float _jumpSlamDropCrossFade = 0.15f;
    [Tooltip("낙하 클립을 시작할 지점(클립 기준 초). 공중에서 자세를 잡는 느린 앞부분을 건너뛰고 바로 떨어지게 한다. 6프레임 = 5/24초")]
    [SerializeField, Min(0f)] private float _jumpSlamDropStartTime = 5f / 24f;
    [Tooltip("낙하 클립에서 몸이 땅을 찍는 순간(클립 기준 초). Spider_AerialDrop_Attack은 48프레임 = 47/24초.\n" +
             "체공 시간(JumpSlamPatternSO.AirTime) 안에 시작 지점 → 이 순간까지 재생되도록 낙하 구간의 재생 속도를 맞추고, 착지 후에는 원래 속도로 재생한다")]
    [SerializeField, Min(0.01f)] private float _jumpSlamDropImpactTime = 47f / 24f;
    [Tooltip("낙하 클립 재생 속도를 정하는 Animator Float 파라미터 (AerialDrop 스테이트의 Speed Multiplier)")]
    [SerializeField] private string _jumpSlamDropSpeedParam = "AerialDropSpeed";
    [Tooltip("거미줄 발사 패턴에서 재생할 Animator State 이름 (Base Layer). 컨트롤러에 없으면 IK 걷기 자세를 유지")]
    [SerializeField] private string _webShotStateName = "WebShot";

    [Header("등장 포효")]
    [Tooltip("소환 직후 거미줄을 타고 내려와 포효하는 Animator State 이름 (Spider_Elite_Roar)")]
    [SerializeField] private string _introRoarStateName = "Roar";
    [Tooltip("포효가 끝나고 거미줄에 끌려 화면 밖으로 빠르게 올라가는 Animator State 이름 (Spider_WebPullUp_Vertical_Fast)")]
    [SerializeField] private string _introExitStateName = "WebPullUpFast";
    [Tooltip("등장 포효의 거미줄 고정점 높이(m, 방적돌기 기준). 아래에서 올려다보는 연출 카메라에 줄 끝이 보이지 않을 만큼 길게")]
    [SerializeField, Min(1f)] private float _introSilkAnchorHeight = 200f;

    [Header("도약 낙하 거미줄")]
    [Tooltip("방적돌기에서 위로 발사되는 거미줄 프리팹. 비어 있으면 줄 없이 애니메이션만 재생")]
    [SerializeField] private SpiderSilkThread _silkThreadPrefab;
    [Tooltip("거미줄이 나가는 위치 (복부 끝 방적돌기, Abdomen 본의 자식)")]
    [SerializeField] private Transform _spinneret;
    [Tooltip("상승 애니메이션 시작부터 거미줄을 쏘기까지(초). Spider_WebPullUp_Vertical에서 방적돌기가 튀어 오르는 7프레임 = 6/24초")]
    [SerializeField, Min(0f)] private float _silkFireDelay = 6f / 24f;

    private SpiderRigSwitcher _rigSwitcher;
    private SpiderSilkThread _silkThread;
    private Coroutine _silkRoutine;

    // 도약 낙하 선딜 시작 시 : 거미줄을 쏘고 위로 끌려 올라간다
    public void PlayJumpSlam()
    {
        PlayPatternState(_jumpSlamRiseStateName);

        StopSilk();
        if (_silkThreadPrefab != null && _spinneret != null)
        {
            _silkRoutine = StartCoroutine(FireSilkRoutine());
        }
        else
        {
            PlayJumpSlamRiseSfx();
        }
    }

    private IEnumerator FireSilkRoutine()
    {
        yield return new WaitForSeconds(_silkFireDelay);

        FireSilk();
        // 줄을 쏘는 '휙'부터 시작하는 소리라 실제로 줄이 나가는 순간에 맞춘다
        PlayJumpSlamRiseSfx();
        _silkRoutine = null;
    }

    private void FireSilk()
    {
        EnsureSilkThread();
        _silkThread.Fire(_spinneret);
    }

    private void EnsureSilkThread()
    {
        if (_silkThread == null)
        {
            // 거미 스케일·본 회전에 끌려가지 않도록 씬 루트에 둔다 (줄은 월드 좌표로 그린다)
            _silkThread = Instantiate(_silkThreadPrefab);
            _silkThread.name = $"{name}_SilkThread";
        }
    }

    // 등장 포효 시작 : 거미줄에 매달려 내려오며 포효한다.
    // 처음부터 줄에 매달려 있으므로 뻗는 연출 없이, 화면 밖 높은 곳까지 이어진 팽팽한 줄로 시작한다
    public void PlayIntroRoar()
    {
        // 소환 직후 거미줄에 매달린 자세로 바로 시작한다 (땅 위 기본 자세에서 섞으면 땅에 선 모습이 잠깐 보인다)
        PlayPatternState(_introRoarStateName, blend: false);

        StopSilk();
        if (_silkThreadPrefab != null && _spinneret != null)
        {
            EnsureSilkThread();
            _silkThread.Fire(_spinneret, _introSilkAnchorHeight, attached: true);
        }
    }

    // 등장 포효가 끝나면 : 같은 거미줄에 끌려 화면 위로 빠르게 사라진다 (이후 등장 낙하에서 줄을 끊는다)
    public void PlayIntroExit()
    {
        PlayPatternState(_introExitStateName);
    }

    private void PlayJumpSlamRiseSfx()
    {
        if (SfxFeedback != null)
        {
            SfxFeedback.PlayJumpSlamRise();
        }
    }

    // 낙하가 시작되면 줄을 끊는다. 공격이 중간에 끊긴 경우에도 남지 않게 정리한다
    private void StopSilk(bool release = false)
    {
        if (_silkRoutine != null)
        {
            StopCoroutine(_silkRoutine);
            _silkRoutine = null;
        }

        if (_silkThread == null) return;

        if (release) _silkThread.Release();
        else _silkThread.HideImmediate();
    }

    private void OnDestroy()
    {
        if (_silkThread != null)
        {
            Destroy(_silkThread.gameObject);
        }
    }

    // 도약 낙하 체공 시작 시 : 상승 애니메이션에서 낙하 공격 애니메이션으로 이어 준다.
    // airTime(초) 안에 클립의 착지 순간에 닿도록 낙하 구간을 빠르게(또는 느리게) 재생한다
    public void PlayJumpSlamDrop(float airTime)
    {
        StopSilk(release: true);

        // 줄을 끊고 대상에게 뛰어내리며 '키악'
        if (SfxFeedback != null)
        {
            SfxFeedback.PlayJumpSlamLeap();
        }

        if (string.IsNullOrEmpty(_jumpSlamDropStateName)) return;

        EnsureRigSwitcher();

        if (_rigSwitcher != null)
        {
            float dropClipTime = Mathf.Max(0.01f, _jumpSlamDropImpactTime - _jumpSlamDropStartTime);
            float speed = airTime > 0f ? dropClipTime / airTime : 1f;
            SetDropSpeed(speed);
            // CrossFadeInFixedTime의 시작 위치는 스테이트 속도 배율이 곱해져 적용되므로 배율로 나눠서 넘긴다
            _rigSwitcher.TryCrossFadeState(Animator.StringToHash(_jumpSlamDropStateName), _jumpSlamDropCrossFade, _jumpSlamDropStartTime / speed);
        }
    }

    // 착지 순간 : 충격 흡수·털기 구간은 원래 속도로 재생 + 착지 쿵
    public void OnJumpSlamLanded()
    {
        SetDropSpeed(1f);

        if (SfxFeedback != null)
        {
            SfxFeedback.PlayJumpSlamLand();
        }
    }

    private void SetDropSpeed(float speed)
    {
        if (string.IsNullOrEmpty(_jumpSlamDropSpeedParam)) return;

        Animator animator = GetComponent<Animator>();

        if (animator != null)
        {
            animator.SetFloat(_jumpSlamDropSpeedParam, speed);
        }
    }

    // 거미줄 발사 선딜 시작 시
    public void PlayWebShot()
    {
        PlayPatternState(_webShotStateName);
    }

    // 거미는 피격 모션이 없다 (SpiderAC에도 Damaged 상태/클립이 없음).
    // 맞아도 진행 중인 패턴 애니메이션을 끊지 않고, 피격 이펙트·사운드만 재생한다.
    public override void PlayDamaged(DamageInfo damageInfo, bool playHitMotion = true)
    {
        base.PlayDamaged(damageInfo, playHitMotion: false);
    }

    // 공격 상태를 벗어날 때 : IK 걷기로 복귀
    public void StopPatternAnimation()
    {
        StopSilk();

        if (SfxFeedback != null)
        {
            SfxFeedback.StopJumpSlamRise();
        }

        EnsureRigSwitcher();

        if (_rigSwitcher != null && !_rigSwitcher.IsProcedural)
        {
            _rigSwitcher.SetProcedural(true);
        }
    }

    // Animator가 꺼져 있어 Die 트리거가 동작하지 않으므로 IK를 끄고 Die 스테이트를 직접 재생
    public override void PlayDie()
    {
        EnsureRigSwitcher();

        if (_rigSwitcher != null)
        {
            _rigSwitcher.PlayDie();
        }

        if (SfxFeedback != null)
        {
            SfxFeedback.PlayDie();
        }
    }

    private void PlayPatternState(string stateName, bool blend = true)
    {
        if (string.IsNullOrEmpty(stateName)) return;

        EnsureRigSwitcher();

        if (_rigSwitcher != null)
        {
            _rigSwitcher.TryPlayState(Animator.StringToHash(stateName), blend);
        }
    }

    private void EnsureRigSwitcher()
    {
        if (_rigSwitcher == null)
        {
            _rigSwitcher = GetComponent<SpiderRigSwitcher>();
        }
    }
}
