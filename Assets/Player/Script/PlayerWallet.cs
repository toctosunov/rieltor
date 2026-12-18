using UnityEngine;

/// <summary>
/// Simple persistent money tracker. Attach to a GameObject in your
/// first-loaded scene and call DontDestroyOnLoad, or convert to
/// whatever save/economy system you already have.
/// </summary>
public class PlayerWallet : MonoBehaviour
{
    public static PlayerWallet Instance { get; private set; }

    [SerializeField] private int startingMoney = 500;
    public int Money { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Money = startingMoney;
    }

    public void Spend(int amount)
    {
        Money = Mathf.Max(0, Money - amount);
    }

    public void Earn(int amount)
    {
        Money += amount;
    }
}