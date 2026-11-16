using System.Collections.Generic;
using Zillneuron.InAppPurchase;

public interface IPurchaser : IProductPurchaser
{
    void RestorePurchases();

    List<InAppProduct> GetProducts();

    int FromAdsProductsCount { get; }
}
