using TMPro;
using UnityEngine;

// 남은 적 수를 보여 준다. 숫자가 줄 때 튕김, 적을 때 붉은 깜빡임, 0일 때 CLEAR 연출은 UI_RemainingMonsterFX가 맡는다.
public class UI_RemainingMonster : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _remainingText;
    [SerializeField] private UI_RemainingMonsterFX _fx;     // 연출. 비우면 같은 오브젝트에서 찾는다

    private int _count = -1;    // 아직 받은 값이 없으면 -1

    private void Awake()
    {
        if (_fx == null) _fx = GetComponent<UI_RemainingMonsterFX>();
    }

    public void UpdateCount(int count)
    {
        int previous = _count;
        _count = count;

        _remainingText.text = count.ToString();
        if (_fx != null) _fx.OnCountChanged(count, previous);
    }

#if UNITY_EDITOR
    [ContextMenu("Test/Start Wave (8)")]
    private void TestStartWave() => UpdateCount(8);

    [ContextMenu("Test/Kill One")]
    private void TestKillOne() => UpdateCount(Mathf.Max(_count, 1) - 1);
#endif
}
