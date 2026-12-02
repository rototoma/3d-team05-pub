using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 증강 선택 보드. 받은 후보를 카드에 채워 보여 주고, 카드가 클릭되면 콜백으로 알린다.
// 보드를 끄고 켜는 시점은 AugmentationManager가 정한다. (꺼진 오브젝트의 Awake는 처음 켜질 때 실행되므로 여기서 스스로 끄지 않는다.)
public class UI_AugmentationPanel : MonoBehaviour
{
    [SerializeField] private UI_Augmentation[] _cards;

    private readonly List<UI_Augmentation> _visibleCards = new List<UI_Augmentation>();

    public int CardCount => _cards == null ? 0 : _cards.Length;

    // 보드가 켜져 있는 동안 1·2·3 키로 왼쪽·가운데·오른쪽 카드를 고른다(숫자 패드 포함).
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
        {
            SelectByPosition(0);
        }
        else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
        {
            SelectByPosition(1);
        }
        else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
        {
            SelectByPosition(2);
        }
    }

    // 화면에 보이는 카드 중 왼쪽에서 index번째(0부터) 카드를 고른다. 카드 배열 순서가 아니라 실제 위치로 정한다.
    private void SelectByPosition(int index)
    {
        _visibleCards.Clear();
        foreach (UI_Augmentation card in _cards)
        {
            if (card != null && card.gameObject.activeInHierarchy)
            {
                _visibleCards.Add(card);
            }
        }

        if (index >= _visibleCards.Count)
        {
            return;
        }

        _visibleCards.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
        _visibleCards[index].Select();
    }

    // getStackCount : 증강을 넘기면 그 증강의 현재 중첩 수를 돌려준다. 카드 프레임과 중첩 표시에 쓴다.
    public void Show(List<AugmentationDataSO> candidates, Func<AugmentationDataSO, int> getStackCount,
        Action<AugmentationDataSO> onSelected)
    {
        for (int i = 0; i < _cards.Length; i++)
        {
            // 후보 수가 카드 수보다 적으면 남는 카드는 숨긴다.
            bool hasData = i < candidates.Count;
            _cards[i].gameObject.SetActive(hasData);
            if (!hasData) continue;

            int stackCount = getStackCount != null ? getStackCount(candidates[i]) : 0;
            _cards[i].SetUp(candidates[i], stackCount, onSelected);
        }

        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // Inspector에서 할당해야 하는 카드를 검사한다. 패널은 꺼진 채 시작하므로 Manager가 대신 호출한다.
    public bool Validate()
    {
        if (_cards == null || _cards.Length == 0)
        {
            Debug.LogError($"[{nameof(UI_AugmentationPanel)}] {nameof(_cards)}가 비어 있습니다.", this);
            return false;
        }

        bool isValid = true;
        for (int i = 0; i < _cards.Length; i++)
        {
            if (_cards[i] == null)
            {
                Debug.LogError($"[{nameof(UI_AugmentationPanel)}] {nameof(_cards)}[{i}]이 할당되지 않았습니다.", this);
                isValid = false;
            }
        }

        return isValid;
    }
}
