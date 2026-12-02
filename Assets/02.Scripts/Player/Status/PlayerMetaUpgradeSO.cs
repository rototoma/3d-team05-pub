using System;
using UnityEngine;

/// <summary>
/// 영구 강화 데이터(6번 문서). 선택지별 저장 키, 단계당 수치, 최대 단계를 담는다.
/// 수치는 모두 미확정 값이다. 저장은 PlayerPrefs 정수에 단계만 한다.
/// </summary>
[CreateAssetMenu(fileName = "PlayerMetaUpgradeSO", menuName = "Scriptable Objects/PlayerMetaUpgradeSO")]
public class PlayerMetaUpgradeSO : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        [SerializeField] private string _key;
        [SerializeField] private float _valuePerLevel;
        [SerializeField] private int _maxLevel = 10;

        public Entry(string key, float valuePerLevel, int maxLevel)
        {
            _key = key;
            _valuePerLevel = valuePerLevel;
            _maxLevel = maxLevel;
        }

        public string Key => _key;
        public float ValuePerLevel => _valuePerLevel;
        public int MaxLevel => _maxLevel;
    }

    [SerializeField] private Entry _maxHp = new Entry("meta_hp", 10f, 10);
    [SerializeField] private Entry _attackPower = new Entry("meta_atk", 1f, 10);
    [SerializeField] private Entry _moveSpeed = new Entry("meta_spd", 0.3f, 10);

    public Entry Get(MetaUpgradeType type)
    {
        switch (type)
        {
            case MetaUpgradeType.MaxHp:
            {
                return _maxHp;
            }
            case MetaUpgradeType.AttackPower:
            {
                return _attackPower;
            }
            case MetaUpgradeType.MoveSpeed:
            {
                return _moveSpeed;
            }
            default:
            {
                throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }
    }

    /// <summary>저장된 단계. 0 ~ 최대 단계로 제한한다.</summary>
    public int GetLevel(MetaUpgradeType type)
    {
        Entry entry = Get(type);
        return Mathf.Clamp(PlayerPrefs.GetInt(entry.Key, 0), 0, entry.MaxLevel);
    }

    /// <summary>저장된 단계에 따른 총 보너스 (단계 × 단계당 수치).</summary>
    public float GetBonus(MetaUpgradeType type)
    {
        return GetLevel(type) * Get(type).ValuePerLevel;
    }

    public bool IsMaxLevel(MetaUpgradeType type)
    {
        return GetLevel(type) >= Get(type).MaxLevel;
    }

    /// <summary>모든 선택지가 최대 단계이면 true. 이때 영구 강화 화면은 건너뛴다.</summary>
    public bool IsAllMaxLevel()
    {
        foreach (MetaUpgradeType type in Enum.GetValues(typeof(MetaUpgradeType)))
        {
            if (!IsMaxLevel(type))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>단계를 1 올리고 바로 저장한다. 이미 최대 단계이면 false.</summary>
    public bool TryLevelUp(MetaUpgradeType type)
    {
        if (IsMaxLevel(type))
        {
            return false;
        }

        PlayerPrefs.SetInt(Get(type).Key, GetLevel(type) + 1);
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>모든 선택지의 단계를 0으로 되돌리고 바로 저장한다.</summary>
    public void ResetAll()
    {
        foreach (MetaUpgradeType type in Enum.GetValues(typeof(MetaUpgradeType)))
        {
            PlayerPrefs.SetInt(Get(type).Key, 0);
        }

        PlayerPrefs.Save();
    }
}