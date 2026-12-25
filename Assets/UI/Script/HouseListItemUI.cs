using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Standard "product card" for one house in the shop list:
/// picture, name, description, price, buy button, owned/locked states.
/// </summary>
public class HouseListItemUI : MonoBehaviour
{
    [Header("Card UI")]
    public Image thumbnail;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI descriptionText;
    public TextMeshProUGUI priceText;
    public Button buyButton;
    public TextMeshProUGUI buyButtonLabel;        // text inside the buy button, changes to "Owned" / "Locked"
    public GameObject lockedOverlay;   // optional visual lock icon/dimmer

    private HouseData _house;

    public void Setup(HouseData house, Action<HouseData> onBuyConfirmed)
    {
        _house = house;

        bool owned = PurchasedHousesManager.Instance != null &&
                     PurchasedHousesManager.Instance.IsPurchased(house);
        bool canAfford = PlayerWallet.Instance != null &&
                          PlayerWallet.Instance.Money >= house.purchasePrice;

        HomeUI.Card(this,house,owned,canAfford);
        buyButton.onClick.AddListener(() => onBuyConfirmed(house));
    }
}
