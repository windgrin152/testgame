using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class npc : MonoBehaviour
{
    public Rigidbody2D rb;
    public Animator anim;
    public Vector2 move;
    public Vector2 mousePos;
    public Vector2 input;
    public BoxCollider2D attackCol;
    public int life;
    public bool isStop = false;
    [Header("属性")]
    public float speed;
    [Header("商店交互")]
    public ShopTrigger shopTrigger;
    public GameObject shopPrompt;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
    }

    void Start()
    {
        // 初始化商店提示默认隐藏
        if (shopPrompt != null)
            shopPrompt.SetActive(false);
    }
    int intFlag = 1;

    public Text text;

    private void OnCollisionEnter2D(Collision2D other)
    {
        if (other.collider.CompareTag("Player"))
        {
            isStop = true;
            Debug.Log("停一停");
            text.gameObject.SetActive(true);

            // 显示商店提示
            if (shopPrompt != null)
                shopPrompt.SetActive(true);
        }
    }

    private void OnCollisionExit2D(Collision2D other)
    {
        if (other.collider.CompareTag("Player"))
        {
            isStop = false;
            Debug.Log("走了");
            text.gameObject.SetActive(false);

            // 隐藏商店提示
            if (shopPrompt != null)
                shopPrompt.SetActive(false);
        }
    }

    /// <summary>按G打开商店</summary>
    void Update()
    {
        if (isStop && Input.GetKeyDown(KeyCode.G))
        {
            if (ItemShopManager.instance != null)
                ItemShopManager.instance.OpenShop();
            else if (ShopManager.instance != null)
                ShopManager.instance.RefreshAllSlots();
        }
    }
}
