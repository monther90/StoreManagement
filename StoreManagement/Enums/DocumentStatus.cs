namespace StoreManagement.Enums;

/// <summary>
/// Document lifecycle status. V1 confirms documents immediately upon creation (no Draft state).
/// </summary>
public enum DocumentStatus
{
    Confirmed = 1,
    Cancelled = 2
}
