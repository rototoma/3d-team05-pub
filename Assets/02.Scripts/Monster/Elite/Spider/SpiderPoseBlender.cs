using System.Collections.Generic;
using DistantLands;
using UnityEngine;

// 거미 리그가 Animator ↔ 절차적 IK로 전환되는 순간의 자세를 짧게 섞는다. SpiderRigSwitcher가 붙이고 전환 때마다 호출한다.
//
// 섞지 않으면 생기는 문제 (피격으로 패턴이 끊길 때 특히 잘 보인다)
//  - Animator를 끄면 본은 마지막 애니메이션 자세로 굳는다. IK 스크립트는 일부만 다시 쓴다
//    (LegIK : 다리 3관절 회전, SinRotate : 몸통·복부 회전, BodyEffector : 몸통 높이를 천천히 따라감).
//    그래서 본 위치·다리 끝 본·몸통 높이는 끊긴 순간의 중간 자세로 남고, 다리·몸통 회전은 한 프레임 만에 튄다.
//  - 반대로 Animator를 켜는 순간에도 IK 자세에서 클립 첫 자세로 한 프레임 만에 튄다.
//  - 연속 피격이면 공격 시작(Animator) ↔ 피격(IK)이 짧은 간격으로 반복되어 리그가 계속 튄다.
//
// 모든 포즈 계산(Animator, IK 스크립트의 Update·LateUpdate)이 끝난 뒤에 실행되어
// 전환 직전에 보이던 자세 → 새 방식이 만든 자세로 섞는다.
// IK로 돌아갈 때 IK가 다루지 않는 채널은 기본 자세(프리팹 자세 = 클립의 시작·끝 자세)로 되돌린다.
[DefaultExecutionOrder(10000)]
public class SpiderPoseBlender : MonoBehaviour
{
    private Transform[] _bones;
    private Vector3[] _restPositions;
    private Quaternion[] _restRotations;
    private Vector3[] _restScales;
    private bool[] _ikDrivesRotation; // IK 상태에서 매 프레임 회전을 다시 쓰는 본 (LegIK·SinRotate)

    private Vector3[] _fromPositions;
    private Quaternion[] _fromRotations;
    private Vector3[] _fromScales;

    private int _bodyIndex = -1;     // BodyEffector가 높이를 정하는 몸통 본
    private BodyEffector _bodyEffector;

    private bool _isBlending;
    private bool _toProcedural;
    private float _duration;
    private float _elapsed;

    public bool IsBlending => _isBlending;

    // 기본 자세를 기록한다. Animator가 한 번도 포즈를 쓰기 전(Awake)에 불러야 프리팹 자세가 기록된다
    public void Init(Transform animatedRoot, SkinnedMeshRenderer skin, BodyEffector bodyEffector, LegIK[] legIKs, SinRotate[] sinRotates)
    {
        var bones = new List<Transform>();
        if (animatedRoot != null)
        {
            bones.Add(animatedRoot);
        }

        // 메시를 움직이는 본만 다룬다. 같은 계층에 있는 발 IK 목표·레이캐스트 기준점·콜라이더는 건드리지 않는다
        if (skin != null)
        {
            foreach (Transform bone in skin.bones)
            {
                if (bone != null && !bones.Contains(bone))
                {
                    bones.Add(bone);
                }
            }
        }

        _bones = bones.ToArray();
        int count = _bones.Length;
        _restPositions = new Vector3[count];
        _restRotations = new Quaternion[count];
        _restScales = new Vector3[count];
        _fromPositions = new Vector3[count];
        _fromRotations = new Quaternion[count];
        _fromScales = new Vector3[count];
        _ikDrivesRotation = new bool[count];

        var driven = new HashSet<Transform>();
        if (legIKs != null)
        {
            foreach (LegIK ik in legIKs)
            {
                if (ik == null) continue;

                driven.Add(ik.upperArm);
                driven.Add(ik.forearm);
                if (ik.handMatchesTargetRotation)
                {
                    driven.Add(ik.hand);
                }
            }
        }

        if (sinRotates != null)
        {
            foreach (SinRotate sinRotate in sinRotates)
            {
                if (sinRotate != null)
                {
                    driven.Add(sinRotate.transform);
                }
            }
        }

        _bodyEffector = bodyEffector;
        _bodyIndex = -1;

        for (int i = 0; i < count; i++)
        {
            Transform bone = _bones[i];
            _restPositions[i] = bone.localPosition;
            _restRotations[i] = bone.localRotation;
            _restScales[i] = bone.localScale;
            _ikDrivesRotation[i] = driven.Contains(bone);

            if (bodyEffector != null && bone == bodyEffector.transform)
            {
                _bodyIndex = i;
            }
        }
    }

    // 지금 보이는 자세에서 새 방식(toProcedural : IK / false : Animator)의 자세로 duration초 동안 섞기 시작한다
    public void BeginBlend(bool toProcedural, float duration)
    {
        if (_bones == null) return;

        _toProcedural = toProcedural;

        if (duration <= 0f)
        {
            _isBlending = false;
            if (toProcedural)
            {
                ApplyProceduralRest();
            }
            return;
        }

        for (int i = 0; i < _bones.Length; i++)
        {
            Transform bone = _bones[i];
            _fromPositions[i] = bone.localPosition;
            _fromRotations[i] = bone.localRotation;
            _fromScales[i] = bone.localScale;
        }

        _duration = duration;
        _elapsed = 0f;
        _isBlending = true;
    }

    private void OnDisable()
    {
        // 섞는 도중 비활성화(풀 반환)되면 IK가 다루지 않는 채널이 중간 값으로 남지 않게 마무리한다
        if (_isBlending && _toProcedural)
        {
            ApplyProceduralRest();
        }

        _isBlending = false;
    }

    private void LateUpdate()
    {
        if (!_isBlending) return;

        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _duration);
        float weight = t * t * (3f - 2f * t);

        for (int i = 0; i < _bones.Length; i++)
        {
            Transform bone = _bones[i];
            GetTargetPose(i, out Vector3 position, out Quaternion rotation, out Vector3 scale);

            bone.localPosition = Vector3.LerpUnclamped(_fromPositions[i], position, weight);
            bone.localRotation = Quaternion.SlerpUnclamped(_fromRotations[i], rotation, weight);
            bone.localScale = Vector3.LerpUnclamped(_fromScales[i], scale, weight);
        }

        if (t >= 1f)
        {
            _isBlending = false;
        }
    }

    // 이번 프레임에 새 방식이 만든 자세.
    // Animator : Animator가 모든 본을 매 프레임 다시 쓰므로 지금 값.
    // IK : IK가 회전을 쓰는 본은 지금 회전, 나머지 채널은 기본 자세. 몸통 높이는 BodyEffector가 수렴할 높이
    private void GetTargetPose(int index, out Vector3 position, out Quaternion rotation, out Vector3 scale)
    {
        Transform bone = _bones[index];

        if (!_toProcedural)
        {
            position = bone.localPosition;
            rotation = bone.localRotation;
            scale = bone.localScale;
            return;
        }

        rotation = _ikDrivesRotation[index] ? bone.localRotation : _restRotations[index];
        scale = _restScales[index];
        position = index == _bodyIndex ? GetBodyRestPosition() : _restPositions[index];
    }

    private void ApplyProceduralRest()
    {
        for (int i = 0; i < _bones.Length; i++)
        {
            Transform bone = _bones[i];
            bone.localPosition = i == _bodyIndex ? GetBodyRestPosition() : _restPositions[i];
            bone.localScale = _restScales[i];

            if (!_ikDrivesRotation[i])
            {
                bone.localRotation = _restRotations[i];
            }
        }
    }

    // BodyEffector가 매 프레임 따라가는 높이(발 IK 목표 평균 높이 + offset)에 몸통을 둔 로컬 위치.
    // BodyEffector는 높이만 아주 천천히 따라가므로, 패턴 도중 끊겨 몸이 내려가 있으면 몇 초 동안 처진 채로 남는다
    private Vector3 GetBodyRestPosition()
    {
        Vector3 rest = _restPositions[_bodyIndex];
        Transform parent = _bones[_bodyIndex].parent;

        if (_bodyEffector == null || parent == null || _bodyEffector.effectors == null || _bodyEffector.effectors.Length == 0)
        {
            return rest;
        }

        float height = 0f;
        int count = 0;
        foreach (Transform effector in _bodyEffector.effectors)
        {
            if (effector == null) continue;

            height += effector.position.y;
            count++;
        }

        if (count == 0) return rest;

        Vector3 world = parent.TransformPoint(rest);
        world.y = height / count + _bodyEffector.offset;
        return parent.InverseTransformPoint(world);
    }
}
