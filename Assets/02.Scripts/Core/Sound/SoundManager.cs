using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>
/// 모든 씬의 소리 재생 창구. 첫 씬에 하나만 두면 씬이 바뀌어도 유지된다.
///
///   SoundManager.PlayBgm("Bgm_Stage1");   // 배경음 (1초 크로스페이드, 시간 정지 시 일시정지)
///   SoundManager.PlayBgm("Bgm_Boss", 3f); // 배경음 (크로스페이드 시간 지정)
///   SoundManager.StopBgm(2f);             // 배경음을 2초 동안 줄이며 끈다 (Timeline이 직접 음악을 트는 엔딩 등)
///   SoundManager.PlaySfx("Sword_Hit");    // 인게임 효과음 (시간 정지 시 일시정지)
///   SoundManager.PlayUiSfx("UI_Click");   // UI 효과음 (시간 정지와 무관하게 재생)
///   SoundManager.PlayUiSfx("UI_Card", 1.06f); // UI 효과음을 음 높이 배율을 바꿔 재생 (카드마다 조금씩 높아지는 소리 등)
///   SoundManager.PlayLoopSfx("Beam");     // 반복 효과음 시작 (StopLoopSfx로 끌 때까지 반복)
///   SoundManager.StopLoopSfx("Beam");     // 반복 효과음 끄기
///   SoundManager.PlaySfx("Sword_Hit", 1.2f); // 모든 재생 메서드는 마지막 매개변수로 pitch를 받는다(기본 1)
///   SoundManager.PlayMonsterSfx("Spider_Hit", MonsterSfxType.Damaged, transform); // 몬스터 위치에서 3D, 분류마다 동시 4개까지
///   var handle = SoundManager.PlayMonsterSfx("Spider_WindUp", MonsterSfxType.WindUp, transform, 3f, 25f);
///   SoundManager.StopMonsterSfx(handle);  // 공격이 끊겼을 때처럼 그 소리만 멈춘다(거리 감쇠도 몬스터마다 지정 가능)
///
/// 씬이 바뀌면 재생 중인 효과음(반복 효과음 포함)을 모두 끄고 씬 이동 효과음 하나만 재생한다. 배경음은 유지된다.
/// 볼륨은 SoundData에 적은 값 그대로 쓴다.
/// </summary>
public class SoundManager : MonoBehaviourSingleton<SoundManager>
{
    /// <summary>
    /// PlayMonsterSfx로 시작한 소리 하나를 가리킨다. StopMonsterSfx에 넘겨 그 소리만 멈출 때 쓴다.
    /// 소스는 다른 몬스터가 다시 쓸 수 있으므로, 재생 번호가 같을 때만 멈춘다.
    /// </summary>
    public readonly struct MonsterSfxHandle
    {
        internal readonly AudioSource Source;
        internal readonly int PlayId;

        internal MonsterSfxHandle(AudioSource source, int playId)
        {
            Source = source;
            PlayId = playId;
        }
    }

    private const float BgmFadeTime = 1f;
    // 몬스터 효과음은 분류마다 이 개수까지만 동시에 재생하고, 넘치는 요청은 무시한다.
    private const int MaxMonsterSfxPerType = 4;
    // 음 높이를 바꿔 재생하는 UI 소리용 AudioSource 수. pitch는 AudioSource 단위라 겹쳐 나는 소리끼리 나눠 쓴다
    private const int PitchedUiSourceCount = 4;

    [SerializeField] private SoundLibrarySO[] _libraries;

    // 비우면 씬 이동 효과음 재생 x
    [SerializeField] private string _sceneChangeSfxKey;

    [Header("오디오 믹서 (선택, 비워 두면 믹서 없이 재생)")]
    [SerializeField] private AudioMixerGroup _bgmGroup;
    [SerializeField] private AudioMixerGroup _sfxGroup;
    [SerializeField] private AudioMixerGroup _uiGroup;

    // 몬스터 효과음(3D)의 거리 감쇠. 최소 거리 안에서는 원래 크기, 최대 거리에서 0이 된다.
    [Header("몬스터 효과음 (3D)")]
    [SerializeField] private float _monsterSfxMinDistance = 5f;
    [SerializeField] private float _monsterSfxMaxDistance = 40f;

    private readonly Dictionary<string, SoundData> _soundMap = new Dictionary<string, SoundData>();
    private readonly AudioSource[] _bgmSources = new AudioSource[2];
    // 반복 효과음은 키마다 AudioSource 하나를 만들어 재사용한다.
    private readonly Dictionary<string, AudioSource> _loopSources = new Dictionary<string, AudioSource>();
    // pitch는 AudioSource 단위라 공용 소스(_sfxSource·_uiSource)에서 바꾸면 이미 나고 있는 소리까지 바뀐다.
    // 그래서 pitch가 1이 아닌 단발음은 이 목록의 소스에서 따로 재생하고, 끝나면 재사용한다.
    private readonly List<AudioSource> _pitchedSources = new List<AudioSource>();
    // 몬스터 효과음 분류마다 MaxMonsterSfxPerType개의 3D 소스. 모두 재생 중이면 새 요청을 무시한다.
    private readonly Dictionary<MonsterSfxType, AudioSource[]> _monsterSources =
        new Dictionary<MonsterSfxType, AudioSource[]>();
    // 몬스터 소스마다 마지막으로 시작한 재생 번호. StopMonsterSfx가 남의 소리를 멈추지 않게 한다.
    private readonly Dictionary<AudioSource, int> _monsterPlayIds = new Dictionary<AudioSource, int>();
    private int _nextMonsterPlayId;

    private readonly AudioSource[] _pitchedUiSources = new AudioSource[PitchedUiSourceCount];

    private AudioSource _sfxSource;
    private AudioSource _uiSource;
    private int _nextPitchedUiSource;
    private SoundData _currentBgm;
    private float _currentBgmPitch = 1f;
    private int _activeBgmIndex;
    private Coroutine _bgmFadeRoutine;

    protected override bool IsPersistent => true;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        BuildSoundMap();

        _bgmSources[0] = CreateSource("Bgm_0", _bgmGroup, false);
        _bgmSources[1] = CreateSource("Bgm_1", _bgmGroup, false);
        _sfxSource = CreateSource("Sfx", _sfxGroup, false);
        // UI 소리는 AudioListener.pause의 영향을 받지 않는다.
        _uiSource = CreateSource("Ui", _uiGroup, true);
        CreateMonsterSources();
        for (int i = 0; i < PitchedUiSourceCount; i++)
        {
            _pitchedUiSources[i] = CreateSource($"UiPitched_{i}", _uiGroup, true);
        }

        SceneManager.sceneUnloaded += HandleSceneUnloaded;
    }

    protected override void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
            AudioListener.pause = false;
        }

        base.OnDestroy();
    }

    private void Update()
    {
        // 시간이 멈추면 배경음·인게임 효과음을 일시정지한다. UI 소리는 계속 재생된다.
        bool isTimeStopped = Time.timeScale == 0f;
        if (AudioListener.pause != isTimeStopped)
        {
            AudioListener.pause = isTimeStopped;
        }

        // 배경음이 끝나기 1초 전(실제 시간 기준)부터 같은 키의 다음 곡(클립이 여러 개면 무작위)으로 페이드한다.
        // pitch가 바뀌면 클립이 그만큼 빠르거나 느리게 흐르므로 남은 클립 시간을 pitch로 나눈다.
        AudioSource activeBgm = _bgmSources[_activeBgmIndex];
        if (_currentBgm != null
            && _bgmFadeRoutine == null
            && activeBgm.clip != null
            && (activeBgm.clip.length - activeBgm.time) / Mathf.Max(0.01f, Mathf.Abs(activeBgm.pitch)) <= BgmFadeTime)
        {
            CrossFadeBgm(_currentBgm, BgmFadeTime, _currentBgmPitch);
        }
    }

    /// <summary>
    /// 배경음을 fadeTime초 동안 크로스페이드해 재생한다(기본 1초).
    /// 같은 키가 이미 재생 중이면 다시 틀지 않고 pitch만 바꾼다.
    /// </summary>
    public static void PlayBgm(string key, float fadeTime = BgmFadeTime, float pitch = 1f)
    {
        if (!HasInstance) return;
        if (!Instance.TryGetSound(key, out SoundData data)) return;

        if (data == Instance._currentBgm)
        {
            Instance._currentBgmPitch = pitch;
            Instance._bgmSources[Instance._activeBgmIndex].pitch = pitch;
            return;
        }

        Instance.CrossFadeBgm(data, fadeTime, pitch);
    }

    /// <summary>
    /// 재생 중인 배경음을 fadeTime초 동안 줄인 뒤 끈다(기본 1초).
    /// 끈 뒤에는 자동 반복도 멈추고, 다음 PlayBgm 호출 때 처음부터 다시 재생된다.
    /// </summary>
    public static void StopBgm(float fadeTime = BgmFadeTime)
    {
        if (!HasInstance) return;

        Instance.FadeOutBgm(fadeTime);
    }

    /// <summary>인게임 효과음을 재생한다. 시간 정지 중에는 멈춰 있다.</summary>
    public static void PlaySfx(string key, float pitch = 1f)
    {
        if (!HasInstance) return;
        Instance.PlayOneShot(Instance._sfxSource, key, pitch);
    }

    /// <summary>UI 효과음을 재생한다. 시간 정지 중에도 재생된다.</summary>
    public static void PlayUiSfx(string key, float pitch = 1f)
    {
        if (!HasInstance) return;
        Instance.PlayOneShot(Instance._uiSource, key, pitch);
    }

    /// <summary>
    /// 인게임 반복 효과음을 시작한다(광선 채널링 등). StopLoopSfx를 부를 때까지 반복되며, 시간 정지 중에는 멈춰 있다.
    /// 같은 키가 이미 재생 중이면 다시 틀지 않고 pitch만 바꾸므로 매 프레임 불러도 겹치지 않는다.
    /// </summary>
    public static void PlayLoopSfx(string key, float pitch = 1f)
    {
        if (!HasInstance) return;
        Instance.PlayLoop(key, pitch);
    }

    /// <summary>
    /// 몬스터 효과음을 target 위치에서 3D로 재생한다. 몬스터 종류와 상관없이 분류(type)마다 동시에 최대 4개까지만 재생되고,
    /// 넘치는 요청은 무시한다(한 번에 여러 마리를 때려도 소리가 과하게 겹치지 않게). 시간 정지 중에는 멈춰 있다.
    /// 재생을 시작한 순간의 target 위치에서 나며, 이후 target이 움직여도 따라가지 않는다.
    /// </summary>
    public static MonsterSfxHandle PlayMonsterSfx(string key, MonsterSfxType type, Transform target, float pitch = 1f)
    {
        if (!HasInstance || target == null) return default;

        return Instance.PlayMonster(key, type, target.position, Instance._monsterSfxMinDistance,
            Instance._monsterSfxMaxDistance, pitch, 1f);
    }

    /// <summary>
    /// PlayMonsterSfx와 같지만 거리 감쇠를 몬스터마다 정한다. 덩치가 큰 몬스터는 멀리서도 들리게 넓게 준다.
    /// minDistance 안에서는 원래 크기, maxDistance에서 0이 된다.
    /// volumeScale은 SoundData 볼륨에 곱하는 배율이다(쌓인 빛 스택만큼 크게 터지는 소리 등, 기본 1).
    /// </summary>
    public static MonsterSfxHandle PlayMonsterSfx(string key, MonsterSfxType type, Transform target,
        float minDistance, float maxDistance, float pitch = 1f, float volumeScale = 1f)
    {
        if (!HasInstance || target == null) return default;

        return Instance.PlayMonster(key, type, target.position, minDistance, maxDistance, pitch, volumeScale);
    }

    /// <summary>
    /// PlayMonsterSfx와 같지만 Transform 대신 위치를 받는다. 몬스터가 아직 없는 소환 위치처럼 따라갈 대상이 없을 때 쓴다.
    /// </summary>
    public static MonsterSfxHandle PlayMonsterSfx(string key, MonsterSfxType type, Vector3 position, float pitch = 1f)
    {
        if (!HasInstance) return default;

        return Instance.PlayMonster(key, type, position, Instance._monsterSfxMinDistance,
            Instance._monsterSfxMaxDistance, pitch, 1f);
    }

    /// <summary>PlayMonsterSfx로 시작한 소리를 멈춘다. 이미 끝났거나 그 소스를 다른 소리가 쓰고 있으면 아무것도 하지 않는다.</summary>
    public static void StopMonsterSfx(MonsterSfxHandle handle)
    {
        if (!HasInstance || handle.Source == null) return;

        if (Instance._monsterPlayIds.TryGetValue(handle.Source, out int playId) && playId == handle.PlayId)
        {
            handle.Source.Stop();
        }
    }

    /// <summary>key가 등록되어 있는지. 몬스터마다 쓰지 않는 슬롯은 경고 없이 건너뛸 때 쓴다.</summary>
    public static bool HasSound(string key)
    {
        return HasInstance && !string.IsNullOrEmpty(key) && Instance._soundMap.ContainsKey(key);
    }

    /// <summary>
    /// key의 클립(여러 개면 무작위 하나)과 볼륨을 돌려준다. 등록되지 않았으면 경고 없이 false.
    /// 돌진하는 동안의 발굽 소리처럼 움직이는 대상을 따라가며 반복해야 해서 직접 AudioSource로 재생하는 소리에 쓴다.
    /// </summary>
    public static bool TryGetClip(string key, out AudioClip clip, out float volume)
    {
        clip = null;
        volume = 0f;
        if (!HasSound(key)) return false;

        SoundData data = Instance._soundMap[key];
        clip = data.PickClip();
        volume = data.Volume;
        return clip != null;
    }

    /// <summary>PlayLoopSfx로 시작한 반복 효과음을 끈다. 재생 중이 아니면 아무것도 하지 않는다.</summary>
    public static void StopLoopSfx(string key)
    {
        if (!HasInstance || string.IsNullOrEmpty(key)) return;

        if (Instance._loopSources.TryGetValue(key, out AudioSource source))
        {
            source.Stop();
        }
    }

    private void PlayLoop(string key, float pitch)
    {
        if (!string.IsNullOrEmpty(key)
            && _loopSources.TryGetValue(key, out AudioSource source)
            && source.isPlaying)
        {
            source.pitch = pitch;
            return;
        }

        if (!TryGetSound(key, out SoundData data)) return;

        AudioClip clip = data.PickClip();
        if (clip == null) return;

        if (!_loopSources.TryGetValue(key, out source))
        {
            source = CreateSource($"Loop_{key}", _sfxGroup, false);
            source.loop = true;
            _loopSources.Add(key, source);
        }

        source.clip = clip;
        source.volume = data.Volume;
        source.pitch = pitch;
        source.Play();
    }

    private void HandleSceneUnloaded(Scene scene)
    {
        _sfxSource.Stop();
        _uiSource.Stop();
        foreach (AudioSource pitchedSource in _pitchedUiSources)
        {
            pitchedSource.Stop();
        }

        foreach (AudioSource loopSource in _loopSources.Values)
        {
            loopSource.Stop();
        }

        foreach (AudioSource pitchedSource in _pitchedSources)
        {
            pitchedSource.Stop();
        }

        foreach (AudioSource[] monsterSources in _monsterSources.Values)
        {
            foreach (AudioSource monsterSource in monsterSources)
            {
                monsterSource.Stop();
            }
        }

        if (!string.IsNullOrEmpty(_sceneChangeSfxKey))
        {
            PlayOneShot(_uiSource, _sceneChangeSfxKey, 1f);
        }
    }

    private void PlayOneShot(AudioSource source, string key, float pitch)
    {
        if (!TryGetSound(key, out SoundData data)) return;

        AudioClip clip = data.PickClip();
        if (clip == null) return;

        if (Mathf.Approximately(pitch, 1f))
        {
            source.PlayOneShot(clip, data.Volume);
            return;
        }

        AudioSource pitched = GetPitchedSource(source);
        pitched.clip = clip;
        pitched.volume = data.Volume;
        pitched.pitch = pitch;
        pitched.Play();
    }

    private MonsterSfxHandle PlayMonster(string key, MonsterSfxType type, Vector3 position, float minDistance,
        float maxDistance, float pitch, float volumeScale)
    {
        if (!_monsterSources.TryGetValue(type, out AudioSource[] sources)) return default;

        // 쉬고 있는 소스가 없으면 이미 4개가 재생 중이므로 이번 요청은 무시한다.
        AudioSource source = null;
        foreach (AudioSource candidate in sources)
        {
            if (!candidate.isPlaying)
            {
                source = candidate;
                break;
            }
        }

        if (source == null) return default;
        if (!TryGetSound(key, out SoundData data)) return default;

        AudioClip clip = data.PickClip();
        if (clip == null) return default;

        source.transform.position = position;
        source.minDistance = minDistance;
        source.maxDistance = Mathf.Max(minDistance, maxDistance);
        source.clip = clip;
        source.volume = data.Volume * Mathf.Max(0f, volumeScale);
        source.pitch = pitch;
        source.Play();

        _nextMonsterPlayId++;
        _monsterPlayIds[source] = _nextMonsterPlayId;
        return new MonsterSfxHandle(source, _nextMonsterPlayId);
    }

    private void CreateMonsterSources()
    {
        foreach (MonsterSfxType type in System.Enum.GetValues(typeof(MonsterSfxType)))
        {
            AudioSource[] sources = new AudioSource[MaxMonsterSfxPerType];
            for (int i = 0; i < sources.Length; i++)
            {
                AudioSource source = CreateSource($"Monster_{type}_{i}", _sfxGroup, false);
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = _monsterSfxMinDistance;
                source.maxDistance = _monsterSfxMaxDistance;
                source.dopplerLevel = 0f;
                sources[i] = source;
            }

            _monsterSources.Add(type, sources);
        }
    }

    // baseSource(_sfxSource 또는 _uiSource)와 같은 설정으로 쉬고 있는 소스를 돌려준다. 없으면 새로 만든다.
    private AudioSource GetPitchedSource(AudioSource baseSource)
    {
        // UI 소리는 전용 소스를 돌아가며 쓴다. 같은 AudioSource에서 pitch를 바꾸면 이미 나고 있는 소리까지 바뀌기 때문이다.
        if (baseSource == _uiSource)
        {
            AudioSource uiSource = _pitchedUiSources[_nextPitchedUiSource];
            _nextPitchedUiSource = (_nextPitchedUiSource + 1) % PitchedUiSourceCount;
            return uiSource;
        }

        foreach (AudioSource pitchedSource in _pitchedSources)
        {
            if (!pitchedSource.isPlaying && pitchedSource.ignoreListenerPause == baseSource.ignoreListenerPause)
            {
                pitchedSource.outputAudioMixerGroup = baseSource.outputAudioMixerGroup;
                return pitchedSource;
            }
        }

        AudioSource created = CreateSource($"Pitched_{_pitchedSources.Count}", baseSource.outputAudioMixerGroup,
            baseSource.ignoreListenerPause);
        _pitchedSources.Add(created);
        return created;
    }

    private void CrossFadeBgm(SoundData data, float fadeTime, float pitch)
    {
        AudioClip clip = data.PickClip();
        if (clip == null) return;

        if (_bgmFadeRoutine != null)
        {
            StopCoroutine(_bgmFadeRoutine);
        }

        AudioSource from = _bgmSources[_activeBgmIndex];
        _activeBgmIndex = 1 - _activeBgmIndex;
        AudioSource to = _bgmSources[_activeBgmIndex];

        to.clip = clip;
        to.volume = 0f;
        to.pitch = pitch;
        to.Play();
        _currentBgm = data;
        _currentBgmPitch = pitch;
        _bgmFadeRoutine = StartCoroutine(CrossFadeBgmRoutine(from, to, data.Volume, Mathf.Max(0f, fadeTime)));
    }

    private IEnumerator CrossFadeBgmRoutine(AudioSource from, AudioSource to, float targetVolume, float fadeTime)
    {
        float fromStartVolume = from.volume;
        float elapsed = 0f;

        // 게임 시간 기준이라 시간 정지 중에는 페이드도 멈춘다.
        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeTime;
            from.volume = Mathf.Lerp(fromStartVolume, 0f, t);
            to.volume = Mathf.Lerp(0f, targetVolume, t);
            yield return null;
        }

        from.Stop();
        from.clip = null;
        to.volume = targetVolume;
        _bgmFadeRoutine = null;
    }

    private void FadeOutBgm(float fadeTime)
    {
        if (_bgmFadeRoutine != null)
        {
            StopCoroutine(_bgmFadeRoutine);
        }

        _currentBgm = null;
        _currentBgmPitch = 1f;
        _bgmFadeRoutine = StartCoroutine(FadeOutBgmRoutine(Mathf.Max(0f, fadeTime)));
    }

    // 크로스페이드 도중에 불려도 두 소스를 함께 줄여 끈다.
    private IEnumerator FadeOutBgmRoutine(float fadeTime)
    {
        float[] startVolumes = { _bgmSources[0].volume, _bgmSources[1].volume };
        float elapsed = 0f;

        // 게임 시간 기준이라 시간 정지 중에는 페이드도 멈춘다.
        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeTime;
            for (int i = 0; i < _bgmSources.Length; i++)
            {
                _bgmSources[i].volume = Mathf.Lerp(startVolumes[i], 0f, t);
            }

            yield return null;
        }

        foreach (AudioSource source in _bgmSources)
        {
            source.Stop();
            source.clip = null;
            source.volume = 0f;
        }

        _bgmFadeRoutine = null;
    }

    private bool TryGetSound(string key, out SoundData data)
    {
        if (!string.IsNullOrEmpty(key) && _soundMap.TryGetValue(key, out data)) return true;

        Debug.LogWarning($"[SoundManager] 등록되지 않은 키입니다: '{key}'");
        data = null;
        return false;
    }

    private void BuildSoundMap()
    {
        if (_libraries == null) return;

        foreach (SoundLibrarySO library in _libraries)
        {
            if (library == null) continue;

            foreach (SoundData data in library.Sounds)
            {
                if (data == null || string.IsNullOrEmpty(data.Key)) continue;

                if (!_soundMap.TryAdd(data.Key, data))
                {
                    Debug.LogWarning($"[SoundManager] 키 '{data.Key}'가 중복되어 '{library.name}'의 항목을 무시합니다.", library);
                }
            }
        }
    }

    private AudioSource CreateSource(string sourceName, AudioMixerGroup group, bool ignoreListenerPause)
    {
        GameObject sourceObject = new GameObject(sourceName);
        sourceObject.transform.SetParent(transform, false);

        AudioSource source = sourceObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.outputAudioMixerGroup = group;
        source.ignoreListenerPause = ignoreListenerPause;
        return source;
    }
}