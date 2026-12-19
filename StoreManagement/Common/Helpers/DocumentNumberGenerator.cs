using Microsoft.EntityFrameworkCore;
using StoreManagement.Repository;

namespace StoreManagement.Common.Helpers;

/// <summary>
/// Generates concurrency-safe yearly sequential document numbers (e.g. SAL-2026-00001).
/// Must be called inside an active database transaction.
/// </summary>
public static class DocumentNumberGenerator
{
    public static async Task AcquireResourceLockAsync(
        IUnitOfWork unitOfWork,
        string lockName,
        CancellationToken ct = default)
    {
        if (!unitOfWork.IsSqlServer)
            return;

        await unitOfWork.ExecuteSqlInterpolatedAsync(
            $"EXEC sp_getapplock @Resource = {lockName}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000",
            ct);
    }

    public static async Task<string> NextNumberAsync(
        IUnitOfWork unitOfWork,
        string prefix,
        DateTime documentDate,
        IQueryable<string> existingNumbersQuery,
        CancellationToken ct = default)
    {
        var year = documentDate.Year;
        var yearPrefix = $"{prefix}-{year}-";

        await AcquireResourceLockAsync(unitOfWork, $"StoreManagement_DocSeq_{prefix}_{year}", ct);

        var lastNumber = await existingNumbersQuery
            .Where(n => n.StartsWith(yearPrefix))
            .OrderByDescending(n => n)
            .FirstOrDefaultAsync(ct);

        var nextSeq = 1;
        if (!string.IsNullOrEmpty(lastNumber) && lastNumber.Length > yearPrefix.Length)
        {
            var suffix = lastNumber[yearPrefix.Length..];
            if (int.TryParse(suffix, out var parsed))
            {
                nextSeq = parsed + 1;
            }
        }

        return $"{yearPrefix}{nextSeq:D5}";
    }
}
