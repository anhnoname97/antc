using System.Data;
using Microsoft.EntityFrameworkCore;
using Umbraco.Plugin.Custom.Core.Administration;
using Umbraco.Plugin.Custom.Core.Data;
using Umbraco.Plugin.Custom.Core.Quiz;

namespace Umbraco.Plugin.Custom.Core.Contest;

public interface IContestWinnerAdminService
{
    Task<ContestWinnerListResultDto> GetWinnersByContestAsync(
        long contestId, string? search, long? prizeId, string? status, int page, int pageSize, CancellationToken ct);

    Task<ContestWinnerItemDto> UpdateFulfillmentAsync(
        long contestId, long drawId, int rank, UpdateWinnerFulfillmentRequest request, string actor, CancellationToken ct);

    Task<IReadOnlyList<ContestWinnerExportRow>> ExportWinnersByContestAsync(
        long contestId, long? prizeId, string? status, CancellationToken ct);

    Task<BulkUpdateWinnerResult> BulkUpdateFulfillmentAsync(
        long contestId, BulkUpdateWinnerFulfillmentRequest request, string actor, CancellationToken ct);
}

public sealed class ContestWinnerAdminService(
    AppDbContext db,
    IContestAdminService admin,
    TimeProvider? timeProvider = null) : IContestWinnerAdminService
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;
    public async Task<ContestWinnerListResultDto> GetWinnersByContestAsync(
        long contestId, string? search, long? prizeId, string? status, int page, int pageSize, CancellationToken ct)
    {
        var contest = await db.ContestCampaigns.AsNoTracking().SingleOrDefaultAsync(c => c.Id == contestId, ct)
            ?? throw new ContestAdminValidationException(new Dictionary<string, string> { ["contestId"] = "Cuộc thi không tồn tại." });

        var prizes = await admin.ContestPrizesAsync(contestId, ct);
        var prizeOrder = prizes.ToDictionary(p => p.PrizeId, p => p.SortOrder);

        var draws = await db.Draws.AsNoTracking()
            .Where(d => d.ContestId == contestId)
            .Include(d => d.Winners)
            .OrderBy(d => d.CreatedAt)
            .ToListAsync(ct);

        // Chuan bi snapshot submitted map cho tat ca nguoi trung
        var allWinners = new List<(Draw Draw, DrawWinner Winner, DateTime? SubmittedAt)>();
        foreach (var draw in draws)
        {
            var entryIds = draw.Winners.Where(w => w.EntryId.HasValue).Select(w => w.EntryId!.Value).ToList();
            var submittedMap = ContestAdminService.ExtractSubmittedAtMap(draw.EligibleSnapshotJson, entryIds);
            foreach (var w in draw.Winners.OrderBy(w => w.Rank))
            {
                DateTime? sub = w.EntryId is { } eid ? submittedMap.GetValueOrDefault(eid) : null;
                allWinners.Add((draw, w, sub));
            }
        }

        // Tinh KPI toan bo nguoi trung cua cuoc thi (truoc khi ap bo loc search/status)
        int pendingCount = 0, verifiedCount = 0, shippingCount = 0, completedCount = 0, cancelledCount = 0;
        foreach (var (_, w, _) in allWinners)
        {
            if (w.CancelledAt != null)
            {
                cancelledCount++;
            }
            else
            {
                switch (w.FulfillmentStatus)
                {
                    case WinnerFulfillmentStatuses.Verified: verifiedCount++; break;
                    case WinnerFulfillmentStatuses.Shipping: shippingCount++; break;
                    case WinnerFulfillmentStatuses.Completed: completedCount++; break;
                    default: pendingCount++; break;
                }
            }
        }
        var kpi = new ContestWinnerKpiDto(allWinners.Count, pendingCount, verifiedCount, shippingCount, completedCount, cancelledCount);

        // Loc theo search, prizeId, status
        IEnumerable<(Draw Draw, DrawWinner Winner, DateTime? SubmittedAt)> query = allWinners;
        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.Winner.Code.ToLowerInvariant().Contains(term) ||
                x.Winner.FullName.ToLowerInvariant().Contains(term) ||
                x.Winner.Phone.Contains(term) ||
                (x.Winner.TrackingCode != null && x.Winner.TrackingCode.ToLowerInvariant().Contains(term)));
        }
        if (prizeId is { } pid && pid > 0)
        {
            query = query.Where(x => x.Draw.PrizeId == pid);
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            string st = status.Trim().ToLowerInvariant();
            if (st == "cancelled")
                query = query.Where(x => x.Winner.CancelledAt != null);
            else if (st == "active")
                query = query.Where(x => x.Winner.CancelledAt == null);
            else if (st is WinnerFulfillmentStatuses.Pending or WinnerFulfillmentStatuses.Verified or WinnerFulfillmentStatuses.Shipping or WinnerFulfillmentStatuses.Completed)
                query = query.Where(x => x.Winner.CancelledAt == null && (x.Winner.FulfillmentStatus ?? WinnerFulfillmentStatuses.Pending) == st);
        }

        // Sap xep: theo thu tu giai (SortOrder), roi thoi diem quay, roi rank
        var sorted = query.OrderBy(x => prizeOrder.GetValueOrDefault(x.Draw.PrizeId ?? 0, 9999))
            .ThenBy(x => x.Draw.CreatedAt)
            .ThenBy(x => x.Winner.Rank)
            .ToList();

        // Phan trang
        (page, pageSize) = NormalizePaging(page, pageSize);
        int total = sorted.Count;
        var pagedItems = sorted.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => MapItem(x.Draw, x.Winner, contest.Name, x.SubmittedAt)).ToList();

        var pagedResult = new PagedResult<ContestWinnerItemDto>(
            pagedItems, page, pageSize, total, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));

        return new ContestWinnerListResultDto(contest.Id, contest.Name, prizes, kpi, pagedResult);
    }

    public async Task<ContestWinnerItemDto> UpdateFulfillmentAsync(
        long contestId, long drawId, int rank, UpdateWinnerFulfillmentRequest request, string actor, CancellationToken ct)
    {
        var fields = new Dictionary<string, string>();
        string status = (request.Status ?? "").Trim().ToLowerInvariant();
        if (!WinnerFulfillmentStatuses.ValidUpdateStatuses.Contains(status))
            fields["status"] = "Trạng thái trao giải không hợp lệ.";

        string? deliveryType = string.IsNullOrWhiteSpace(request.DeliveryType) ? null : request.DeliveryType.Trim().ToLowerInvariant();
        if (deliveryType != null && !WinnerDeliveryTypes.All.Contains(deliveryType))
            fields["deliveryType"] = "Hình thức trao giải không hợp lệ.";

        string? tracking = request.TrackingCode?.Trim();
        if (tracking?.Length > 100) fields["trackingCode"] = "Mã vận đơn / mã giao dịch tối đa 100 ký tự.";

        string? address = request.RecipientAddress?.Trim();
        if (address?.Length > 500) fields["recipientAddress"] = "Địa chỉ nhận quà tối đa 500 ký tự.";

        string? bank = request.BankAccountInfo?.Trim();
        if (bank?.Length > 200) fields["bankAccountInfo"] = "Thông tin tài khoản ngân hàng tối đa 200 ký tự.";

        string? notes = request.Notes?.Trim();
        if (notes?.Length > 1000) fields["notes"] = "Ghi chú tối đa 1.000 ký tự.";

        if (fields.Count > 0) throw new ContestAdminValidationException(fields);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var winner = await db.DrawWinners.Include(w => w.Draw).ThenInclude(d => d!.Contest)
            .SingleOrDefaultAsync(w => w.DrawId == drawId && w.Rank == rank, ct)
            ?? throw new ContestAdminValidationException(new Dictionary<string, string> { ["winner"] = "Không tìm thấy người trúng giải." });

        if (winner.Draw!.ContestId != contestId)
            throw new ContestAdminValidationException(new Dictionary<string, string> { ["contestId"] = "Kết quả không thuộc cuộc thi này." });

        if (winner.CancelledAt != null)
            throw new ContestAdminConflictException("WINNER_CANCELLED", "Kết quả này đã bị hủy, không thể cập nhật tiến độ trao giải.");

        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        winner.FulfillmentStatus = status;
        winner.DeliveryType = deliveryType;
        winner.TrackingCode = tracking;
        winner.RecipientAddress = address;
        winner.BankAccountInfo = bank;
        winner.FulfillmentNotes = notes;
        winner.FulfillmentUpdatedAt = now;

        if (status == WinnerFulfillmentStatuses.Completed)
        {
            winner.FulfilledAt ??= now;
            winner.FulfilledBy = actor;
        }
        else
        {
            winner.FulfilledAt = null;
            winner.FulfilledBy = null;
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        DateTime? submittedAt = null;
        if (winner.EntryId is { } eid && !string.IsNullOrWhiteSpace(winner.Draw.EligibleSnapshotJson))
        {
            var map = ContestAdminService.ExtractSubmittedAtMap(winner.Draw.EligibleSnapshotJson, [eid]);
            submittedAt = map.GetValueOrDefault(eid);
        }

        return MapItem(winner.Draw, winner, winner.Draw.Contest?.Name ?? "", submittedAt);
    }

    public async Task<IReadOnlyList<ContestWinnerExportRow>> ExportWinnersByContestAsync(
        long contestId, long? prizeId, string? status, CancellationToken ct)
    {
        var result = await GetWinnersByContestAsync(contestId, null, prizeId, status, 1, 10000, ct);
        var rows = new List<ContestWinnerExportRow>();
        int no = 1;
        foreach (var item in result.Items.Items)
        {
            string statusLabel = item.Cancelled ? "Đã hủy" : WinnerFulfillmentStatuses.Labels.GetValueOrDefault(item.FulfillmentStatus, item.FulfillmentStatus);
            string? deliveryLabel = item.DeliveryType != null ? WinnerDeliveryTypes.Labels.GetValueOrDefault(item.DeliveryType, item.DeliveryType) : null;
            rows.Add(new ContestWinnerExportRow(
                no++,
                item.PrizeName ?? item.PrizeCode ?? "Giải thưởng",
                item.Rank,
                item.Code,
                item.FullName,
                item.Phone,
                item.Score,
                item.SubmittedAt,
                item.DrawCreatedAt,
                statusLabel,
                deliveryLabel,
                item.TrackingCode,
                item.RecipientAddress,
                item.BankAccountInfo,
                item.FulfillmentNotes,
                item.FulfilledAt,
                item.FulfilledBy,
                item.Cancelled,
                item.CancelReasonText));
        }
        return rows;
    }

    public async Task<BulkUpdateWinnerResult> BulkUpdateFulfillmentAsync(
        long contestId, BulkUpdateWinnerFulfillmentRequest request, string actor, CancellationToken ct)
    {
        var contest = await db.ContestCampaigns.AsNoTracking().SingleOrDefaultAsync(c => c.Id == contestId, ct)
            ?? throw new ContestAdminValidationException(new Dictionary<string, string> { ["contestId"] = "Cuộc thi không tồn tại." });

        if (request.Targets is null || request.Targets.Count == 0)
            throw new ContestAdminValidationException(new Dictionary<string, string> { ["targets"] = "Phải chọn ít nhất một thí sinh để cập nhật." });

        string status = (request.Status ?? "").Trim().ToLowerInvariant();
        if (!WinnerFulfillmentStatuses.ValidUpdateStatuses.Contains(status))
            throw new ContestAdminValidationException(new Dictionary<string, string> { ["status"] = "Trạng thái trao giải không hợp lệ." });

        string? deliveryType = string.IsNullOrWhiteSpace(request.DeliveryType) ? null : request.DeliveryType.Trim().ToLowerInvariant();
        if (deliveryType != null && !WinnerDeliveryTypes.All.Contains(deliveryType))
            throw new ContestAdminValidationException(new Dictionary<string, string> { ["deliveryType"] = "Hình thức nhận giải không hợp lệ." });

        string? notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        var drawIds = request.Targets.Select(t => t.DrawId).Distinct().ToList();
        var draws = await db.Draws
            .Where(d => drawIds.Contains(d.Id) && d.ContestId == contestId)
            .Include(d => d.Winners)
            .ToListAsync(ct);

        var targetLookup = request.Targets.ToLookup(t => t.DrawId, t => t.Rank);
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        int updatedCount = 0;
        var skippedCodes = new List<string>();

        foreach (var draw in draws)
        {
            var ranks = targetLookup[draw.Id].ToHashSet();
            foreach (var winner in draw.Winners.Where(w => ranks.Contains(w.Rank)))
            {
                if (winner.CancelledAt != null)
                {
                    skippedCodes.Add(winner.Code);
                    continue;
                }

                winner.FulfillmentStatus = status;
                if (deliveryType != null)
                {
                    winner.DeliveryType = deliveryType;
                }

                if (!string.IsNullOrEmpty(notes))
                {
                    winner.FulfillmentNotes = string.IsNullOrWhiteSpace(winner.FulfillmentNotes)
                        ? notes
                        : $"{winner.FulfillmentNotes}\n[{now:yyyy-MM-dd HH:mm}] {notes}";
                }

                winner.FulfillmentUpdatedAt = now;

                if (status == WinnerFulfillmentStatuses.Completed)
                {
                    winner.FulfilledAt ??= now;
                    winner.FulfilledBy = actor;
                }
                else
                {
                    winner.FulfilledAt = null;
                    winner.FulfilledBy = null;
                }

                updatedCount++;
            }
        }

        if (updatedCount > 0)
        {
            await db.SaveChangesAsync(ct);
        }

        return new BulkUpdateWinnerResult(updatedCount, skippedCodes);
    }

    private static ContestWinnerItemDto MapItem(Draw draw, DrawWinner w, string contestName, DateTime? submittedAt)
    {
        bool cancelled = w.CancelledAt != null;
        string fulfillmentStatus = cancelled ? WinnerFulfillmentStatuses.Cancelled : (w.FulfillmentStatus ?? WinnerFulfillmentStatuses.Pending);
        return new ContestWinnerItemDto(
            draw.Id,
            w.Rank,
            draw.ContestId ?? 0,
            contestName,
            draw.PrizeId,
            draw.PrizeCode,
            draw.PrizeName,
            w.EntryId,
            w.Code,
            w.FullName,
            w.Phone,
            w.Score,
            submittedAt,
            AsUtc(draw.CreatedAt),
            cancelled,
            w.CancelledAt is { } cat ? AsUtc(cat) : null,
            w.CancelledBy,
            w.CancelReasonCode,
            w.CancelReasonText,
            fulfillmentStatus,
            w.DeliveryType,
            w.TrackingCode,
            w.RecipientAddress,
            w.BankAccountInfo,
            w.FulfillmentNotes,
            w.FulfilledAt is { } fat ? AsUtc(fat) : null,
            w.FulfilledBy,
            w.FulfillmentUpdatedAt is { } uat ? AsUtc(uat) : null);
    }

    private static (int Page, int PageSize) NormalizePaging(int page, int pageSize) =>
        (Math.Max(1, page), Math.Clamp(pageSize, 1, 100));

    private static DateTime AsUtc(DateTime dt) => DateTime.SpecifyKind(dt, DateTimeKind.Utc);
}
