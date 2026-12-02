using System.Collections.Generic;
using UnityEngine;

// 게임에 등장하는 증강 전체 목록 (상세기획서 6번 문서 "증강 18종")
// 사용법 : AugmentationManager 등이 All로 후보를 뽑고, 효과 쪽은 Get(id)로 수치를 읽는다.
[CreateAssetMenu(fileName = "AugmentationDatabase", menuName = "Data/UI/AugmentationDatabase")]
public class AugmentationDatabaseSO : ScriptableObject
{
    [SerializeField] private List<AugmentationDataSO> _augmentations = new List<AugmentationDataSO>();

    private Dictionary<AugmentationId, AugmentationDataSO> _byId;

    public IReadOnlyList<AugmentationDataSO> All => _augmentations;

    public AugmentationDataSO Get(AugmentationId id)
    {
        BuildCache();
        if (_byId.TryGetValue(id, out AugmentationDataSO data)) return data;

        Debug.LogError($"{name} : 증강 {id}가 데이터베이스에 없습니다.", this);
        return null;
    }

    public bool TryGet(AugmentationId id, out AugmentationDataSO data)
    {
        BuildCache();
        return _byId.TryGetValue(id, out data);
    }

    public List<AugmentationDataSO> GetByType(AugmentationType type)
    {
        List<AugmentationDataSO> results = new List<AugmentationDataSO>();
        foreach (AugmentationDataSO data in _augmentations)
        {
            if (data != null && data.Type == type) results.Add(data);
        }

        return results;
    }

    private void BuildCache()
    {
        if (_byId != null) return;

        _byId = new Dictionary<AugmentationId, AugmentationDataSO>();
        foreach (AugmentationDataSO data in _augmentations)
        {
            if (data == null || data.Id == AugmentationId.None) continue;

            if (!_byId.TryAdd(data.Id, data))
            {
                Debug.LogError($"{name} : 증강 ID {data.Id}가 중복되었습니다. ({_byId[data.Id].name}, {data.name})", this);
            }
        }
    }

    private void OnEnable() => _byId = null;

    private void OnValidate()
    {
        _byId = null;

        HashSet<AugmentationId> ids = new HashSet<AugmentationId>();
        for (int i = 0; i < _augmentations.Count; i++)
        {
            AugmentationDataSO data = _augmentations[i];
            if (data == null)
            {
                Debug.LogWarning($"{name} : {nameof(_augmentations)}[{i}]이 비어 있습니다.", this);
                continue;
            }

            if (data.Id == AugmentationId.None)
            {
                Debug.LogWarning($"{name} : {data.name}의 ID가 None입니다.", this);
            }
            else if (!ids.Add(data.Id))
            {
                Debug.LogWarning($"{name} : 증강 ID {data.Id}가 중복되었습니다. ({data.name})", this);
            }
        }
    }
}
