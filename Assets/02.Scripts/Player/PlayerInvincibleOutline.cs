using UnityEngine;

/// <summary>
/// 플레이어가 스킬 무적(돌진·그림자 난무·그림자 은신·낙하 리스폰 등) 중일 때 MeshOutlineVFX로 아웃라인을 띄운다.
/// 회피 무적과 피격 후 무적은 짧고 자주 일어나 깜빡임처럼 보이므로 제외한다.
/// 아웃라인 색·두께·페이드는 MeshOutlineVFX에 지정한 값을 그대로 쓴다.
/// </summary>
[RequireComponent(typeof(PlayerStatus))]
public class PlayerInvincibleOutline : MonoBehaviour
{
    [Tooltip("켜고 끌 아웃라인. 비워 두면 자식에서 찾는다")]
    [SerializeField] private MeshOutlineVFX _outline;

    private PlayerStatus _status;
    private DarkUltimateAttack _darkUltimate;

    private void Awake()
    {
        _status = GetComponent<PlayerStatus>();
        _darkUltimate = GetComponent<DarkUltimateAttack>();
        if (_outline == null)
        {
            _outline = GetComponentInChildren<MeshOutlineVFX>(true);
        }

        if (_outline == null)
        {
            Debug.LogWarning($"[{nameof(PlayerInvincibleOutline)}] MeshOutlineVFX를 찾지 못해 무적 아웃라인을 표시하지 않습니다.", this);
            enabled = false;
        }
    }

    // 스킬의 Update(사라짐·재등장 처리)가 끝난 뒤 이번 프레임의 상태로 맞춘다.
    private void LateUpdate()
    {
        // 그림자 난무로 사라진 동안에는 아웃라인만 떠 보이지 않도록 컴포넌트째 끈다.
        // MeshOutlineVFX는 페이드 중 아웃라인 렌더러를 다시 켜므로 Hide만으로는 막을 수 없다.
        bool isVanished = _darkUltimate != null && _darkUltimate.IsVanished;
        if (_outline.enabled == isVanished)
        {
            _outline.enabled = !isVanished;
        }

        if (isVanished) return;

        _outline.SetVisible(_status.IsSkillInvincible);
    }
}
