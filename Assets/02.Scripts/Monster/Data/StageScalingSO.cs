using System;
using UnityEngine;

// 스테이지별 몬스터 스탯 배율 (읽기 전용)
// 배율 1 = MonsterDataSO의 기준값 그대로
// 사용법 : 매니저가 GetHealthMultiplier(현재 스테이지 번호)로 배율을 구해 Monster.Init에 넘겨줌
[CreateAssetMenu(fileName = "StageScalingSO", menuName = "Data/Monster/StageScalingSO")]
public class StageScalingSO : ScriptableObject
{
    [Serializable]
    public struct StageScaling
    {
        public float HealthMultiplier;
        // TODO : 필요 시 DamageMultiplier, SpeedMultiplier 추가
    }

    [Tooltip("Element 0 = 스테이지 1, Element 1 = 스테이지 2, Element 2 = 스테이지 3")]
    [SerializeField]
    private StageScaling[] _stages = {
        new StageScaling { HealthMultiplier = 1f },
        new StageScaling { HealthMultiplier = 2f },
        new StageScaling { HealthMultiplier = 3f },
    };

    public int StageCount => _stages.Length;

    // stageNumber : 1부터 시작 (스테이지 1 = 1)
    public float GetHealthMultiplier(int stageNumber) => GetStage(stageNumber).HealthMultiplier;

    private StageScaling GetStage(int stageNumber)
    {
        if (_stages == null || _stages.Length == 0)
        {
            Debug.LogError($"{name} : 스테이지 배율 데이터가 비어 있습니다.");
            return new StageScaling { HealthMultiplier = 1f };
        }

        int index = stageNumber - 1;
        if (index < 0 || index >= _stages.Length)
        {
            Debug.LogError($"{name} : 스테이지 {stageNumber}의 배율 데이터가 없습니다. (1 ~ {_stages.Length})");
            index = Mathf.Clamp(index, 0, _stages.Length - 1);
        }

        return _stages[index];
    }
}