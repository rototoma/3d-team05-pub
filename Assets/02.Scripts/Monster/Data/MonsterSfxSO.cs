using UnityEngine;

// 몬스터 종류별 효과음 설정 (읽기 전용)
// MonsterSfxFeedback이 참조해 몬스터 위치에서 3D로 재생한다
// 클립과 볼륨은 SoundManager에 등록한 몬스터 사운드 라이브러리(MonsterSoundLibrary)에 "{접두어}_{슬롯}" 키로 둔다
//   예: 접두어가 Spider면 Spider_WindUp, Spider_Damaged, Spider_Footstep ...
//   슬롯: WindUp, Strike, Damaged, Die, Paw, ChargeRun, Footstep, JumpSlamRise, JumpSlamLeap, JumpSlamLand, Ambient,
//         Burrow, UndergroundMove, Expose, DeathRise, DeathCollapseThud, DeathCollapseImpact
// 라이브러리에 없는 슬롯은 그 순간에 소리를 내지 않는다. 클립이 여러 개면 재생할 때마다 무작위로 하나를 고른다
// 공격은 선딜·판정 두 시점만 둔다. 후딜은 플레이어가 반격하는 시간이라 소리를 넣지 않는다
[CreateAssetMenu(fileName = "MonsterSfxSO", menuName = "Data/Monster/MonsterSfxSO")]
public class MonsterSfxSO : ScriptableObject
{
    [Header("사운드 라이브러리 키")]
    [Tooltip("키 접두어. 슬롯 이름과 _로 이어 키를 만든다 (예: Spider → Spider_Damaged)")]
    [SerializeField] private string _soundKeyPrefix;

    [Header("채널 제한")]
    [Tooltip("켜면 SoundManager의 분류별 동시 재생 제한을 받지 않고 이 몬스터의 AudioSource로 재생한다. " +
             "엘리트처럼 한 마리만 나오는 몬스터에 쓴다. 이때는 소리가 몬스터를 따라 움직인다")]
    [SerializeField] private bool _ignoreChannelLimit;

    [Header("돌진 (돌진형)")]
    [Tooltip("돌진이 끝나거나 끊길 때 발굽 소리가 잦아드는 시간(초). 0이면 바로 끊는다")]
    [SerializeField, Min(0f)] private float _chargeRunFadeOutTime = 0.3f;

    [Header("땅속 이동 (샌드웜)")]
    [Tooltip("땅속 이동 소리가 커지거나 작아지는 데 걸리는 시간(초). 땅속을 짧게 오갈 때 소리가 툭툭 끊기지 않게 한다")]
    [SerializeField, Min(0f)] private float _undergroundFadeTime = 0.3f;

    [Header("죽는 타격")]
    [Tooltip("켜면 마지막 타격(죽는 공격)에도 피격음을 낸다. 사망음이 죽는 순간이 아니라 사망 연출 중에 나는 몬스터(샌드웜)에 쓴다")]
    [SerializeField] private bool _playDamagedOnDeath;

    [Header("피격음 간격")]
    [Tooltip("피격음 사이 최소 간격(초). 0이면 맞을 때마다 낸다. 포효처럼 긴 피격음이 연타에 겹쳐 시끄러울 때 늘린다")]
    [SerializeField, Min(0f)] private float _damagedMinInterval = 0.3f;

    [Header("거리 감쇠 (덩치가 큰 몬스터는 넓게)")]
    [Tooltip("이 거리까지는 최대 볼륨으로 들린다")]
    [SerializeField] private float _minDistance = 3f;
    [Tooltip("이 거리부터는 들리지 않는다")]
    [SerializeField] private float _maxDistance = 25f;

    [Header("땅 소리 거리 감쇠 (샌드웜)")]
    [Tooltip("땅속 이동 소리와 사망 시 몸통이 땅에 떨어지는 소리(DeathCollapseThud·Impact)에 쓰는 최대 볼륨 거리. " +
             "머리가 땅속 깊이·멀리 있어도 들리도록 위 거리보다 넓게 둔다. 0이면 위 Min Distance를 쓴다")]
    [SerializeField, Min(0f)] private float _groundSoundMinDistance;
    [Tooltip("땅 소리가 들리지 않게 되는 거리. 0이면 위 Max Distance를 쓴다")]
    [SerializeField, Min(0f)] private float _groundSoundMaxDistance;

    public string SoundKeyPrefix => _soundKeyPrefix;
    public bool IgnoreChannelLimit => _ignoreChannelLimit;
    public float ChargeRunFadeOutTime => _chargeRunFadeOutTime;
    public float UndergroundFadeTime => _undergroundFadeTime;
    public float DamagedMinInterval => _damagedMinInterval;
    public bool PlayDamagedOnDeath => _playDamagedOnDeath;
    public float MinDistance => _minDistance;
    public float MaxDistance => _maxDistance;
    public float GroundSoundMinDistance => _groundSoundMinDistance > 0f ? _groundSoundMinDistance : _minDistance;
    public float GroundSoundMaxDistance => _groundSoundMaxDistance > 0f ? _groundSoundMaxDistance : _maxDistance;
}
