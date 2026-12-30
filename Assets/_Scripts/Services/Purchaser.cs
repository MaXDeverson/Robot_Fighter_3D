using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Game.Ads;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Purchasing;
using Zenject;

/// <summary>
/// The in-app purchases: connects to the store as the game starts, sells the products and gives the player what was bought.
/// </summary>
/// <remarks>
/// <para>
/// Bound in <c>BootInstaller</c> on the <c>ProjectContext</c>, so a purchase that is paid later (cash, a slow card) is given in
/// whatever scene the player is by then. The buttons are <see cref="PurchaseButton"/>.
/// </para>
/// <para>
/// Every order is confirmed right after it is given: Google Play refunds a purchase that is not confirmed within 3 days.
/// What the player already owns is fetched on every launch, so it comes back after a reinstall.
/// </para>
/// </remarks>
public sealed class Purchaser : IInitializable, IDisposable
{
    // The product ids of the Google Play Console.
    public const string RemoveAdsId = "adblock";
    public const string CharactersId = "characters";
    public const string LevelsId = "levels";
    public const string EverythingId = "all";

    // 19 is the last of the 20 levels, the same cap the level completion uses.
    private const int LastLevel = 19;

    private readonly IAdsManagerService _ads;
    private StoreController _store;
    private bool _connecting;
    private bool _disposed;

    public Purchaser(IAdsManagerService ads)
    {
        _ads = ads;
    }

    /// <summary>The store has answered with the prices, or something was unlocked.</summary>
    public event Action Changed;

    public static bool IsAdsRemoved => PlayerPrefs.GetInt(AdsGameBridge.AdsUnlockKey) != 0;

    public void Initialize()
    {
        _store = UnityIAPServices.StoreController();
        _store.OnStoreConnected += OnStoreConnected;
        _store.OnStoreDisconnected += OnStoreDisconnected;
        _store.OnProductsFetched += OnProductsFetched;
        _store.OnProductsFetchFailed += OnProductsFetchFailed;
        _store.OnPurchasesFetched += OnPurchasesFetched;
        _store.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
        _store.OnPurchasePending += OnPurchasePending;
        _store.OnPurchaseConfirmed += OnPurchaseConfirmed;
        _store.OnPurchaseFailed += OnPurchaseFailed;
        _store.OnPurchaseDeferred += OnPurchaseDeferred;

        ConnectAsync().Forget();
    }

    public void Dispose()
    {
        _disposed = true;
        if (_store == null) return;

        // The store itself outlives the project context (Reset Game builds a new one).
        _store.OnStoreConnected -= OnStoreConnected;
        _store.OnStoreDisconnected -= OnStoreDisconnected;
        _store.OnProductsFetched -= OnProductsFetched;
        _store.OnProductsFetchFailed -= OnProductsFetchFailed;
        _store.OnPurchasesFetched -= OnPurchasesFetched;
        _store.OnPurchasesFetchFailed -= OnPurchasesFetchFailed;
        _store.OnPurchasePending -= OnPurchasePending;
        _store.OnPurchaseConfirmed -= OnPurchaseConfirmed;
        _store.OnPurchaseFailed -= OnPurchaseFailed;
        _store.OnPurchaseDeferred -= OnPurchaseDeferred;
    }

    /// <summary>Opens the store's purchase window.</summary>
    public void Buy(string productId)
    {
        Product product = FindProduct(productId);
        if (product == null || !product.availableToPurchase)
        {
            // Started offline, or the product is not active in the Play Console: ask the store again for the next click.
            Debug.LogWarning($"[Purchases] '{productId}' is not available in the store yet; asking the store again.");
            ConnectAsync().Forget();
            return;
        }

        _store.PurchaseProduct(product);
    }

    /// <summary>The price in the player's currency; null until the store has answered.</summary>
    public string GetPrice(string productId)
    {
        return FindProduct(productId)?.metadata.localizedPriceString;
    }

    /// <summary>Gives the player what the product holds. Safe to repeat: owned products are given on every launch.</summary>
    public void Unlock(string productId)
    {
        switch (productId)
        {
            case RemoveAdsId:
                RemoveAds();
                break;
            case CharactersId:
                UnlockCharacters();
                break;
            case LevelsId:
                UnlockLevels();
                break;
            case EverythingId:
                RemoveAds();
                UnlockCharacters();
                UnlockLevels();
                break;
            default:
                Debug.LogError($"[Purchases] Unknown product '{productId}': nothing to give for it.");
                return;
        }

        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    private void RemoveAds()
    {
        PlayerPrefs.SetInt(AdsGameBridge.AdsUnlockKey, 1);
        if (!_ads.IsAdBlockPermanent) _ads.AddPermanentAdBlock();
    }

    private static void UnlockCharacters()
    {
        for (int i = 0; i <= 5; i++)
            PlayerPrefs.SetInt("Unlocked" + i, i);
    }

    private static void UnlockLevels()
    {
        PlayerPrefs.SetInt("UnlockedLevels", LastLevel);
    }

    private async UniTaskVoid ConnectAsync()
    {
        if (_connecting) return;
        _connecting = true;

        try
        {
            await InitializeUnityServices();
            if (_disposed) return;

            await _store.Connect();
            if (_disposed) return;

            _store.FetchProducts(new List<ProductDefinition>
            {
                new ProductDefinition(RemoveAdsId, ProductType.NonConsumable),
                new ProductDefinition(CharactersId, ProductType.NonConsumable),
                new ProductDefinition(LevelsId, ProductType.NonConsumable),
                new ProductDefinition(EverythingId, ProductType.NonConsumable),
            });
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[Purchases] Could not connect to the store: " + exception.Message);
        }
        finally
        {
            _connecting = false;
        }
    }

    // The store works without them, so a failure here must not cost the player the purchases.
    private static async UniTask InitializeUnityServices()
    {
        try
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
                await UnityServices.InitializeAsync();
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[Purchases] Unity services did not start: " + exception.Message);
        }
    }

    private Product FindProduct(string productId)
    {
        return _store?.GetProducts().FirstOrDefault(product => product.definition.id == productId);
    }

    private void OnProductsFetched(List<Product> products)
    {
        Changed?.Invoke();

        // Pending orders among them come through OnPurchasePending.
        _store.FetchPurchases();
    }

    private void OnPurchasesFetched(Orders orders)
    {
        foreach (ConfirmedOrder order in orders.ConfirmedOrders)
            UnlockAll(order);
    }

    private void OnPurchasePending(PendingOrder order)
    {
        UnlockAll(order);
        _store.ConfirmPurchase(order);
    }

    private void UnlockAll(Order order)
    {
        foreach (CartItem item in order.CartOrdered.Items())
        {
            Debug.Log($"[Purchases] Giving '{item.Product.definition.id}'.");
            Unlock(item.Product.definition.id);
        }
    }

    private void OnPurchaseConfirmed(Order order)
    {
        // Given already; the store hands the order over again on the next launch and it is confirmed then.
        if (order is FailedOrder failed)
            Debug.LogWarning($"[Purchases] The order was not confirmed: {failed.FailureReason} {failed.Details}");
    }

    private void OnPurchaseFailed(FailedOrder order)
    {
        Debug.LogWarning($"[Purchases] Purchase failed: {order.FailureReason} {order.Details}");

        // Bought before, on another device or before a reinstall: give it instead of leaving the player with an error.
        if (order.FailureReason == PurchaseFailureReason.DuplicateTransaction)
            _store.FetchPurchases();
    }

    private void OnPurchaseDeferred(DeferredOrder order)
    {
        Debug.Log("[Purchases] The payment is not through yet; the purchase is given once it is.");
    }

    private static void OnStoreConnected()
    {
        Debug.Log("[Purchases] Connected to the store.");
    }

    private void OnStoreDisconnected(StoreConnectionFailureDescription failure)
    {
        Debug.LogWarning("[Purchases] The store is disconnected: " + failure.Message);
    }

    private void OnProductsFetchFailed(ProductFetchFailed failure)
    {
        string ids = string.Join(", ", failure.FailedFetchProducts.Select(product => product.id));
        Debug.LogWarning($"[Purchases] The store does not know the products {ids}: {failure.FailureReason}");
    }

    private void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure)
    {
        Debug.LogWarning("[Purchases] Could not read what the player owns: " + failure.Message);
    }
}
