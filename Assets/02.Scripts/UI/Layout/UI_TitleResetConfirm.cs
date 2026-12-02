using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면의 기록 초기화 확인 창. 실수로 지우지 않도록 열릴 때 '취소'를 먼저 선택한다.
/// </summary>
public class UI_TitleResetConfirm : UI_TitlePopup
{
    [SerializeField] private Button _confirmButton;
    [SerializeField] private Button _cancelButton;

    public event Action Confirmed;

    private void Awake()
    {
        _confirmButton.onClick.AddListener(Confirm);
        _cancelButton.onClick.AddListener(Close);
    }

    private void Confirm()
    {
        Confirmed?.Invoke();
        Close();
    }
}
