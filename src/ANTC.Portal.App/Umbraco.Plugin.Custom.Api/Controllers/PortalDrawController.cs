using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Security;
using Umbraco.Plugin.Custom.Api.Models;
using Umbraco.Plugin.Custom.Core.Administration;
using Umbraco.Plugin.Custom.Core.Contest;

namespace Umbraco.Plugin.Custom.Api.Controllers;

public sealed record PortalSpinRequest(long? PrizeId, int? MinScore, Guid? RequestId, int? Count = 1);

public sealed record PortalCancelRequest(string? ReasonCode, string? ReasonText);

public sealed record PortalDisplayRequest(bool? ShowLiveBadge, bool? ShowAntiScamTicker, bool? TransparentBackground);

/// <summary>API quay so cho thanh vien Ban to chuc quay so (cookie thanh vien). Moi phan hoi deu che ten va so dien thoai.</summary>
[ApiController]
[Route("api/v1/quay-so")]
[Authorize(Policy = DrawMemberAccess.Policy)]
public sealed class PortalDrawController(PortalDrawService service, IMemberManager members) : ControllerBase
{
    /// <summary>Quay số portal: lấy token antiforgery cho thao tác quay.</summary>
    [HttpGet("antiforgery")]
    public IActionResult Antiforgery([FromServices] IAntiforgery antiforgery)
    {
        Response.Headers.CacheControl = "no-store";
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { tokens.RequestToken, tokens.HeaderName });
    }

    /// <summary>Quay số portal: danh sách cuộc thi đã kết thúc (EndAt + SubmitGraceHours đã qua), mới nhất trước.</summary>
    [HttpGet("contests")]
    public Task<IActionResult> Contests(CancellationToken ct) => Execute(async () => Ok(await service.ListFinishedAsync(ct)));

    /// <summary>Quay số portal: chi tiết một cuộc thi đã kết thúc, giải thưởng, số liệu danh sách và người đã trúng.</summary>
    [HttpGet("contests/{id:long}")]
    public Task<IActionResult> Contest(long id, int? minScore, CancellationToken ct) => Execute(async () =>
    {
        if (minScore < 0) throw new ContestAdminValidationException(new Dictionary<string, string> { ["minScore"] = "Điểm tối thiểu không được âm." });
        return Ok(await service.GetAsync(id, minScore, ct));
    });

    /// <summary>Quay số portal: quay một người trúng cho một giải; gửi lại cùng requestId trả về lần quay cũ.</summary>
    [HttpPost("contests/{id:long}/spin")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Spin(long id, [FromBody] PortalSpinRequest request, CancellationToken ct) => Execute(async () =>
    {
        var fields = new Dictionary<string, string>();
        if (request.RequestId is null || request.RequestId == Guid.Empty) fields["requestId"] = "Phải gửi mã yêu cầu để chống quay lặp khi thử lại.";
        if (request.PrizeId is null or <= 0) fields["prizeId"] = "Phải chọn giải thưởng.";
        if (request.MinScore is null or < 0) fields["minScore"] = "Điểm tối thiểu là bắt buộc và không được âm.";
        int count = request.Count ?? 1;
        if (count < 1) fields["count"] = "Số lượng người quay phải từ 1 trở lên.";
        if (fields.Count > 0) throw new ContestAdminValidationException(fields);
        var member = await members.GetCurrentMemberAsync();
        if (member is null) return Unauthorized(Error("UNAUTHORIZED", "Vui lòng đăng nhập khu vực quay số."));
        return Ok(await service.SpinAsync(id, request.PrizeId!.Value, request.MinScore!.Value, count, request.RequestId!.Value, "member:" + member.Key, ct));
    });

    /// <summary>Quay số portal: hủy một kết quả trúng có lý do; trả lại suất giải nhưng người bị hủy không quay vào lại được.</summary>
    [HttpPost("contests/{id:long}/winners/{drawId:long}/{rank:int}/cancel")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Cancel(long id, long drawId, int rank, [FromBody] PortalCancelRequest request, CancellationToken ct) => Execute(async () =>
    {
        var member = await members.GetCurrentMemberAsync();
        if (member is null) return Unauthorized(Error("UNAUTHORIZED", "Vui lòng đăng nhập khu vực quay số."));
        return Ok(await service.CancelWinnerAsync(id, drawId, rank, request.ReasonCode, request.ReasonText, member.UserName!, member.Key, ct));
    });

    /// <summary>Quay số portal: đọc tùy chọn hiển thị của cuộc thi; chưa lưu thì trả mặc định.</summary>
    [HttpGet("contests/{id:long}/display")]
    public Task<IActionResult> GetDisplay(long id, CancellationToken ct) => Execute(async () => Ok(await service.GetDisplayAsync(id, ct)));

    /// <summary>Quay số portal: lưu tùy chọn hiển thị của cuộc thi; phải gửi đủ ba trường.</summary>
    [HttpPut("contests/{id:long}/display")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> SaveDisplay(long id, [FromBody] PortalDisplayRequest request, CancellationToken ct) => Execute(async () =>
    {
        var fields = new Dictionary<string, string>();
        if (request.ShowLiveBadge is null) fields["showLiveBadge"] = "Phải gửi giá trị showLiveBadge.";
        if (request.ShowAntiScamTicker is null) fields["showAntiScamTicker"] = "Phải gửi giá trị showAntiScamTicker.";
        if (request.TransparentBackground is null) fields["transparentBackground"] = "Phải gửi giá trị transparentBackground.";
        if (fields.Count > 0) throw new ContestAdminValidationException(fields);
        var member = await members.GetCurrentMemberAsync();
        if (member is null) return Unauthorized(Error("UNAUTHORIZED", "Vui lòng đăng nhập khu vực quay số."));
        return Ok(await service.SaveDisplayAsync(id,
            new(request.ShowLiveBadge!.Value, request.ShowAntiScamTicker!.Value, request.TransparentBackground!.Value), member.UserName!, ct));
    });

    /// <summary>Quay số portal: đọc trạng thái đồng bộ thời gian thực cho máy trình chiếu / máy điều khiển (Task 3.1).</summary>
    [HttpGet("contests/{id:long}/sync")]
    public Task<IActionResult> GetSync(long id, CancellationToken ct) => Execute(async () => Ok(await service.GetSyncStateAsync(id, ct)));

    /// <summary>Quay số portal: cập nhật lệnh/trạng thái đồng bộ từ máy điều khiển.</summary>
    [HttpPost("contests/{id:long}/sync")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> UpdateSync(long id, [FromBody] PortalDrawSyncCommand command, CancellationToken ct) => Execute(async () =>
    {
        var member = await members.GetCurrentMemberAsync();
        if (member is null) return Unauthorized(Error("UNAUTHORIZED", "Vui lòng đăng nhập khu vực quay số."));
        return Ok(await service.UpdateSyncStateAsync(id, command, member.UserName!, ct));
    });

    /// <summary>Quay số portal: máy trình chiếu ping định kỳ báo trạng thái kết nối.</summary>
    [HttpPost("contests/{id:long}/stage-ping")]
    public Task<IActionResult> StagePing(long id, CancellationToken ct) => Execute(async () =>
    {
        await service.PingStageAsync(id, ct);
        return Ok(new { success = true });
    });

    private async Task<IActionResult> Execute(Func<Task<IActionResult>> action)
    {
        Response.Headers.CacheControl = "no-store";
        try { return await action(); }
        catch (ContestAdminValidationException e) { return BadRequest(new ApiErrorResponse(new ApiError("VALIDATION", e.Message, e.Fields))); }
        catch (ContestAdminConflictException e) { return Conflict(Error(e.Code, e.Message)); }
        catch (PortalDrawContestNotFoundException e) { return NotFound(Error(e.Code, e.Message)); }
        catch (PortalDrawWinnerNotFoundException e) { return NotFound(Error(e.Code, e.Message)); }
    }

    private static ApiErrorResponse Error(string code, string message) => new(new ApiError(code, message));
}
