using UnityEngine;

/// <summary>
/// Persistent money tracker (stored in save.json via SaveSystem). Attach to a
/// GameObject in your first-loaded scene; it survives scene loads.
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

        var data = SaveSystem.Data;
        Money = data.hasMoney ? data.money : startingMoney;
    }

    public void Spend(int amount)
    {
        Money = Mathf.Max(0, Money - amount);
        Persist();
    }

    /// <summary>New game: back to the starting money (the save itself is wiped by SaveSystem.DeleteSave).</summary>
    public void ResetToStart()
    {
        Money = startingMoney;
    }

    public void Earn(int amount)
    {
        Money += amount;
        Persist();
    }

    // Marks the save as changed; it is written within a second or two
    // (immediately when a house is purchased, and always on quit).
    void Persist()
    {
        var data = SaveSystem.Data;
        data.hasMoney = true;
        data.money = Money;
        SaveSystem.MarkDirty();
    }
}
