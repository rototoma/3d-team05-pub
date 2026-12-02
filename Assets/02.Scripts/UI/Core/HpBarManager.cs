using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// HpBar를 풀링하여 피격당한 몬스터 위에 HpBar를 띄운다.
public class HpBarManager : MonoBehaviour
{
    private static HpBarManager _instance;
    public static HpBarManager Instance => _instance;

    [SerializeField] private HpBar _hpBarPrefab;
    [SerializeField] private Canvas _canvas; // 모든 HpBar가 공유하는 World Space Canvas
    [SerializeField] private float _hideDelay = 10f;
    [SerializeField] private int _prewarmAmount = 70; // 사전에 생성할 갯수

    private ObjectPool<HpBar> _pool;

    // HpBar가 어떤 몬스터에 위치해 있는지
    private Dictionary<Monster, HpBar> _actives = new Dictionary<Monster, HpBar>();

    public float HideDelay => _hideDelay;

    private void Awake()
    {
        if (_instance != null)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;

        _pool = new ObjectPool<HpBar>(
            () => Instantiate(_hpBarPrefab, _canvas.transform),
            hpBar => hpBar.gameObject.SetActive(true),
            hpBar => hpBar.gameObject.SetActive(false),
            hpBar => Destroy(hpBar.gameObject),
            true,
            _prewarmAmount
        );
    }

    // 피격시 HpBar를 Pool에서 가져와 Dictionary에 추가
    // previousHealth : 이번 피해를 받기 전 체력. 새로 띄우는 바가 이 값에서 잔상을 시작한다
    public void OnDamaged(Monster monster, float previousHealth)
    {
        if (!_actives.TryGetValue(monster, out HpBar bar))
        {
            bar = _pool.Get();
            bar.Bind(monster, previousHealth);
            _actives.Add(monster, bar);
        }

        bar.Refresh();
    }

    // 풀에서 반환하고 딕셔너리에서 삭제
    public void Release(Monster monster)
    {
        if (!_actives.Remove(monster, out HpBar bar))
        {
            return;
        }

        // 씬 종료 시 HpBar가 몬스터보다 먼저 파괴될 수 있음
        if (bar == null)
        {
            return;
        }

        _pool.Release(bar);
    }

    // 피격 없이 빛 스택이 바뀔 때(시간 경과로 감소 등) 호출. 바가 떠 있는 경우에만 갱신
    public void OnLightStackChanged(Monster monster)
    {
        if (_actives.TryGetValue(monster, out HpBar bar))
        {
            bar.RefreshLightStack();
        }
    }
}