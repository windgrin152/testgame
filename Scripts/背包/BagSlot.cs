using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 背包格子组件 - 左键显示详情，右键装备/使用
/// </summary>
public class BagSlot : MonoBehaviour
{
    [Header("图标")]
    public Image iconImage;

    [Header("数量文本")]
    public TextMeshProUGUI countText;

    [Header("快捷键提示")]
    public TextMeshProUGUI keyHintText;

    private ItemData _item;
    private int _index;

    public void Setup(ItemData item, int index)
    {
        _item = item;
        _index = index;

        if (iconImage != null)
        {
            iconImage.sprite = item.icon;
            iconImage.enabled = item.icon != null;
        }

        if (countText != null)
        {
            if (item.type == ItemType.Consumable && item.count > 1)
            {
                countText.text = $"x{item.count}";
                countText.gameObject.SetActive(true);
            }
            else
            {
                countText.gameObject.SetActive(false);
            }
        }

        if (keyHintText != null)
        {
            keyHintText.text = _index <= 9 ? _index.ToString() : "";
            keyHintText.gameObject.SetActive(_index <= 9);
        }

        EventTrigger trigger = GetComponent<EventTrigger>();
        if (trigger == null) trigger = gameObject.AddComponent<EventTrigger>();

        trigger.triggers.Clear();

        EventTrigger.Entry clickEntry = new EventTrigger.Entry();
        clickEntry.eventID = EventTriggerType.PointerClick;
        clickEntry.callback.AddListener((data) => OnPointerClick(data));
        trigger.triggers.Add(clickEntry);
    }

    public ItemData GetItem() => _item;
    public int GetIndex() => _index;

    /// <summary>右键点击处理 - 消耗品添加到快捷栏，装备直接装备</summary>
    public void OnPointerClick(BaseEventData eventData)
    {
        if (_item == null) return;

        PointerEventData ped = eventData as PointerEventData;
        if (ped == null) return;

        if (ped.button == PointerEventData.InputButton.Left)
        {
            BackpackManager.instance?.SelectItem(_item);
        }
        else if (ped.button == PointerEventData.InputButton.Right)
        {
            if (_item.type == ItemType.Consumable)
            {
                QuickSlotManager.instance?.AddToFirstEmpty(_item.id, _item.count, _item.icon);
            }
            else
            {
                BackpackManager.instance?.SetEquippedById(_item.id);
            }
        }
    }

    /// <summary>右键/数字键 - 消耗品添加到快捷栏，装备直接装备</summary>
    public void TriggerRightClick()
    {
        if (_item == null) return;

        if (_item.type == ItemType.Consumable)
        {
            QuickSlotManager.instance?.AddToFirstEmpty(_item.id, _item.count, _item.icon);
        }
        else
        {
            BackpackManager.instance?.SetEquippedById(_item.id);
        }
    }
}