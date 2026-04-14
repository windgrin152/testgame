using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
/// <summary>
/// 套装格子组件 - 纯按钮，点击后通知背包管理器
/// </summary>
public class SuitSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("图标")]
    public Image iconImage;

    [Header("按钮（拖入）")]
    public Button suitButton;

    private SuitConfigData _suit;
    private int _index;

    public void Setup(SuitConfigData suit, int index)
    {
        _suit = suit;
        _index = index;

        if (iconImage != null)
        {
            iconImage.sprite = suit.icon;
            iconImage.enabled = suit.icon != null;
        }

        if (suitButton != null)
        {
            suitButton.onClick.RemoveAllListeners();
            suitButton.onClick.AddListener(OnClick);
        }
    }

    public SuitConfigData GetSuit() => _suit;

    public void OnPointerEnter(PointerEventData eventData)
    {
        BackpackManager.instance?.OnSuitSlotHoverEnter(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        BackpackManager.instance?.OnSuitListHoverExit();
    }

    void OnClick()
    {
        if (_suit == null) return;
        BackpackManager.instance?.SelectSuit(_suit);
    }
}
