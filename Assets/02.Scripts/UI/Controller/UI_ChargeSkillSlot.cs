using UnityEngine;
using UnityEngine.UI;

// 충전식 스킬 슬롯(어둠 돌진 등). 기본 슬롯 표시에 더해 충전 칸마다 게이지를 그린다.
// 충전은 한 번에 한 칸씩 차므로, 가진 칸은 가득, 지금 차는 칸은 진행도만큼, 나머지 칸은 비운다.
// 아이콘 덮개와 남은 초는 충전이 하나도 없어 스킬을 쓸 수 없을 때만 보여 준다.
public class UI_ChargeSkillSlot : UI_SkillSlot
{
    [SerializeField] private GameObject _chargeRoot;  // 게이지 묶음. 충전식이 아닐 때(예: 빛 모드 M2) 숨긴다
    [SerializeField] private Image[] _chargeGauges;   // 칸마다 Filled 이미지, 왼쪽부터

    protected override void Awake()
    {
        base.Awake();
        HideCharges();
    }

    /// 충전 상태를 표시한다. rechargeRemaining이 0 이하면 충전 중이 아닌 것으로 본다.
    public void ShowCharges(int charges, int maxCharges, float rechargeRemaining, float rechargeDuration)
    {
        if (_chargeRoot != null) _chargeRoot.SetActive(true);

        bool isRecharging = rechargeRemaining > 0f && rechargeDuration > 0f && charges < maxCharges;
        float progress = isRecharging ? 1f - rechargeRemaining / rechargeDuration : 0f;

        if (_chargeGauges != null)
        {
            for (int i = 0; i < _chargeGauges.Length; i++)
            {
                if (_chargeGauges[i] == null) continue;

                float fill = 0f;
                if (i < charges)
                {
                    fill = 1f;
                }
                else if (i == charges && isRecharging)
                {
                    fill = progress;
                }

                _chargeGauges[i].fillAmount = fill;
            }
        }

        if (charges > 0)
        {
            HideCooldown();
        }
        else
        {
            ShowCooldown(rechargeRemaining, rechargeDuration);
        }
    }

    public void HideCharges()
    {
        if (_chargeRoot != null) _chargeRoot.SetActive(false);
    }
}
