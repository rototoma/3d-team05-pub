using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 키 → 소리 설정 목록. 파트별(플레이어·몬스터·보스·UI 등)로 하나씩 만들어 SoundManager에 등록하면
/// 같은 에셋을 여러 명이 동시에 고쳐 병합 충돌이 나는 일을 줄일 수 있다.
/// 생성: Project 창 우클릭 → Create → Sound → Sound Library.
/// </summary>
[CreateAssetMenu(fileName = "SoundLibrary", menuName = "Sound/Sound Library")]
public class SoundLibrarySO : ScriptableObject
{
    [SerializeField] private SoundData[] _sounds = Array.Empty<SoundData>();

    public IReadOnlyList<SoundData> Sounds => _sounds;
}
