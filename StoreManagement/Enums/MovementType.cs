namespace StoreManagement.Enums;

/// <summary>
/// Controlled set of auditable inventory movement types.
/// </summary>
public enum MovementType
{
    OpeningStock = 1,
    Purchase = 2,
    Sale = 3,
    SalesReturn = 4,
    PurchaseReturn = 5,
    CancellationReversal = 6
}
