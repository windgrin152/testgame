using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// 快捷栏道具组件
/// 只需要：图标 + 数量 + ID
/// </summary>
public class QuickSlotItem : MonoBehaviour
{
    [Header("图标")]
    public Image iconImage;

    [Header("数量文本")]
    public Text countText;

    [HideInInspector]
    public int slotIndex;

    [HideInInspector]
    public string itemId = "";

    [HideInInspector]
    public int itemCount = 0;

    void Start()
    {
        EventTrigger trigger = GetComponent<EventTrigger>();
        if (trigger == null) trigger = gameObject.AddComponent<EventTrigger>();
        trigger.triggers.Clear();

        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = EventTriggerType.PointerClick;
        entry.callback.AddListener(OnPointerClick);
        trigger.triggers.Add(entry);
    }

    /// <summary>设置道具数据</summary>
    public void SetItem(string id, int count, Sprite icon)
    {
        itemId = id;
        itemCount = count;

        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.enabled = icon != null;
        }

        if (countText != null)
        {
            countText.text = count.ToString();
            countText.gameObject.SetActive(count > 0);
        }
    }

    /// <summary>使用道具</summary>
    public void UseItem()
    {
        if (string.IsNullOrEmpty(itemId) || itemCount <= 0) return;

        // 通过 ID 查找道具定义
        ItemData itemDef = BackpackManager.instance?.GetItemById(itemId);
        if (itemDef == null) return;

        if (itemDef.type == ItemType.Consumable)
        {
            Player p = FindObjectOfType<Player>();
            if (p != null)
            {
                p.ConsumeItem(itemDef);
                itemCount--;

                // 数量归零时清空格子
                if (itemCount <= 0)
                {
                    Clear();
                }
                else
                {
                    if (countText != null)
                        countText.text = itemCount.ToString();
                }
            }
        }
    }

    /// <summary>清空格子</summary>
    public void Clear()
    {
        itemId = "";
        itemCount = 0;

        if (iconImage != null)
        {
            iconImage.sprite = null;
            iconImage.enabled = false;
        }

        if (countText != null)
        {
            countText.text = "";
            countText.gameObject.SetActive(false);
        }
    }

    /// <summary>检查是否为空</summary>
    public bool IsEmpty()
    {
        return string.IsNullOrEmpty(itemId) || itemCount <= 0;
    }

    /// <summary>刷新显示</summary>
    public void RefreshDisplay()
    {
        if (IsEmpty())
        {
            Clear();
        }
        else
        {
            if (iconImage != null && iconImage.sprite == null)
            {
                ItemData itemDef = BackpackManager.instance?.GetItemById(itemId);
                if (itemDef != null)
                {
                    iconImage.sprite = itemDef.icon;
                    iconImage.enabled = true;
                }
            }

            if (countText != null)
            {
                countText.text = itemCount.ToString();
                countText.gameObject.SetActive(itemCount > 0);
            }
        }
    }

    void OnPointerClick(BaseEventData eventData)
    {
        PointerEventData ped = eventData as PointerEventData;
        if (ped != null && ped.button == PointerEventData.InputButton.Left)
        {
            UseItem();
        }
    }
}
