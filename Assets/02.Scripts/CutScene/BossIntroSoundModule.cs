using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// 보스 등장 컷신의 소리를 맡는다. BossIntroCutscene과 같은 오브젝트(PlayableDirector가 있는 곳)에 둔다.
/// 배경음만 SoundManager로 틀고, 컷신 효과음은 Timeline의 AudioTrack(자식 CutsceneAudio의 AudioSource에 바인딩)이 낸다.
/// - 씬에 들어오면 바람 배경음을 튼다.
/// - 보스 배경음은 이름 띠(UI_BossIntroNameBanner)가 다 사라질 때 튼다. 컷신이 그 전에 끊기면 재생이 끝날 때 대신 튼다.
/// </summary>
public class BossIntroSoundModule : MonoBehaviour
{
    [SerializeField] private PlayableDirector _director;

    [Header("BGM")]
    [Tooltip("씬에 들어오면 트는 배경음 (바람 소리)")]
    [SerializeField] private string _ambientBgmKey = "BossWindBGM";
    [Tooltip("컷신이 끝날 때까지 보스 배경음이 나오지 않았으면 트는 배경음. UI_BossIntroNameBanner의 배경음 키와 같게 둔다")]
    [SerializeField] private string _battleBgmKey = "BossBGM";
    [Tooltip("위 배경음의 크로스페이드 시간(초). 확정 전 값")]
    [SerializeField] private float _battleBgmFadeTime = 3f;

    private void Awake()
    {
        if (_director == null)
        {
            _director = GetComponent<PlayableDirector>();
        }

        if (_director != null)
        {
            _director.stopped += HandleDirectorStopped;
        }
    }

    private void Start()
    {
        if (!string.IsNullOrEmpty(_ambientBgmKey))
        {
            SoundManager.PlayBgm(_ambientBgmKey);
        }
    }

    private void OnDestroy()
    {
        if (_director != null)
        {
            _director.stopped -= HandleDirectorStopped;
        }
    }

    // 이미 같은 배경음이 나오고 있으면 SoundManager.PlayBgm이 무시한다.
    private void HandleDirectorStopped(PlayableDirector director)
    {
        if (!string.IsNullOrEmpty(_battleBgmKey))
        {
            SoundManager.PlayBgm(_battleBgmKey, _battleBgmFadeTime);
        }
    }
}
