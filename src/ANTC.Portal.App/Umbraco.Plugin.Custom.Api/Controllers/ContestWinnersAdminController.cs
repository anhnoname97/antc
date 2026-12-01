using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Management.Controllers;
using Umbraco.Cms.Api.Management.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Plugin.Custom.Api.Models;
using Umbraco.Plugin.Custom.Core.Administration;
using Umbraco.Plugin.Custom.Core.Contest;

namespace Umbraco.Plugin.Custom.Api.Controllers;

[VersionedApiBackOfficeRoute("antc/contest-winners")]
[Authorize(Policy = AdministrationAccess.BackofficePolicy)]
public sealed class ContestWinnersAdminController(
    IContestWinnerAdminService winnerService,
    ContestReportingService reports,
    ContestAuditService audit,
    IBackOfficeSecurityAccessor security) : ManagementApiControllerBase
{
    [HttpGet("options")]
    public async Task<IActionResult> Options(CancellationToken ct) =>
        Ok(await reports.ContestsAsync(ct));

    [HttpGet("by-contest/{contestId:long}")]
    public async Task<IActionResult> GetWinnersByContest(
        long contestId,
        [FromQuery] string? search,
        [FromQuery] long? prizeId,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        try
        {
            var result = await winnerService.GetWinnersByContestAsync(contestId, search, prizeId, status, page, pageSize, ct);
            return Ok(result);
        }
        catch (ContestAdminValidationException ex)
        {
            return BadRequest(new ApiErrorResponse(new ApiError("VALIDATION", ex.Message, ex.Fields)));
        }
    }

    [HttpPut("by-contest/{contestId:long}/{drawId:long}/{rank:int}/fulfillment")]
    public async Task<IActionResult> UpdateFulfillment(
        long contestId,
        long drawId,
        int rank,
        [FromBody] UpdateWinnerFulfillmentRequest request,
        CancellationToken ct)
    {
        try
        {
            Guid actor = CurrentUserKey(security);
            var updated = await winnerService.UpdateFulfillmentAsync(contestId, drawId, rank, request, actor.ToString(), ct);
            if (updated is null)
            {
                return NotFound(new ApiErrorResponse(new ApiError("WINNER_NOT_FOUND", "Không tìm thấy người trúng thưởng.")));
            }

            await audit.RecordAsync(actor, "winner.fulfillment.update", new { ContestId = contestId, DrawId = drawId, Rank = rank, request.Status, request.DeliveryType }, null, ct);
            return Ok(updated);
        }
        catch (ContestAdminValidationException ex)
        {
            return BadRequest(new ApiErrorResponse(new ApiError("VALIDATION", ex.Message, ex.Fields)));
        }
        catch (ContestAdminConflictException ex)
        {
            return Conflict(new ApiErrorResponse(new ApiError(ex.Code, ex.Message)));
        }
    }

    [HttpPut("by-contest/{contestId:long}/bulk-fulfillment")]
    public async Task<IActionResult> BulkUpdateFulfillment(
        long contestId,
        [FromBody] BulkUpdateWinnerFulfillmentRequest request,
        CancellationToken ct)
    {
        try
        {
            Guid actor = CurrentUserKey(security);
            var result = await winnerService.BulkUpdateFulfillmentAsync(contestId, request, actor.ToString(), ct);
            await audit.RecordAsync(actor, "winner.fulfillment.bulk_update", new { ContestId = contestId, Count = result.UpdatedCount, request.Status, request.DeliveryType }, null, ct);
            return Ok(result);
        }
        catch (ContestAdminValidationException ex)
        {
            return BadRequest(new ApiErrorResponse(new ApiError("VALIDATION", ex.Message, ex.Fields)));
        }
        catch (ContestAdminConflictException ex)
        {
            return Conflict(new ApiErrorResponse(new ApiError(ex.Code, ex.Message)));
        }
    }

    [HttpGet("by-contest/{contestId:long}/export")]
    public async Task<IActionResult> Export(
        long contestId,
        [FromQuery] long? prizeId,
        [FromQuery] string? status,
        CancellationToken ct)
    {
        try
        {
            var rows = await winnerService.ExportWinnersByContestAsync(contestId, prizeId, status, ct);
            Guid actor = CurrentUserKey(security);
            await audit.RecordAsync(actor, "export.contest-winners", new { ContestId = contestId, PrizeId = prizeId, Status = status }, null, ct);

            return new ContestReportCsvResult(
                [
                    "STT", "Giải thưởng", "Hạng", "Mã dự thi", "Họ tên", "Số điện thoại",
                    "Điểm", "Thời điểm nộp", "Thời điểm quay", "Trạng thái trao giải",
                    "Hình thức nhận", "Mã vận đơn / Chuyển khoản", "Địa chỉ / STK",
                    "Ghi chú", "Thời điểm hoàn tất", "Người hoàn tất", "Trạng thái hủy", "Lý do hủy"
                ],
                CsvRows(rows),
                $"contest-{contestId}-winners"
            );
        }
        catch (ContestAdminValidationException ex)
        {
            return BadRequest(new ApiErrorResponse(new ApiError("VALIDATION", ex.Message, ex.Fields)));
        }
    }

    private static async IAsyncEnumerable<string[]> CsvRows(IReadOnlyList<ContestWinnerExportRow> rows)
    {
        foreach (var p in rows)
        {
            yield return [
                p.No.ToString(),
                p.PrizeName,
                p.Rank.ToString(),
                p.Code,
                p.FullName,
                p.Phone,
                p.Score.ToString(),
                p.SubmittedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
                p.DrawCreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                p.Status,
                p.DeliveryType ?? "",
                p.TrackingCode ?? "",
                p.RecipientAddress ?? (p.BankAccountInfo ?? ""),
                p.Notes ?? "",
                p.FulfilledAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
                p.FulfilledBy ?? "",
                p.Cancelled ? "Đã hủy" : "Hợp lệ",
                p.CancelReasonText ?? ""
            ];
        }
        await Task.CompletedTask;
    }
}
