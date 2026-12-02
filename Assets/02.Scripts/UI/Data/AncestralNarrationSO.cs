using UnityEngine;

/// <summary>
/// 선조 기사 나레이션 한 상황의 데이터. 재생할 소리의 키(SoundLibrarySO)와 화면에 띄울 자막을 모아 둔다.
/// 상황마다 하나씩 만들어 UI_AncestralNarration에 등록한다.
/// 생성: Project 창 우클릭 → Create → UI → Ancestral Narration.
/// </summary>
[CreateAssetMenu(fileName = "AncestralNarration", menuName = "UI/Ancestral Narration")]
public class AncestralNarrationSO : ScriptableObject
{
    [SerializeField] private AncestralNarrationSituation _situation;
    [Tooltip("SoundLibrarySO(AncestralTextLibrary)에 등록된 키")]
    [SerializeField] private string _soundKey;
    [Tooltip("화면에 띄울 한국어 자막")]
    [SerializeField, TextArea] private string _subtitle;
    [Tooltip("체크하면 한 런에서 한 번만 재생한다. 런은 스테이지 1 입장에서 시작한다.")]
    [SerializeField] private bool _playOncePerRun;
    [Tooltip("한 번 재생한 뒤 다시 재생하지 않는 시간(초, 실제 시간). 0이면 제한 없음")]
    [SerializeField, Min(0f)] private float _cooldownSeconds;

    public AncestralNarrationSituation Situation => _situation;
    public string SoundKey => _soundKey;
    public string Subtitle => _subtitle;
    public bool PlayOncePerRun => _playOncePerRun;
    public float CooldownSeconds => _cooldownSeconds;
}
