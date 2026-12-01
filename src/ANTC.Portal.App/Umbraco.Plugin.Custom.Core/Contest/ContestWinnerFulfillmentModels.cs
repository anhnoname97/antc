using Umbraco.Plugin.Custom.Core.Quiz;

namespace Umbraco.Plugin.Custom.Core.Contest;

public static class WinnerFulfillmentStatuses
{
    public const string Pending = "pending";     // Chờ liên hệ / Mới trúng
    public const string Verified = "verified";   // Đã liên hệ & xác minh
    public const string Shipping = "shipping";   // Đang gửi quà / Đang chuyển khoản
    public const string Completed = "completed"; // Đã nhận thưởng / Hoàn tất
    public const string Cancelled = "cancelled"; // Đã bị hủy

    public static readonly IReadOnlySet<string> ValidUpdateStatuses = new HashSet<string>(StringComparer.Ordinal)
    {
        Pending, Verified, Shipping, Completed
    };

    public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
    {
        [Pending] = "Chờ xử lý",
        [Verified] = "Đã xác minh",
        [Shipping] = "Đang trao giải",
        [Completed] = "Đã hoàn tất",
        [Cancelled] = "Đã hủy"
    };
}

public static class WinnerDeliveryTypes
{
    public const string BankTransfer = "bank_transfer"; // Chuyển khoản ngân hàng
    public const string Postal = "postal";               // Gửi bưu chính / chuyển phát
    public const string InPerson = "in_person";         // Trao trực tiếp
    public const string Other = "other";                 // Khác

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        BankTransfer, Postal, InPerson, Other
    };

    public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
    {
        [BankTransfer] = "Chuyển khoản",
        [Postal] = "Gửi bưu điện",
        [InPerson] = "Trao trực tiếp",
        [Other] = "Hình thức khác"
    };
}

public sealed record ContestWinnerItemDto(
    long DrawId,
    int Rank,
    long ContestId,
    string ContestName,
    long? PrizeId,
    string? PrizeCode,
    string? PrizeName,
    long? EntryId,
    string Code,
    string FullName,
    string Phone,
    int Score,
    DateTime? SubmittedAt,
    DateTime DrawCreatedAt,
    bool Cancelled,
    DateTime? CancelledAt,
    string? CancelledBy,
    string? CancelReasonCode,
    string? CancelReasonText,
    string FulfillmentStatus,
    string? DeliveryType,
    string? TrackingCode,
    string? RecipientAddress,
    string? BankAccountInfo,
    string? FulfillmentNotes,
    DateTime? FulfilledAt,
    string? FulfilledBy,
    DateTime? FulfillmentUpdatedAt);

public sealed record ContestWinnerKpiDto(
    int TotalWinners,
    int PendingCount,
    int VerifiedCount,
    int ShippingCount,
    int CompletedCount,
    int CancelledCount);

public sealed record ContestWinnerListResultDto(
    long ContestId,
    string ContestName,
    IReadOnlyList<ContestPrizeDto> Prizes,
    ContestWinnerKpiDto Kpi,
    PagedResult<ContestWinnerItemDto> Items);

public sealed record UpdateWinnerFulfillmentRequest(
    string Status,
    string? DeliveryType,
    string? TrackingCode,
    string? RecipientAddress,
    string? BankAccountInfo,
    string? Notes);

public sealed record ContestWinnerExportRow(
    int No,
    string PrizeName,
    int Rank,
    string Code,
    string FullName,
    string Phone,
    int Score,
    DateTime? SubmittedAt,
    DateTime DrawCreatedAt,
    string Status,
    string? DeliveryType,
    string? TrackingCode,
    string? RecipientAddress,
    string? BankAccountInfo,
    string? Notes,
    DateTime? FulfilledAt,
    string? FulfilledBy,
    bool Cancelled,
    string? CancelReasonText);

public sealed record WinnerTargetKey(long DrawId, int Rank);

public sealed record BulkUpdateWinnerFulfillmentRequest(
    IReadOnlyList<WinnerTargetKey> Targets,
    string Status,
    string? DeliveryType,
    string? Notes);

public sealed record BulkUpdateWinnerResult(
    int UpdatedCount,
    IReadOnlyList<string> SkippedCodes);
