using System;
using UnityEngine;

/// <summary>
/// 보스 HUD의 창구. BossManager의 요청을 받아 각 UI 뷰에 반영한다.
/// 새 UI(그로기 게이지, 빛 스택 등)는 뷰 컴포넌트를 자식에 두고 필드와 Set 함수를 추가해 연결한다.
/// 다른 UI가 보스 HUD를 피해 배치할 수 있도록, HUD가 떠 있는지(IsAnyVisible)와 그 변화(AnyVisibleChanged)를 알린다.
/// </summary>
public class NamedMonsterHUDController : MonoBehaviour
{
    /// <summary>보스 HUD가 하나라도 떠 있는지가 바뀔 때. 인자는 바뀐 뒤의 IsAnyVisible.</summary>
    public static event Action<bool> AnyVisibleChanged;

    private static int _visibleCount;

    /// <summary>보스 HUD가 하나라도 떠 있는지(오브젝트가 켜져 있는지)</summary>
    public static bool IsAnyVisible => _visibleCount > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _visibleCount = 0;
        AnyVisibleChanged = null;
    }

    [Header("Views")]
    [SerializeField] private NamedMonsterHpBarView _hpBar;
    [SerializeField] private NamedMonsterNameView _nameView;
    [SerializeField] private NamedMonsterGroggyBarView _groggyBar;
    [SerializeField] private LightStackMarkerView _lightStackMarkers;
    [SerializeField] private NamedMonsterHUDShadowView _shadow;

    private void OnEnable()
    {
        _visibleCount++;
        if (_visibleCount == 1) AnyVisibleChanged?.Invoke(true);
    }

    private void OnDisable()
    {
        _visibleCount = Mathf.Max(0, _visibleCount - 1);
        if (_visibleCount == 0) AnyVisibleChanged?.Invoke(false);
    }

    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    /// <summary>체력 변화를 반영한다. 줄어든 만큼 잔상이 남는다.</summary>
    public void SetHp(float currentHp, float maxHp)
    {
        if (_hpBar == null) return;

        _hpBar.SetRatio(ToRatio(currentHp, maxHp));
    }

    /// <summary>잔상 없이 체력바를 즉시 맞춘다. 보스 등록·교체 시 사용한다.</summary>
    public void ResetHp(float currentHp, float maxHp)
    {
        if (_hpBar == null) return;

        _hpBar.Snap(ToRatio(currentHp, maxHp));
    }

    public void SetBossName(string bossName)
    {
        if (_nameView == null) return;

        _nameView.SetName(bossName);
    }

    /// <summary>이름 옆 엠블럼을 보이거나 숨긴다. 보스 등록·교체 시 매번 호출한다.</summary>
    public void SetEmblemVisible(bool visible)
    {
        if (_nameView == null) return;

        _nameView.SetEmblemVisible(visible);
    }

    /// <summary>그로기 게이지 변화를 반영한다. 차오를 때 잔상이 먼저 목표치를 보여준다.</summary>
    public void SetGroggyGauge(float currentGauge, float maxGauge)
    {
        if (_groggyBar == null) return;

        _groggyBar.SetRatio(ToRatio(currentGauge, maxGauge));
    }

    /// <summary>잔상 없이 그로기 게이지를 즉시 맞춘다. 보스 등록·교체 시 사용한다.</summary>
    public void ResetGroggyGauge(float currentGauge, float maxGauge)
    {
        if (_groggyBar == null) return;

        _groggyBar.Snap(ToRatio(currentGauge, maxGauge));
    }

    /// <summary>그로기 게이지를 보이거나 숨긴다. 그로기가 없는 보스(수호자 등)는 숨긴다. 보스 등록·교체 시 매번 호출한다.</summary>
    public void SetGroggyVisible(bool visible)
    {
        if (_groggyBar == null) return;

        _groggyBar.gameObject.SetActive(visible);
    }

    /// <summary>최대 빛 스택만큼 마커 자리를 새로 배치하고 현재 스택을 표시한다. 보스 등록·교체 시 사용한다.</summary>
    public void InitializeLightStack(int currentStack, int maxStack)
    {
        if (_lightStackMarkers == null) return;

        _lightStackMarkers.Initialize(maxStack);
        _lightStackMarkers.SetStack(currentStack, maxStack);
    }

    /// <summary>빛 스택 변화를 반영한다.</summary>
    public void SetLightStack(int currentStack, int maxStack)
    {
        if (_lightStackMarkers == null) return;

        _lightStackMarkers.SetStack(currentStack, maxStack);
    }

    /// <summary>빛 폭발로 켜져 있던 마커를 모두 동시에 터뜨린다. 스택이 0으로 바뀌기 전에 호출한다.</summary>
    public void PlayLightBurst()
    {
        if (_lightStackMarkers == null) return;

        _lightStackMarkers.PlayLightBurst();
    }

    /// <summary>연출 없이 마커를 모두 끈다. 빛 폭발 없이 스택이 초기화되기 전에 호출한다.</summary>
    public void ResetLightStack()
    {
        if (_lightStackMarkers == null) return;

        _lightStackMarkers.ResetStack();
    }

    /// <summary>보스 속성 변화를 그림자 배경에 반영한다. 속성별 효과가 서서히 바뀐다.</summary>
    public void SetBossAttribute(DamageType attribute)
    {
        if (_nameView != null) _nameView.SetAttribute(attribute);
        if (_shadow != null) _shadow.SetAttribute(attribute);
    }

    /// <summary>연출 없이 그림자 배경을 현재 보스 속성에 맞춘다. 보스 등록·교체 시 사용한다.</summary>
    public void ResetBossAttribute(DamageType attribute)
    {
        if (_nameView != null) _nameView.SetAttribute(attribute);
        if (_shadow != null) _shadow.Snap(attribute);
    }

    /// <summary>그림자 배경을 보이거나 숨긴다.</summary>
    public void SetShadowVisible(bool visible)
    {
        if (_shadow == null) return;

        _shadow.gameObject.SetActive(visible);
    }

    private static float ToRatio(float current, float max)
    {
        return max > 0f ? current / max : 0f;
    }
}
