using System;
using UnityEngine;

/// <summary>
/// 몬스터 연출에서 쓰는 카메라 흔들림 설정. 몬스터 컴포넌트에 SerializeField로 두고 인스펙터에서 세기를 조절한다.
/// 흔들림 자체는 CameraController.Shake가 처리하고, 여기서는 플레이어와의 거리에 따라 세기만 줄인다.
/// 멀리서 일어난 일로 화면이 똑같이 흔들리지 않도록 하기 위함이다.
/// </summary>
[Serializable]
public struct MonsterCameraShake
{
    [Tooltip("최대 흔들림 세기(m). 0이면 흔들지 않는다")]
    [SerializeField, Min(0f)] private float _amplitude;
    [Tooltip("흔들림이 줄어들어 멈추기까지 걸리는 시간(초)")]
    [SerializeField, Min(0f)] private float _duration;
    [Tooltip("플레이어가 이 거리(m) 안에 있으면 최대 세기로 흔든다")]
    [SerializeField, Min(0f)] private float _fullStrengthDistance;
    [Tooltip("플레이어가 이 거리(m) 밖에 있으면 흔들지 않는다. 그 사이는 거리에 따라 약해진다")]
    [SerializeField, Min(0f)] private float _maxDistance;

    public MonsterCameraShake(float amplitude, float duration, float fullStrengthDistance, float maxDistance)
    {
        _amplitude = amplitude;
        _duration = duration;
        _fullStrengthDistance = fullStrengthDistance;
        _maxDistance = maxDistance;
    }

    /// <summary>source 위치에서 일어난 일로 카메라를 흔든다. 카메라가 없는 씬에서는 아무것도 하지 않는다.</summary>
    public void Play(Vector3 source)
    {
        if (_amplitude <= 0f || _duration <= 0f) return;

        CameraController cameraController = CameraController.Instance;
        if (cameraController == null) return;

        // 카메라가 따라가는 대상(플레이어)과의 거리로 세기를 정한다. 대상이 없으면 카메라 위치를 쓴다
        Transform listener = cameraController.Target != null ? cameraController.Target : cameraController.transform;
        float distance = Vector3.Distance(listener.position, source);

        float strength = 1f;
        if (distance > _fullStrengthDistance)
        {
            strength = _maxDistance > _fullStrengthDistance
                ? 1f - Mathf.InverseLerp(_fullStrengthDistance, _maxDistance, distance)
                : 0f;
        }

        if (strength <= 0f) return;

        cameraController.Shake(_amplitude * strength, _duration);
    }
}
