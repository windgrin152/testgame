using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 套装商店UI
/// </summary>
public class SuitShopUI : MonoBehaviour
{
    public static SuitShopUI instance;

    [Header("套装按钮列表")]
    public SuitShopSlot[] suitSlots;

    [Header("套装配置列表")]
    public SuitConfigData[] suitConfigs;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        RefreshAllSlots();
    }

    public void RefreshAllSlots()
    {
        if (suitSlots == null || suitConfigs == null || SuitManager.instance == null) return;

        for (int i = 0; i < suitSlots.Length && i < suitConfigs.Length; i++)
        {
            bool owned = SuitManager.instance.IsOwned(suitConfigs[i].suitId);
            bool equipped = SuitManager.instance.IsEquipped(suitConfigs[i].suitId);
            suitSlots[i].Setup(suitConfigs[i], owned, equipped);
        }
    }

    public void CloseShop()
    {
        if (ItemShopManager.instance != null)
            ItemShopManager.instance.CloseShop();
        else
            gameObject.SetActive(false);
    }
}

/// <summary>
/// 套装商店商品条目
/// </summary>
[System.Serializable]
public class SuitShopSlot
{
    public Image iconImage;
    public Text nameText;
    public Text priceText;
    public Text statusText;
    public Button actionButton;
    public Image buttonHighlight;

    private SuitConfigData _suit;
    private bool _owned;
    private bool _equipped;

    public void Setup(SuitConfigData suit, bool owned, bool equipped)
    {
        _suit = suit;
        _owned = owned;
        _equipped = equipped;

        iconImage.sprite = suit.icon;
        iconImage.enabled = true;
        nameText.text = suit.suitName;
        statusText.text = "";
        buttonHighlight.gameObject.SetActive(false);

        RefreshButton();
    }

    public void RefreshButton()
    {
        if (_equipped)
        {
            actionButton.interactable = false;
            actionButton.GetComponentInChildren<Text>().text = "已装备";
            statusText.text = "";
            buttonHighlight.gameObject.SetActive(true);
        }
        else if (_owned)
        {
            actionButton.interactable = true;
            actionButton.GetComponentInChildren<Text>().text = "穿上";
            statusText.text = "(已拥有)";
            buttonHighlight.gameObject.SetActive(false);
        }
        else
        {
            actionButton.interactable = true;
            string priceStr = _suit.price > 0 ? $"{_suit.price} 金币" : "免费";

            // 计算总属性
            int totalHp = _suit.extraHp;
            int totalAtk = _suit.extraAtk;
            int totalMana = _suit.extraMana;
            if (PlayerManager.instance != null)
            {
                totalHp = PlayerManager.instance.baseStats.health + _suit.extraHp;
                totalAtk = PlayerManager.instance.baseStats.attack + _suit.extraAtk;
                totalMana = PlayerManager.instance.baseStats.mana + _suit.extraMana;
            }

            string manaStr = totalMana > 0 ? $" 蓝量:{totalMana}" : "";
            actionButton.GetComponentInChildren<Text>().text = $"购买 {priceStr}";
            statusText.text = $"血量:{totalHp} 攻击:{totalAtk}{manaStr}";
            buttonHighlight.gameObject.SetActive(false);
        }
    }

    public void OnActionClicked()
    {
        if (_equipped) return;

        if (_owned)
        {
            SuitManager.instance.EquipSuitById(_suit.suitId);
        }
        else
        {
            SuitManager.instance.PurchaseSuitById(_suit.suitId);
        }

        SuitShopUI.instance.RefreshAllSlots();
        UIManager.instance.RefreshGoldUI();
    }

    public void Clear()
    {
        _suit = null;
        _owned = false;
        _equipped = false;
        iconImage.enabled = false;
        nameText.text = "";
        priceText.text = "";
        statusText.text = "";
        actionButton.gameObject.SetActive(false);
        buttonHighlight.gameObject.SetActive(false);
    }
}
