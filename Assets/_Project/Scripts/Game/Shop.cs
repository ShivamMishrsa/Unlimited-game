using System;
using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;
using UnityEngine.Purchasing;
using Item = Slidventure.Core.Product;

namespace Slidventure.Game
{
    /// <summary>
    /// Purchases with real money, through the store of the phone. In test mode the same steps run
    /// with a pretend store, which takes no money.
    /// </summary>
    public sealed class Shop
    {
        /// <summary>Gives the product and saves it: product, receipt. Only then the store is told that all is done.</summary>
        public Func<string, string, bool> Grant;
        public Action<Item> Bought;
        public Action<string> Failed;

        const string PretendStore = "fake";      // Unity's name for it

        PurchasingController _store;
        string _name;
        bool _connecting;
        string _buying;                  // what the player pressed; everything else arrives by itself

        public bool Ready { get; private set; }
        public bool Busy => _buying != null;

        public void Begin()
        {
            if (Ready || _connecting) return;
            try
            {
                if (_store == null)
                {
                    _name = !LiveSettings.Now.realShop ? PretendStore : UnityIAPServices.GetDefaultStore();
                    _store = new PurchasingController(_name);
                    _store.OnStoreConnected += store => _store.FetchProducts(Definitions(), _name);
                    _store.OnStoreDisconnected += (store, why) => { Ready = _connecting = false; Stop("The shop is not reachable now."); Debug.LogWarning("[Shop] " + why.Message); };
                    _store.OnProductsFetched += (store, products) => { Ready = products.Count > 0; _connecting = false; _store.FetchPurchases(_name); };
                    _store.OnProductsFetchFailed += (store, why) => { _connecting = false; Debug.LogWarning("[Shop] no products: " + why.FailureReason); };
                    _store.OnPurchasePending += Pending;
                    _store.OnPurchaseConfirmed += (store, order) => { if (order is FailedOrder bad) Debug.LogWarning("[Shop] not confirmed: " + bad.Details); };
                    _store.OnPurchaseFailed += (store, order) => Stop(order.FailureReason == PurchaseFailureReason.UserCancelled ? null : "It did not work. You did not pay.");
                    _store.OnPurchaseDeferred += (store, order) => Stop("Waiting for the payment. You get it when it is done.");
                    _store.OnPurchasesFetched += (store, orders) => { foreach (var order in orders.ConfirmedOrders) Restored(order); };
                    _store.OnPurchasesFetchFailed += (store, why) => Debug.LogWarning("[Shop] " + why.Message);
                }
                _connecting = true;
                _ = _store.Connect();
            }
            catch (Exception e)
            {
                // The game must go on without a shop.
                _connecting = false;
                Debug.LogWarning("[Shop] " + e.Message);
            }
        }

        static List<ProductDefinition> Definitions()
        {
            var list = new List<ProductDefinition>();
            foreach (var p in Products.All) list.Add(new ProductDefinition(p.Id, p.Once ? ProductType.NonConsumable : ProductType.Consumable));
            return list;
        }

        /// <summary>In the money of the player's country, as the store writes it. Null when the shop is closed.</summary>
        public string PriceOf(string id) => Ready ? _store.GetProductById(id, _name)?.metadata.localizedPriceString : null;

        public bool Buy(string id)
        {
            var product = Ready && !Busy ? _store.GetProductById(id, _name) : null;
            if (product == null) return false;
            _buying = id;
            _store.PurchaseProduct(product);
            return true;
        }

        /// <summary>For a new phone. iPhones need a button for this; Android does it at every start.</summary>
        public void Restore(Action<bool> done)
        {
            if (!Ready) { done(false); return; }
            // The pretend store cannot restore, but it can list what was bought.
            if (!LiveSettings.Now.realShop) { _store.FetchPurchases(_name); done(true); return; }
            _store.RestoreTransactions((store, ok, error) => { if (ok) _store.FetchPurchases(_name); done(ok); }, _name);
        }

        void Pending(string store, PendingOrder order)
        {
            var given = new List<Item>();
            foreach (var line in order.CartOrdered.Items())
            {
                string id = line.Product.definition.id;
                // Not saved means not confirmed, so the store brings it again next time.
                if (!Grant(id, order.Info.TransactionID + ":" + id)) { Stop("It could not be saved. Please open the game again."); return; }
                given.Add(Products.Of(id));
            }
            _store.ConfirmPurchase(order);
            _buying = null;
            foreach (var p in given) Bought?.Invoke(p);
        }

        void Restored(ConfirmedOrder order)
        {
            foreach (var line in order.CartOrdered.Items())
            {
                var p = Products.Of(line.Product.definition.id);
                if (p != null && p.Once && !SaveData.Now.HasProduct(p)) Grant(p.Id, order.Info.TransactionID + ":" + p.Id);
            }
        }

        void Stop(string message)
        {
            bool asked = _buying != null;
            _buying = null;
            if (asked && message != null) Failed?.Invoke(message);
        }
    }
}
