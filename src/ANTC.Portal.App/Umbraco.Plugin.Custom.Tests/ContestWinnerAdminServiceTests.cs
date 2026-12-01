using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Umbraco.Plugin.Custom.Core.Contest;
using Umbraco.Plugin.Custom.Core.Data;

namespace Umbraco.Plugin.Custom.Tests;

public class ContestWinnerAdminServiceTests
{
    [Fact]
    public async Task GetWinnersByContestAsync_ReturnsWinnersAndAccurateKpi()
    {
        await using var f = await WinnerFixture.Create();

        // Thêm 5 thí sinh và quay giải 3 người trúng
        for (int i = 1; i <= 5; i++)
        {
            var p = f.Person($"090123450{i}", 10, i * 2);
            p.FullName = $"Thí sinh {i}";
        }
        await f.Db.SaveChangesAsync();

        var draw = await f.DrawService.CreateDrawAsync(f.Request(10, 3), "actor", default);

        // Winner 1 giữ nguyên pending
        // Winner 2 cập nhật sang verified
        await f.WinnerService.UpdateFulfillmentAsync(
            f.ContestId, draw.Id, 2,
            new UpdateWinnerFulfillmentRequest(WinnerFulfillmentStatuses.Verified, WinnerDeliveryTypes.Postal, null, "123 Ba Đình", null, "Đã gọi xác minh"),
            "staff-1", default);

        // Winner 3 bị hủy giải (soft-cancel)
        var winner3Entity = await f.Db.DrawWinners.SingleAsync(w => w.DrawId == draw.Id && w.Rank == 3);
        winner3Entity.CancelledAt = DateTime.UtcNow;
        winner3Entity.CancelledBy = "admin-1";
        winner3Entity.CancelReasonCode = "CHEATING";
        winner3Entity.CancelReasonText = "Gian lận thông tin";
        await f.Db.SaveChangesAsync();

        var result = await f.WinnerService.GetWinnersByContestAsync(f.ContestId, null, null, null, 1, 20, default);

        Assert.Equal(f.ContestId, result.ContestId);
        Assert.Equal("Cuộc thi A", result.ContestName);
        Assert.Single(result.Prizes);

        // Kiểm tra KPI
        Assert.Equal(3, result.Kpi.TotalWinners);
        Assert.Equal(1, result.Kpi.PendingCount);
        Assert.Equal(1, result.Kpi.VerifiedCount);
        Assert.Equal(0, result.Kpi.ShippingCount);
        Assert.Equal(0, result.Kpi.CompletedCount);
        Assert.Equal(1, result.Kpi.CancelledCount);

        // Kiểm tra danh sách items
        Assert.Equal(3, result.Items.TotalItems);
        Assert.Equal(3, result.Items.Items.Count);

        var winner1 = result.Items.Items.Single(w => w.Rank == 1);
        Assert.Equal(WinnerFulfillmentStatuses.Pending, winner1.FulfillmentStatus);
        Assert.False(winner1.Cancelled);

        var winner2 = result.Items.Items.Single(w => w.Rank == 2);
        Assert.Equal(WinnerFulfillmentStatuses.Verified, winner2.FulfillmentStatus);
        Assert.Equal(WinnerDeliveryTypes.Postal, winner2.DeliveryType);
        Assert.Equal("123 Ba Đình", winner2.RecipientAddress);
        Assert.Equal("Đã gọi xác minh", winner2.FulfillmentNotes);

        var winner3 = result.Items.Items.Single(w => w.Rank == 3);
        Assert.True(winner3.Cancelled);
        Assert.Equal("Gian lận thông tin", winner3.CancelReasonText);
        Assert.Equal(WinnerFulfillmentStatuses.Cancelled, winner3.FulfillmentStatus);
    }

    [Fact]
    public async Task GetWinnersByContestAsync_FiltersBySearchAndStatus()
    {
        await using var f = await WinnerFixture.Create();
        var p1 = f.Person("0988111222", 10); p1.FullName = "Trần Văn Nam";
        var p2 = f.Person("0977333444", 10); p2.FullName = "Lê Thị Thảo";
        await f.Db.SaveChangesAsync();

        var draw = await f.DrawService.CreateDrawAsync(f.Request(10, 2), "actor", default);

        // Filter by name
        var byName = await f.WinnerService.GetWinnersByContestAsync(f.ContestId, "Văn Nam", null, null, 1, 10, default);
        Assert.Single(byName.Items.Items);
        Assert.Equal("Trần Văn Nam", byName.Items.Items[0].FullName);

        // Filter by phone
        var byPhone = await f.WinnerService.GetWinnersByContestAsync(f.ContestId, "0977333", null, null, 1, 10, default);
        Assert.Single(byPhone.Items.Items);
        Assert.Equal("Lê Thị Thảo", byPhone.Items.Items[0].FullName);

        // Cập nhật 1 người sang completed
        await f.WinnerService.UpdateFulfillmentAsync(
            f.ContestId, draw.Id, byName.Items.Items[0].Rank,
            new UpdateWinnerFulfillmentRequest(WinnerFulfillmentStatuses.Completed, WinnerDeliveryTypes.BankTransfer, "FT123456", null, "VCB 0011002233", "Đã CK"),
            "finance-team", default);

        // Filter by status completed
        var byCompleted = await f.WinnerService.GetWinnersByContestAsync(f.ContestId, null, null, WinnerFulfillmentStatuses.Completed, 1, 10, default);
        Assert.Single(byCompleted.Items.Items);
        Assert.Equal("Trần Văn Nam", byCompleted.Items.Items[0].FullName);

        // Filter by status pending
        var byPending = await f.WinnerService.GetWinnersByContestAsync(f.ContestId, null, null, WinnerFulfillmentStatuses.Pending, 1, 10, default);
        Assert.Single(byPending.Items.Items);
        Assert.Equal("Lê Thị Thảo", byPending.Items.Items[0].FullName);
    }

    [Fact]
    public async Task UpdateFulfillmentAsync_UpdatesFulfillmentFieldsAndAutoSetsFulfilledAt()
    {
        await using var f = await WinnerFixture.Create();
        f.Person("0912999888", 10);
        await f.Db.SaveChangesAsync();

        var draw = await f.DrawService.CreateDrawAsync(f.Request(10, 1), "actor", default);

        // 1. Cập nhật sang shipping
        var shippingResult = await f.WinnerService.UpdateFulfillmentAsync(
            f.ContestId, draw.Id, 1,
            new UpdateWinnerFulfillmentRequest(
                WinnerFulfillmentStatuses.Shipping,
                WinnerDeliveryTypes.Postal,
                "VNPOST-999888",
                "Số 1 Hoàng Hoa Thám, HN",
                null,
                "Đã bàn giao bưu tá"
            ),
            "operator-1", default);

        Assert.NotNull(shippingResult);
        Assert.Equal(WinnerFulfillmentStatuses.Shipping, shippingResult.FulfillmentStatus);
        Assert.Equal(WinnerDeliveryTypes.Postal, shippingResult.DeliveryType);
        Assert.Equal("VNPOST-999888", shippingResult.TrackingCode);
        Assert.Equal("Số 1 Hoàng Hoa Thám, HN", shippingResult.RecipientAddress);
        Assert.Equal("Đã bàn giao bưu tá", shippingResult.FulfillmentNotes);
        Assert.Null(shippingResult.FulfilledAt);

        // 2. Cập nhật sang completed -> Phải tự động set FulfilledAt & FulfilledBy
        var completedResult = await f.WinnerService.UpdateFulfillmentAsync(
            f.ContestId, draw.Id, 1,
            new UpdateWinnerFulfillmentRequest(
                WinnerFulfillmentStatuses.Completed,
                WinnerDeliveryTypes.Postal,
                "VNPOST-999888",
                "Số 1 Hoàng Hoa Thám, HN",
                null,
                "Người nhận đã ký nhận bưu phẩm"
            ),
            "operator-2", default);

        Assert.NotNull(completedResult);
        Assert.Equal(WinnerFulfillmentStatuses.Completed, completedResult.FulfillmentStatus);
        Assert.NotNull(completedResult.FulfilledAt);
        Assert.Equal("operator-2", completedResult.FulfilledBy);
        Assert.Equal("Người nhận đã ký nhận bưu phẩm", completedResult.FulfillmentNotes);
    }

    [Fact]
    public async Task UpdateFulfillmentAsync_WhenWinnerIsCancelled_ThrowsConflictException()
    {
        await using var f = await WinnerFixture.Create();
        f.Person("0912111222", 10);
        await f.Db.SaveChangesAsync();

        var draw = await f.DrawService.CreateDrawAsync(f.Request(10, 1), "actor", default);

        // Hủy giải (soft-cancel)
        var winnerEntity = await f.Db.DrawWinners.SingleAsync(w => w.DrawId == draw.Id && w.Rank == 1);
        winnerEntity.CancelledAt = DateTime.UtcNow;
        winnerEntity.CancelledBy = "admin-1";
        winnerEntity.CancelReasonCode = "UNREACHABLE";
        winnerEntity.CancelReasonText = "Không liên lạc được sau 3 ngày";
        await f.Db.SaveChangesAsync();

        // Cố gắng cập nhật trao giải cho người đã bị hủy -> phải ném WINNER_CANCELLED
        var ex = await Assert.ThrowsAsync<ContestAdminConflictException>(() =>
            f.WinnerService.UpdateFulfillmentAsync(
                f.ContestId, draw.Id, 1,
                new UpdateWinnerFulfillmentRequest(WinnerFulfillmentStatuses.Verified, null, null, null, null, null),
                "admin-1", default));

        Assert.Equal("WINNER_CANCELLED", ex.Code);
    }

    [Fact]
    public async Task UpdateFulfillmentAsync_InvalidStatusOrDeliveryType_ThrowsValidationException()
    {
        await using var f = await WinnerFixture.Create();
        f.Person("0912333444", 10);
        await f.Db.SaveChangesAsync();

        var draw = await f.DrawService.CreateDrawAsync(f.Request(10, 1), "actor", default);

        // Trạng thái không hợp lệ
        var exStatus = await Assert.ThrowsAsync<ContestAdminValidationException>(() =>
            f.WinnerService.UpdateFulfillmentAsync(
                f.ContestId, draw.Id, 1,
                new UpdateWinnerFulfillmentRequest("invalid_status", null, null, null, null, null),
                "actor", default));
        Assert.True(exStatus.Fields.ContainsKey("status"));

        // Hình thức nhận thưởng không hợp lệ
        var exDelivery = await Assert.ThrowsAsync<ContestAdminValidationException>(() =>
            f.WinnerService.UpdateFulfillmentAsync(
                f.ContestId, draw.Id, 1,
                new UpdateWinnerFulfillmentRequest(WinnerFulfillmentStatuses.Pending, "invalid_delivery", null, null, null, null),
                "actor", default));
        Assert.True(exDelivery.Fields.ContainsKey("deliveryType"));
    }

    [Fact]
    public async Task ExportWinnersByContestAsync_PreservesVietnameseTextAndCorrectOrder()
    {
        await using var f = await WinnerFixture.Create();
        var p1 = f.Person("0911000111", 10, 5); p1.FullName = "Vũ Thị Mai";
        var p2 = f.Person("0922000222", 10, 10); p2.FullName = "Nguyễn Quốc Bảo";
        await f.Db.SaveChangesAsync();

        var draw = await f.DrawService.CreateDrawAsync(f.Request(10, 2), "actor", default);

        await f.WinnerService.UpdateFulfillmentAsync(
            f.ContestId, draw.Id, 1,
            new UpdateWinnerFulfillmentRequest(WinnerFulfillmentStatuses.Shipping, WinnerDeliveryTypes.BankTransfer, "FT998877", null, "BIDV 12345678", "Đang xử lý ủy nhiệm chi"),
            "accountant", default);

        var rows = await f.WinnerService.ExportWinnersByContestAsync(f.ContestId, null, null, default);

        Assert.Equal(2, rows.Count);
        Assert.Equal(1, rows[0].No);
        Assert.Equal(2, rows[1].No);

        var r1 = rows.Single(r => r.Rank == 1);
        Assert.Equal("Đang trao giải", r1.Status);
        Assert.Equal("Chuyển khoản", r1.DeliveryType);
        Assert.Equal("FT998877", r1.TrackingCode);
        Assert.Equal("BIDV 12345678", r1.BankAccountInfo);
        Assert.Equal("Đang xử lý ủy nhiệm chi", r1.Notes);
    }

    [Fact]
    public async Task BulkUpdateFulfillmentAsync_UpdatesMultipleWinners_AndAutoSetsFulfilledAtWhenCompleted()
    {
        await using var f = await WinnerFixture.Create();
        f.Person("0933111222", 10);
        f.Person("0933222333", 10);
        f.Person("0933444555", 10);
        await f.Db.SaveChangesAsync();

        var draw = await f.DrawService.CreateDrawAsync(f.Request(10, 3), "actor", default);

        var bulkReq = new BulkUpdateWinnerFulfillmentRequest(
            [new WinnerTargetKey(draw.Id, 1), new WinnerTargetKey(draw.Id, 2)],
            WinnerFulfillmentStatuses.Completed,
            WinnerDeliveryTypes.Postal,
            "Bàn giao bưu cục đợt 1"
        );

        var bulkResult = await f.WinnerService.BulkUpdateFulfillmentAsync(f.ContestId, bulkReq, "bulk-operator", default);

        Assert.Equal(2, bulkResult.UpdatedCount);
        Assert.Empty(bulkResult.SkippedCodes);

        var w1 = await f.Db.DrawWinners.SingleAsync(w => w.DrawId == draw.Id && w.Rank == 1);
        Assert.Equal(WinnerFulfillmentStatuses.Completed, w1.FulfillmentStatus);
        Assert.Equal(WinnerDeliveryTypes.Postal, w1.DeliveryType);
        Assert.Equal("bulk-operator", w1.FulfilledBy);
        Assert.NotNull(w1.FulfilledAt);
        Assert.Equal("Bàn giao bưu cục đợt 1", w1.FulfillmentNotes);

        var w2 = await f.Db.DrawWinners.SingleAsync(w => w.DrawId == draw.Id && w.Rank == 2);
        Assert.Equal(WinnerFulfillmentStatuses.Completed, w2.FulfillmentStatus);
        Assert.NotNull(w2.FulfilledAt);

        var w3 = await f.Db.DrawWinners.SingleAsync(w => w.DrawId == draw.Id && w.Rank == 3);
        Assert.Equal(WinnerFulfillmentStatuses.Pending, w3.FulfillmentStatus);
        Assert.Null(w3.FulfilledAt);
    }

    [Fact]
    public async Task BulkUpdateFulfillmentAsync_SkipsCancelledWinners()
    {
        await using var f = await WinnerFixture.Create();
        f.Person("0944111222", 10);
        f.Person("0944333444", 10);
        await f.Db.SaveChangesAsync();

        var draw = await f.DrawService.CreateDrawAsync(f.Request(10, 2), "actor", default);

        // Hủy thí sinh 2
        var w2 = await f.Db.DrawWinners.SingleAsync(w => w.DrawId == draw.Id && w.Rank == 2);
        w2.CancelledAt = DateTime.UtcNow;
        w2.CancelledBy = "admin";
        w2.CancelReasonCode = "INVALID_PHONE";
        w2.CancelReasonText = "SĐT sai";
        await f.Db.SaveChangesAsync();

        var bulkReq = new BulkUpdateWinnerFulfillmentRequest(
            [new WinnerTargetKey(draw.Id, 1), new WinnerTargetKey(draw.Id, 2)],
            WinnerFulfillmentStatuses.Verified,
            null,
            "Đã gọi xác minh"
        );

        var bulkResult = await f.WinnerService.BulkUpdateFulfillmentAsync(f.ContestId, bulkReq, "operator", default);

        Assert.Equal(1, bulkResult.UpdatedCount);
        Assert.Single(bulkResult.SkippedCodes);
        Assert.Equal(w2.Code, bulkResult.SkippedCodes[0]);

        var w1 = await f.Db.DrawWinners.SingleAsync(w => w.DrawId == draw.Id && w.Rank == 1);
        Assert.Equal(WinnerFulfillmentStatuses.Verified, w1.FulfillmentStatus);
    }

    private sealed class WinnerFixture : IAsyncDisposable
    {
        private int sequence;
        private readonly string path = Path.Combine(Path.GetTempPath(), $"antc-winner-{Guid.NewGuid():N}.db");
        public AppDbContext Db { get; private set; } = null!;
        public ContestAdminService DrawService => new(Db, TimeProvider.System);
        public ContestWinnerAdminService WinnerService => new(Db, DrawService, TimeProvider.System);
        public long ContestId { get; private set; }
        public long PrizeId { get; private set; }

        public AppDbContext Open() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path};Default Timeout=15").Options);

        public static async Task<WinnerFixture> Create()
        {
            var f = new WinnerFixture();
            f.Db = f.Open();
            await f.Db.Database.EnsureCreatedAsync();

            var contest = new ContestCampaign { Name = "Cuộc thi A", StartAt = DateTime.UtcNow.AddDays(-2), EndAt = DateTime.UtcNow.AddDays(-1) };
            f.Db.ContestCampaigns.Add(contest);
            await f.Db.SaveChangesAsync();
            f.ContestId = contest.Id;

            var prize = new Prize { Code = "TEST_PRIZE", Name = "Giải Đặc Biệt" };
            f.Db.Prizes.Add(prize);
            await f.Db.SaveChangesAsync();
            f.PrizeId = prize.Id;

            f.Db.ContestPrizes.Add(new ContestPrize { ContestId = contest.Id, PrizeId = prize.Id, Quantity = 50 });
            await f.Db.SaveChangesAsync();

            return f;
        }

        public Entry Person(string? phone, int score, int minutes = 0)
        {
            var e = new Entry
            {
                ContestId = ContestId,
                Code = $"WIN-{++sequence:D6}",
                TokenHash = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"),
                FullName = "Thí sinh",
                Phone = phone,
                Mode = phone is null ? EntryModes.Anon : EntryModes.Named,
                Score = score,
                Status = EntryStatuses.Submitted,
                CreatedAt = new DateTime(2026, 10, 1),
                SubmittedAt = new DateTime(2026, 10, 2).AddMinutes(minutes)
            };
            Db.Entries.Add(e);
            return e;
        }

        public SaveDrawRequest Request(int score, int count) => new(score, count, true, "Quay thưởng giải đặc biệt", ContestId, Guid.NewGuid(), PrizeId);

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            SqliteConnection.ClearAllPools();
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
