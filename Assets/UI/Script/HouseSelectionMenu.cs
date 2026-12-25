using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Controller for the 2D shop menu: list of house "product cards",
/// a confirm-purchase popup, and the handoff into the 3D scene.
/// </summary>
public class HouseSelectionMenu : MonoBehaviour
{
    [Header("Data")]
    public List<HouseData> allHouses;      // drag all HouseData assets here, or load via Resources/Addressables

    [Header("List UI")]
    public Transform listContent;          // ScrollView -> Viewport -> Content
    public HouseListItemUI listItemPrefab;
    public TextMeshProUGUI playerMoneyText;

    [Header("Confirm Purchase Popup")]
    public GameObject confirmPopup;        // small "Buy <House> for $X?" dialog, inactive by default
    public TextMeshProUGUI confirmPopupText;
    public Button confirmYesButton;
    public Button confirmNoButton;

    private HouseData _pendingHouse;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        confirmYesButton.onClick.AddListener(OnConfirmYes);
        confirmNoButton.onClick.AddListener(() => { GameAudio.PlayUiClick(); OnConfirmNo(); });
        if (confirmPopup != null) confirmPopup.SetActive(false);

        BuildList();
        RefreshMoneyText();
    }

    void BuildList()
    {
        foreach (Transform child in listContent)
            Destroy(child.gameObject);

        foreach (var house in allHouses)
        {
            var item = Instantiate(listItemPrefab, listContent);
            item.Setup(house, OnCardButtonPressed);
        }
    }

    // Called when a card's Buy/Owned button is pressed.
    void OnCardButtonPressed(HouseData house)
    {
        GameAudio.PlayUiClick();
        bool owned = PurchasedHousesManager.Instance.IsPurchased(house);

        if (owned)
        {
            // Already bought -> skip the confirm popup, just re-enter the house.
            EnterHouse(house);
            return;
        }

        _pendingHouse = house;
        if (confirmPopup != null)
        {
            confirmPopupText.text = $"Купить «{HomeUI.HouseName(house)}» за ${house.purchasePrice}?";
            confirmPopup.SetActive(true);
        }
        else
        {
            // No popup wired up -> buy immediately.
            OnConfirmYes();
        }
    }

    void OnConfirmYes()
    {
        if (_pendingHouse == null)
        {
            if (confirmPopup != null) confirmPopup.SetActive(false);
            return;
        }

        var house = _pendingHouse;

        if (PlayerWallet.Instance.Money < house.purchasePrice)
        {
            // Shouldn't normally happen since the Buy button is disabled
            // when unaffordable, but guard anyway.
            if (confirmPopup != null) confirmPopup.SetActive(false);
            _pendingHouse = null;
            return;
        }

        PlayerWallet.Instance.Spend(house.purchasePrice);
        _enterDelay = GameAudio.PlayPurchase();
        PurchasedHousesManager.Instance.MarkPurchased(house);
        RefreshMoneyText();

        if (confirmPopup != null) confirmPopup.SetActive(false);
        _pendingHouse = null;

        EnterHouse(house);
    }

    public bool CancelPendingPurchase()
    {
        if (!confirmPopup || !confirmPopup.activeSelf) return false;
        GameAudio.PlayUiClick();
        OnConfirmNo();
        return true;
    }

    void OnConfirmNo()
    {
        _pendingHouse = null;
        if (confirmPopup != null) confirmPopup.SetActive(false);
    }

    float _enterDelay;

    System.Collections.IEnumerator LoadAfterDelay(string scene, float delay)
    {
        yield return new WaitForSeconds(delay);
        SceneManager.LoadScene(scene);
    }

    void EnterHouse(HouseData house)
    {
        // Pass the chosen house to the 3D scene via a static field so
        // the loading scene knows which HouseData to assemble from.
        GameSession.SelectedHouse = house;
        if (_enterDelay > 0f)
        {
            StartCoroutine(LoadAfterDelay(house.sceneToLoad, _enterDelay));
            return;
        }

        SceneManager.LoadScene(house.sceneToLoad);
    }

    void RefreshMoneyText()
    {
        if (playerMoneyText != null)
            playerMoneyText.text = $"${PlayerWallet.Instance.Money}";
    }
}

/// <summary>
/// Carries data across the scene load without needing a persistent GameObject.
/// </summary>
public static class GameSession
{
    public static HouseData SelectedHouse;
}
