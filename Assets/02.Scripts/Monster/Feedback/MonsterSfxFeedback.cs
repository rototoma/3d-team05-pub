using UnityEngine;
using UnityEngine.Audio;

// 몬스터 공격·피격·사망 효과음. MonsterFeedback이 애니메이션·VFX와 같은 순간에 호출한다.
// 단발음은 SoundManager.PlayMonsterSfx로 몬스터 위치에서 3D로 재생한다. SoundManager가 분류(MonsterSfxType)마다
// 동시 재생 수를 제한하므로 몬스터가 많아도 소리가 과하게 겹치지 않는다. 재생을 시작한 위치에서 나고 몬스터를 따라가지는 않는다.
// 돌진 발굽·땅속 이동처럼 몬스터를 따라가며 반복하는 소리만 이 몬스터의 AudioSource로 재생한다(클립·볼륨은 같은 라이브러리에서 가져온다).
// 키는 "{MonsterSfxSO 접두어}_{슬롯}"이고, 라이브러리에 없는 슬롯은 소리 없이 넘어간다.
// 엘리트처럼 한 마리만 나오는 몬스터(MonsterSfxSO.IgnoreChannelLimit)는 동시 재생 제한 없이 모든 소리를 이 몬스터의 AudioSource로 낸다.
// 이 컴포넌트가 없거나 SO가 비어 있는 몬스터는 효과음 없이 동작한다.
public class MonsterSfxFeedback : MonoBehaviour
{
    // 빛 폭발음은 몬스터 종류와 상관없이 공통 키 하나를 쓴다 (접두어를 붙이지 않는다)
    private const string LightBurstKey = "Monster_LightBurst";
    // 빛 폭발음은 터뜨린 스택이 많을수록 크게 낸다. 스택 1개일 때의 볼륨 배율이고, 최대 스택에서 1이 된다
    private const float LightBurstMinVolumeScale = 0.5f;

    [Tooltip("몬스터 종류별 효과음 설정")]
    [SerializeField] private MonsterSfxSO _sfxData;
    [Tooltip("이 몬스터가 직접 재생하는 반복 소리(돌진 발굽·땅속 이동)의 믹서. 비워 두면 믹서 없이 재생")]
    [SerializeField] private AudioMixerGroup _mixerGroup;
    [Tooltip("소리가 나는 위치. 비워 두면 이 오브젝트. 루트는 제자리에 있고 몸통만 움직이는 몬스터(샌드웜)는 머리 본을 넣는다")]
    [SerializeField] private Transform _soundOrigin;

    private string _windUpKey;
    private string _strikeKey;
    private string _damagedKey;
    private string _dieKey;
    private string _pawKey;
    private string _chargeRunKey;
    private string _footstepKey;
    private string _jumpSlamRiseKey;
    private string _jumpSlamLeapKey;
    private string _jumpSlamLandKey;
    private string _ambientKey;
    private string _burrowKey;
    private string _undergroundMoveKey;
    private string _exposeKey;
    private string _deathRiseKey;
    private string _deathCollapseThudKey;
    private string _deathCollapseImpactKey;

    // 공격이 끊기면 바로 멈춰야 하는 소리(선딜, 도약 낙하 상승)
    private SoundManager.MonsterSfxHandle _windUpHandle;
    private SoundManager.MonsterSfxHandle _jumpSlamRiseHandle;
    // 채널 제한을 받지 않는 몬스터가 쓰는 자기 소스들. 처음 쓸 때 만든다
    private AudioSource _oneShotSource; // 겹쳐 나도 되는 단발음 (PlayOneShot)
    private AudioSource _groundOneShotSource; // 땅에 떨어지는 단발음. 땅 소리 거리 감쇠(GroundSound*Distance)를 쓴다
    private AudioSource _windUpSource; // 공격이 끊기면 멈춰야 하는 선딜 소리
    private AudioSource _patternSource; // 공격이 끊기면 멈춰야 하는 도약 낙하 상승 소리
    // 돌진 중 발굽 소리처럼 멈출 때까지 반복하는 소리. 처음 쓸 때 만든다
    private AudioSource _loopSource;
    private float _chargeRunVolume; // 돌진 소리의 원래 볼륨. 잦아드는 속도를 정할 때 쓴다
    private bool _isChargeRunFading; // 돌진이 끝나 발굽 소리가 잦아드는 중
    // 땅속 이동 소리. 땅속을 짧게 오가며 자주 켜지고 꺼지므로 볼륨을 서서히 올리고 내린다. 처음 쓸 때 만든다
    private AudioSource _undergroundSource;
    private float _undergroundVolume;
    private bool _isMovingUnderground;
    private float _nextDamagedTime; // 피격음 최소 간격(DamagedMinInterval)용

    private void Awake()
    {
        if (_sfxData == null)
        {
            Debug.LogWarning($"{name} : _sfxData가 비어 있어 효과음 없이 동작합니다.", this);
            return;
        }

        string prefix = _sfxData.SoundKeyPrefix;
        if (string.IsNullOrEmpty(prefix))
        {
            Debug.LogWarning($"{name} : {_sfxData.name}의 키 접두어가 비어 있어 효과음 없이 동작합니다.", this);
            return;
        }

        _windUpKey = $"{prefix}_WindUp";
        _strikeKey = $"{prefix}_Strike";
        _damagedKey = $"{prefix}_Damaged";
        _dieKey = $"{prefix}_Die";
        _pawKey = $"{prefix}_Paw";
        _chargeRunKey = $"{prefix}_ChargeRun";
        _footstepKey = $"{prefix}_Footstep";
        _jumpSlamRiseKey = $"{prefix}_JumpSlamRise";
        _jumpSlamLeapKey = $"{prefix}_JumpSlamLeap";
        _jumpSlamLandKey = $"{prefix}_JumpSlamLand";
        _ambientKey = $"{prefix}_Ambient";
        _burrowKey = $"{prefix}_Burrow";
        _undergroundMoveKey = $"{prefix}_UndergroundMove";
        _exposeKey = $"{prefix}_Expose";
        _deathRiseKey = $"{prefix}_DeathRise";
        _deathCollapseThudKey = $"{prefix}_DeathCollapseThud";
        _deathCollapseImpactKey = $"{prefix}_DeathCollapseImpact";
    }

    private void OnDisable()
    {
        // 소리 일부는 SoundManager의 소스에서 나므로 몬스터가 꺼져도 저절로 멈추지 않는다
        StopWindUp();
        StopJumpSlamRise();
        // 꺼진 동안에는 Update가 돌지 않아 잦아들 수 없으므로 바로 끊는다
        StopChargeRunImmediately();

        _isMovingUnderground = false;
        if (_undergroundSource != null)
        {
            _undergroundSource.Stop();
            _undergroundSource.volume = 0f;
        }
    }

    private void Update()
    {
        if (_sfxData == null) return;

        UpdateChargeRunFade();
        UpdateUnderground();
    }

    // 돌진이 끝난 뒤 발굽 소리를 ChargeRunFadeOutTime에 걸쳐 줄이고, 다 줄면 멈춘다
    private void UpdateChargeRunFade()
    {
        if (!_isChargeRunFading || _loopSource == null) return;

        float fadeTime = Mathf.Max(0.01f, _sfxData.ChargeRunFadeOutTime);
        _loopSource.volume = Mathf.MoveTowards(_loopSource.volume, 0f, _chargeRunVolume / fadeTime * Time.deltaTime);
        if (_loopSource.volume <= 0f)
        {
            StopChargeRunImmediately();
        }
    }

    private void UpdateUnderground()
    {
        if (!_isMovingUnderground && _undergroundSource == null) return;

        if (_isMovingUnderground && (_undergroundSource == null || !_undergroundSource.isPlaying))
        {
            if (!SoundManager.TryGetClip(_undergroundMoveKey, out AudioClip clip, out float volume)) return;

            if (_undergroundSource == null)
            {
                // 머리가 땅속 깊이·멀리 있어도 들리도록 땅 소리 거리 감쇠를 쓴다
                _undergroundSource = CreateSource(_sfxData.GroundSoundMinDistance, _sfxData.GroundSoundMaxDistance);
                _undergroundSource.loop = true;
                _undergroundSource.volume = 0f;
            }

            _undergroundVolume = volume;
            _undergroundSource.clip = clip;
            // 매번 같은 지점부터 시작하면 반복이 티 나므로 아무 곳에서나 시작한다
            _undergroundSource.time = Random.Range(0f, clip.length);
            _undergroundSource.Play();
        }

        float target = _isMovingUnderground ? _undergroundVolume : 0f;
        float fadeTime = Mathf.Max(0.01f, _sfxData.UndergroundFadeTime);
        _undergroundSource.volume = Mathf.MoveTowards(_undergroundSource.volume, target, _undergroundVolume / fadeTime * Time.deltaTime);

        if (target <= 0f && _undergroundSource.volume <= 0f && _undergroundSource.isPlaying)
        {
            _undergroundSource.Stop();
        }
    }

    // 공격 선딜 시작 시. 피격·사망으로 공격이 끊기면 StopWindUp으로 바로 멈춘다
    public void PlayWindUp()
    {
        StopWindUp();
        if (IsUnlimited)
        {
            PlayLocal(ref _windUpSource, _windUpKey);
            return;
        }

        _windUpHandle = Play(_windUpKey, MonsterSfxType.WindUp);
    }

    // 공격이 끝나거나 끊길 때 호출. 정상적으로 판정까지 갔다면 선딜 소리는 이미 끝나 있다
    public void StopWindUp()
    {
        SoundManager.StopMonsterSfx(_windUpHandle);
        _windUpHandle = default;
        if (_windUpSource != null) _windUpSource.Stop();
    }

    // 공격 판정 순간 (근접 타격·투사체 발사)
    public void PlayStrike()
    {
        Play(_strikeKey, MonsterSfxType.Strike);
    }

    // 선딜 중 발로 땅을 긁을 때 (돌진형)
    public void PlayPaw()
    {
        Play(_pawKey, MonsterSfxType.Movement);
    }

    // 돌진 시작 시. StopChargeRun을 부를 때까지 몬스터를 따라가며 반복한다 (돌진형)
    public void PlayChargeRun()
    {
        if (_sfxData == null) return;
        if (!SoundManager.TryGetClip(_chargeRunKey, out AudioClip clip, out float volume)) return;

        if (_loopSource == null)
        {
            _loopSource = CreateSource();
            _loopSource.loop = true;
        }

        _isChargeRunFading = false;
        _chargeRunVolume = volume;
        _loopSource.clip = clip;
        _loopSource.volume = volume;
        _loopSource.Play();
    }

    // 돌진이 끝나거나 피격·사망으로 끊길 때. 발굽 소리가 ChargeRunFadeOutTime에 걸쳐 잦아들며 멈춘다
    public void StopChargeRun()
    {
        if (_loopSource == null || !_loopSource.isPlaying) return;

        if (_sfxData == null || _sfxData.ChargeRunFadeOutTime <= 0f)
        {
            StopChargeRunImmediately();
            return;
        }

        _isChargeRunFading = true;
    }

    private void StopChargeRunImmediately()
    {
        _isChargeRunFading = false;
        if (_loopSource == null) return;

        _loopSource.Stop();
        _loopSource.volume = _chargeRunVolume;
    }

    // 다리가 땅을 디딜 때 (엘리트·보스)
    public void PlayFootstep()
    {
        Play(_footstepKey, MonsterSfxType.Movement);
    }

    // 도약 낙하 선딜 : 줄을 타고 올라가기 시작할 때. 공격이 끊기면 StopJumpSlamRise로 바로 멈춘다
    public void PlayJumpSlamRise()
    {
        StopJumpSlamRise();
        if (IsUnlimited)
        {
            PlayLocal(ref _patternSource, _jumpSlamRiseKey);
            return;
        }

        _jumpSlamRiseHandle = Play(_jumpSlamRiseKey, MonsterSfxType.WindUp);
    }

    // 공격이 끝나거나 끊길 때. 정상적으로 착지까지 갔다면 상승 소리는 이미 끝나 있다
    public void StopJumpSlamRise()
    {
        SoundManager.StopMonsterSfx(_jumpSlamRiseHandle);
        _jumpSlamRiseHandle = default;
        if (_patternSource != null) _patternSource.Stop();
    }

    // 도약 낙하 : 대상에게 뛰어내리는 순간
    public void PlayJumpSlamLeap()
    {
        Play(_jumpSlamLeapKey, MonsterSfxType.Strike);
    }

    // 걸어 다니는 동안 가끔 (MonsterAmbientSfx가 호출)
    public void PlayAmbient()
    {
        Play(_ambientKey, MonsterSfxType.Movement);
    }

    // 도약 낙하 착지 순간
    public void PlayJumpSlamLand()
    {
        Play(_jumpSlamLandKey, MonsterSfxType.Strike);
    }

    // 땅을 뚫고 나오거나 다시 땅속으로 들어갈 때 (샌드웜)
    public void PlayBurrow()
    {
        Play(_burrowKey, MonsterSfxType.Strike);
    }

    // 땅속에서 움직이는 동안 true. 소리는 UndergroundFadeTime에 걸쳐 서서히 커지고 작아진다 (샌드웜)
    public void SetUndergroundMoving(bool isMoving)
    {
        _isMovingUnderground = isMoving;
    }

    // 연속 공격이 끝난 뒤 머리를 내밀고 버티기 시작할 때 (샌드웜)
    public void PlayExpose()
    {
        Play(_exposeKey, MonsterSfxType.Strike);
    }

    // 사망 연출 : 땅속에서 수직으로 다시 솟아오르기 시작할 때 (샌드웜)
    public void PlayDeathRise()
    {
        Play(_deathRiseKey, MonsterSfxType.Die);
    }

    // 사망 연출 : 쓰러지며 몸통 마디가 땅에 닿을 때 (샌드웜)
    public void PlayDeathCollapseThud()
    {
        PlayGround(_deathCollapseThudKey, MonsterSfxType.Die);
    }

    // 사망 연출 : 마지막으로 머리가 땅에 떨어질 때 (샌드웜)
    public void PlayDeathCollapseImpact()
    {
        PlayGround(_deathCollapseImpactKey, MonsterSfxType.Die);
    }

    public void PlayDamaged()
    {
        if (_sfxData == null) return;

        // 연타에 긴 피격음이 겹쳐 쌓이지 않도록 최소 간격 안의 피격은 소리를 내지 않는다
        if (Time.time < _nextDamagedTime) return;

        _nextDamagedTime = Time.time + _sfxData.DamagedMinInterval;
        Play(_damagedKey, MonsterSfxType.Damaged);
    }

    public void PlayDie()
    {
        Play(_dieKey, MonsterSfxType.Die);
    }

    // 마지막 타격(죽는 공격). MonsterSfxSO.PlayDamagedOnDeath를 켠 몬스터만 피격음을 낸다.
    // 죽는 순간이라 피격음 최소 간격은 따지지 않는다
    public void PlayDamagedOnDeath()
    {
        if (_sfxData == null || !_sfxData.PlayDamagedOnDeath) return;

        Play(_damagedKey, MonsterSfxType.Damaged);
    }

    // 쌓인 빛 스택이 어둠 공격에 터질 때. 몬스터 종류와 상관없이 같은 소리를 쓰고,
    // 터뜨린 스택(stack)이 최대 스택(maxStack)에 가까울수록 크게 낸다
    public void PlayLightBurst(int stack, int maxStack)
    {
        float ratio = maxStack > 1 ? Mathf.Clamp01((stack - 1f) / (maxStack - 1f)) : 1f;
        float volumeScale = Mathf.Lerp(LightBurstMinVolumeScale, 1f, ratio);
        Play(LightBurstKey, MonsterSfxType.LightBurst, volumeScale);
    }

    // 채널 제한을 받지 않는 몬스터(엘리트처럼 한 마리만 나오는 몬스터)인지
    private bool IsUnlimited => _sfxData != null && _sfxData.IgnoreChannelLimit;

    private Transform SoundOrigin => _soundOrigin != null ? _soundOrigin : transform;

    // 라이브러리에 없는 슬롯(이 몬스터가 쓰지 않는 소리)은 경고 없이 건너뛴다.
    // 채널 제한을 받지 않는 몬스터는 자기 소스에서 PlayOneShot으로 겹쳐 재생하므로 멈출 핸들이 없다
    // volumeScale은 라이브러리 볼륨에 곱하는 배율이다 (빛 폭발처럼 상황에 따라 크기를 바꿀 때)
    private SoundManager.MonsterSfxHandle Play(string key, MonsterSfxType type, float volumeScale = 1f)
    {
        if (_sfxData == null || !SoundManager.HasSound(key)) return default;

        if (IsUnlimited)
        {
            if (SoundManager.TryGetClip(key, out AudioClip clip, out float volume))
            {
                GetOrCreateSource(ref _oneShotSource).PlayOneShot(clip, volume * volumeScale);
            }

            return default;
        }

        return SoundManager.PlayMonsterSfx(key, type, SoundOrigin, _sfxData.MinDistance, _sfxData.MaxDistance,
            1f, volumeScale);
    }

    // 땅에 떨어지는 소리를 Play와 같은 방식으로 내되, 땅 소리 거리 감쇠(GroundSound*Distance)로 넓게 들리게 한다
    private void PlayGround(string key, MonsterSfxType type)
    {
        if (_sfxData == null || !SoundManager.HasSound(key)) return;

        if (IsUnlimited)
        {
            if (SoundManager.TryGetClip(key, out AudioClip clip, out float volume))
            {
                if (_groundOneShotSource == null)
                {
                    _groundOneShotSource = CreateSource(_sfxData.GroundSoundMinDistance, _sfxData.GroundSoundMaxDistance);
                }

                _groundOneShotSource.PlayOneShot(clip, volume);
            }

            return;
        }

        SoundManager.PlayMonsterSfx(key, type, SoundOrigin, _sfxData.GroundSoundMinDistance, _sfxData.GroundSoundMaxDistance);
    }

    // 멈출 수 있어야 하는 소리를 이 몬스터의 소스 하나에 재생한다. 같은 소스의 이전 소리는 끊긴다
    private void PlayLocal(ref AudioSource source, string key)
    {
        if (_sfxData == null || !SoundManager.TryGetClip(key, out AudioClip clip, out float volume)) return;

        AudioSource target = GetOrCreateSource(ref source);
        target.clip = clip;
        target.volume = volume;
        target.Play();
    }

    private AudioSource GetOrCreateSource(ref AudioSource source)
    {
        if (source == null) source = CreateSource();
        return source;
    }

    private AudioSource CreateSource()
    {
        return CreateSource(_sfxData.MinDistance, _sfxData.MaxDistance);
    }

    private AudioSource CreateSource(float minDistance, float maxDistance)
    {
        // 소리 위치를 따라 움직이도록 그 오브젝트에 붙인다
        AudioSource source = SoundOrigin.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = minDistance;
        source.maxDistance = Mathf.Max(minDistance, maxDistance);
        source.dopplerLevel = 0f;
        source.outputAudioMixerGroup = _mixerGroup;
        return source;
    }
}
