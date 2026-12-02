using System;
using UnityEngine;
using UnityEngine.UI;

// 몬스터 머리 위에 표시되는 체력바
public class HpBar : MonoBehaviour
{
    [SerializeField] private LightStackView _lightStackView;

    [Header(("Damage Trail"))]
    [SerializeField] private Image _trailImage;
    [SerializeField] private float _trailDelay = 0.4f; // 피격 후 잔상이 머무는 시간
    [SerializeField] private float _trailSpeed = 1.5f; // 잔상이 줄어드는 속도

    private float _trailValue = 1f;
    private float _trailDelayElapsed = 0f;

    // HpBarAnchor가 연결되지 않은 몬스터에 사용할 기본 높이
    private const float FallbackHeight = 2f;

    private Monster _monster;
    private Slider _slider;
    private Transform _camera;

    private float _elapsed = 0f;
    private float _displayTime = 10f;

    private void Awake()
    {
        _slider = GetComponentInChildren<Slider>();
        _camera = Camera.main.transform;
    }

    private void Start()
    {
        if (HpBarManager.Instance == null)
        {
            Debug.LogError("HpBarManager 싱글톤이 비어있습니다.");
            return;
        }

        _displayTime = HpBarManager.Instance.HideDelay;
    }

    // previousHealth : 이번 피해를 받기 전 체력
    public void Bind(Monster monster, float previousHealth)
    {
        _elapsed = 0f;
        _monster = monster;

        // 풀에서 재사용되므로 이전 몬스터의 잔상 값을 지우고 피해 전 체력에서 시작한다.
        // 바로 뒤에 호출되는 Refresh가 슬라이더를 현재 체력으로 내리고, 그 차이만큼 잔상이 남는다.
        float previousRatio = previousHealth / _monster.MaxHealth;
        _slider.value = previousRatio;
        SetTrail(previousRatio);
        _trailDelayElapsed = 0f;

        Follow();
    }

    public void Refresh()
    {
        float ratio = _monster.CurrentHealth / _monster.MaxHealth;

        _slider.value = ratio;

        if (ratio >= _trailValue)
        {
            SetTrail(ratio);
        }
        else
        {
            _trailDelayElapsed = 0f;
        }

        RefreshLightStack();
        _elapsed = 0f;
    }

    // 표시 시간(_elapsed)은 건드리지 않고 빛 스택 표시만 갱신
    public void RefreshLightStack()
    {
        if (_lightStackView != null)
        {
            _lightStackView.Show(_monster.LightStack);
        }
    }

    private void LateUpdate()
    {
        if (_monster == null)
        {
            Debug.LogError("Monster가 비어있습니다.");
            return;
        }

        Follow();

        UpdateTrail();

        _elapsed += Time.deltaTime;

        if (_elapsed >= _displayTime)
        {
            HpBarManager.Instance.Release(_monster);
        }
    }

    private void Follow()
    {
        // 몬스터 프리팹에 HpBarAnchor가 없는 경우 임의로 y position 지정
        transform.position = _monster.HpBarAnchor != null
            ? _monster.HpBarAnchor.position
            : _monster.transform.position + Vector3.up * FallbackHeight;

        if (_camera == null)
        {
            Debug.LogError("_camera가 비어있습니다.");
            return;
        }

        transform.rotation = _camera.rotation;
    }

    private void UpdateTrail()
    {
        if (_trailValue <= _slider.value) return;

        _trailDelayElapsed += Time.deltaTime;

        if (_trailDelayElapsed >= _trailDelay)
        {
            SetTrail(Mathf.MoveTowards(_trailValue, _slider.value, _trailSpeed * Time.deltaTime));
        }
    }

    private void SetTrail(float ratio)
    {
        _trailValue = ratio;
        _trailImage.fillAmount = _trailValue;
    }
}