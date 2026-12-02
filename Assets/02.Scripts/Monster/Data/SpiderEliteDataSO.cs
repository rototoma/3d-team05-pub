using UnityEngine;

// 거미 엘리트 전용 데이터. 공통 스탯(체력·이동속도·공격력·빛 스택·연출)은 MonsterDataSO를 그대로 사용한다
// 공격 수치(사거리·선딜·후딜·쿨타임)는 MonsterDataSO 값 대신 각 패턴 SO의 값을 사용한다
[CreateAssetMenu(fileName = "SpiderEliteDataSO", menuName = "Data/Monster/SpiderEliteDataSO")]
public class SpiderEliteDataSO : MonsterDataSO
{
    [Header("공격 패턴")]
    [Tooltip("공중으로 뛰어올라 대상 위치에 떨어지는 범위 공격")]
    [SerializeField] private JumpSlamPatternSO _jumpSlam;
    [Tooltip("거미줄 뭉치를 대상에게 발사하는 원거리 공격")]
    [SerializeField] private WebShotPatternSO _webShot;

    public JumpSlamPatternSO JumpSlam => _jumpSlam;
    public WebShotPatternSO WebShot => _webShot;
}
