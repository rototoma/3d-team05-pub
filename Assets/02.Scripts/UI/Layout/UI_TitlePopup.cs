using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면 팝업(설정·영구 강화 현황·기록 초기화)의 공통 열기·닫기.
/// 열리면 지정한 항목을 선택하고, 닫히면 Closed를 알려 메뉴가 선택을 되돌리게 한다.
/// </summary>
public abstract class UI_TitlePopup : MonoBehaviour
{
    [Tooltip("팝업이 열릴 때 처음 선택할 항목")]
    [SerializeField] private Selectable _firstSelected;

    public event Action Closed;

    public bool IsOpen => gameObject.activeSelf;

    public void Open()
    {
        gameObject.SetActive(true);
        OnOpened();

        if (EventSystem.current != null && _firstSelected != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(_firstSelected.gameObject);
        }
    }

    public void Close()
    {
        if (!IsOpen) { return; }

        OnClosing();
        gameObject.SetActive(false);
        Closed?.Invoke();
    }

    protected virtual void OnOpened()
    {
    }

    protected virtual void OnClosing()
    {
    }
}
