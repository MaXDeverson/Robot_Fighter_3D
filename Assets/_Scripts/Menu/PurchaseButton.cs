using UnityEngine;
using UnityEngine.UI;
using Zenject;

/// <summary>
/// Buys a product through <see cref="Purchaser"/> on click and shows its price. Takes the place of Unity's <c>IAPButton</c>,
/// which does nothing since Unity IAP 5.
/// </summary>
[RequireComponent(typeof(Button))]
public sealed class PurchaseButton : MonoBehaviour
{
    [Tooltip("The product id in the Google Play Console: adblock, characters, levels or all.")]
    [SerializeField] private string _productId;

    [Tooltip("Optional. Shows the price in the player's currency; keeps its own text until the store has answered.")]
    [SerializeField] private Text _priceText;

    [Inject] private Purchaser _purchaser;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(() => _purchaser.Buy(_productId));
    }

    private void OnEnable()
    {
        _purchaser.Changed += ShowPrice;
        ShowPrice();
    }

    private void OnDisable()
    {
        _purchaser.Changed -= ShowPrice;
    }

    private void ShowPrice()
    {
        if (_priceText == null) return;

        string price = _purchaser.GetPrice(_productId);
        if (!string.IsNullOrEmpty(price)) _priceText.text = price;
    }
}
