using UnityEngine;

// 거미줄 뭉치 발사 패턴. 선딜이 끝난 순간 대상을 향해 거미줄 뭉치 투사체를 쏜다
[CreateAssetMenu(fileName = "WebShotPatternSO", menuName = "Data/Monster/Elite Pattern/WebShotPatternSO")]
public class WebShotPatternSO : EliteAttackPatternSO
{
    [Header("거미줄 뭉치")]
    [Tooltip("거미줄 뭉치 투사체 프리팹")]
    [SerializeField] private WebProjectile _projectilePrefab;
    [Tooltip("투사체 속도(m/s)")]
    [SerializeField, Min(0.1f)] private float _projectileSpeed = 12f;
    [Tooltip("조준 높이. 대상 발밑에서 이만큼 위를 향해 쏜다(m)")]
    [SerializeField] private float _aimHeight = 1f;

    public WebProjectile ProjectilePrefab => _projectilePrefab;
    public float ProjectileSpeed => _projectileSpeed;
    public float AimHeight => _aimHeight;
}
