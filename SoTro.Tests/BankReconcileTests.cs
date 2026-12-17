using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.Options;
using SoTro.Application.DTOs.BankFeed;
using SoTro.Application.DTOs.Invoices;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Options;
using SoTro.Application.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;
using SoTro.Infrastructure.Data;
using SoTro.Infrastructure.Repositories;
using SoTro.Infrastructure.Services;

namespace SoTro.Tests;

/// <summary>Đối soát chuyển khoản tự động: webhook, khớp hóa đơn, xử lý tay. Chạy trên SQLite trong bộ nhớ.</summary>
public sealed class BankReconcileTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Guid _alice = Guid.NewGuid();
    private readonly Guid _bob = Guid.NewGuid();
    private readonly Guid _house = Guid.NewGuid();
    private readonly Guid _bobHouse = Guid.NewGuid();
    private readonly Guid _room101 = Guid.NewGuid();
    private readonly Guid _room102 = Guid.NewGuid();
    private readonly Guid _room103 = Guid.NewGuid();
    private readonly Guid _bobRoom = Guid.NewGuid();

    private static readonly DateTimeOffset Now = new(2026, 12, 14, 3, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly December = new(2026, 12, 1);
    private static readonly DateOnly November = new(2026, 11, 1);

    private const string Code101 = "NT1226P101K7QM";
    private const string Code102 = "NT1226P102X4HT";
    private const string Content101 = "NGUYEN VAN AN chuyen tien NT1226P101K7QM";

    private sealed record FakeUser(Guid? UserId) : ICurrentUser;

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    // SQLite không sắp xếp được DateTimeOffset nên trong test lưu dạng số.
    private sealed class TestDb(DbContextOptions<AppDbContext> options, ICurrentUser user) : AppDbContext(options, user)
    {
        protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
            builder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }

    public BankReconcileTests()
    {
        _connection.Open();
        using var db = Db(_alice);
        db.Database.EnsureCreated();
        db.Users.AddRange(MakeOwner(_alice, "a@example.com"), MakeOwner(_bob, "b@example.com"));
        db.Properties.AddRange(MakeHouse(_house, _alice, "Hoa Sen"), MakeHouse(_bobHouse, _bob, "Hoa Mai"));
        db.Rooms.AddRange(
            MakeRoom(_room101, _alice, _house, "101"), MakeRoom(_room102, _alice, _house, "102"),
            MakeRoom(_room103, _alice, _house, "103"), MakeRoom(_bobRoom, _bob, _bobHouse, "201"));
        db.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();

    // ---- Khớp hóa đơn ----

    [Fact]
    public async Task Exact_transfer_settles_the_invoice()
    {
        var invoice = AddInvoice(Code101, 3_250_000);
        var key = await Connect(_alice);

        await Send(key, 1, 3_250_000, Content101);

        var tx = Assert.Single(await Transactions(_alice));
        Assert.Equal(BankTransactionStatus.Matched, tx.Status);
        Assert.Equal(invoice, tx.Invoice!.Id);
        Assert.Equal(0, tx.Invoice.Remaining);

        var payment = Assert.Single(await PaymentsOf(invoice));
        Assert.Equal(PaymentMethod.BankTransfer, payment.Method);
        Assert.Equal(3_250_000, payment.Amount);
        Assert.Equal(new DateOnly(2026, 12, 13), payment.PaidOn);
        Assert.NotNull(payment.BankTransactionId);
    }

    [Theory]
    [InlineData("thanh toan nt1226p101k7qm thang 12")]
    [InlineData("TT NT1226 P101 K7QM")]
    [InlineData("MBVCB.123.NT1226P101K7QM.CT tu NGUYỄN VĂN AN")]
    [InlineData("nt1226p101k7qmthanhtoan")]
    public async Task Code_is_found_despite_case_spaces_and_extra_text(string content)
    {
        AddInvoice(Code101, 1_000_000);
        var key = await Connect(_alice);

        await Send(key, 1, 1_000_000, content);

        Assert.Equal(BankTransactionStatus.Matched, Assert.Single(await Transactions(_alice)).Status);
    }

    [Fact]
    public async Task Short_transfer_is_a_partial_payment_and_extra_is_an_overpayment()
    {
        var partial = AddInvoice(Code101, 3_000_000);
        var over = AddInvoice(Code102, 2_000_000, room: _room102);
        var key = await Connect(_alice);

        await Send(key, 1, 1_000_000, Content101);
        await Send(key, 2, 2_500_000, "NT1226P102X4HT");

        var invoices = (await Transactions(_alice)).ToDictionary(tx => tx.Invoice!.Id, tx => tx.Invoice!.Remaining);
        Assert.Equal(2_000_000, invoices[partial]);
        Assert.Equal(-500_000, invoices[over]);
    }

    [Fact]
    public async Task Future_transfer_date_is_clamped_to_today()
    {
        var invoice = AddInvoice(Code101, 1_000_000);
        var key = await Connect(_alice);

        await Send(key, 1, 1_000_000, Content101, date: "2027-01-20 08:00:00");

        Assert.Equal(new DateOnly(2026, 12, 14), Assert.Single(await PaymentsOf(invoice)).PaidOn);
    }

    // ---- Chưa khớp ----

    [Fact]
    public async Task Transfer_without_code_waits_and_suggests_invoices_owing_that_amount()
    {
        var match = AddInvoice(Code101, 1_500_000);
        AddInvoice(Code102, 2_000_000, room: _room102);
        var key = await Connect(_alice);

        await Send(key, 1, 1_500_000, "tien phong thang 12");

        var tx = Assert.Single(await Transactions(_alice));
        Assert.Equal(BankTransactionStatus.Pending, tx.Status);
        Assert.Equal(BankTransactionReason.NoCode, tx.Reason);
        Assert.Equal(match, Assert.Single(tx.Suggestions).Id);
        Assert.Empty(await PaymentsOf(match));
    }

    [Fact]
    public async Task Two_different_codes_are_ambiguous()
    {
        var first = AddInvoice(Code101, 1_000_000);
        var second = AddInvoice(Code102, 1_000_000, room: _room102);
        var key = await Connect(_alice);

        await Send(key, 1, 2_000_000, Code101 + " " + Code102);

        Assert.Equal(BankTransactionReason.Ambiguous, Assert.Single(await Transactions(_alice)).Reason);
        Assert.Empty(await PaymentsOf(first));
        Assert.Empty(await PaymentsOf(second));
    }

    [Fact]
    public async Task Same_code_twice_in_one_content_is_not_ambiguous()
    {
        AddInvoice(Code101, 1_000_000);
        var key = await Connect(_alice);

        await Send(key, 1, 1_000_000, Code101 + " " + Code101.ToLowerInvariant());

        Assert.Equal(BankTransactionStatus.Matched, Assert.Single(await Transactions(_alice)).Status);
    }

    [Fact]
    public async Task Unpayable_invoices_do_not_take_the_money()
    {
        var carriedTo = AddInvoice("NT1226P103AAAA", 5_000_000, room: _room103);
        var voided = AddInvoice(Code101, 1_000_000, status: InvoiceStatus.Void);
        var carried = AddInvoice(Code102, 1_000_000, room: _room102, carriedTo: carriedTo);
        var paid = AddInvoice("NT1226P103BBBB", 1_000_000, room: _room103, period: November);
        AddPayment(paid, 1_000_000);
        var key = await Connect(_alice);

        await Send(key, 1, 1_000_000, Code101);
        await Send(key, 2, 1_000_000, Code102);
        await Send(key, 3, 1_000_000, "NT1226P103BBBB");

        var all = await Transactions(_alice);
        Assert.All(all, tx => Assert.Equal(BankTransactionReason.NotPayable, tx.Reason));
        Assert.Equal(3, all.Count);
        Assert.Empty(await PaymentsOf(voided));
        Assert.Empty(await PaymentsOf(carried));
        Assert.Single(await PaymentsOf(paid));
    }

    [Fact]
    public async Task Draft_invoice_is_not_payable()
    {
        AddInvoice(Code101, 1_000_000, status: InvoiceStatus.Draft);
        var key = await Connect(_alice);

        await Send(key, 1, 1_000_000, Code101);

        Assert.Equal(BankTransactionReason.NotPayable, Assert.Single(await Transactions(_alice)).Reason);
    }

    [Fact]
    public async Task Outgoing_money_is_ignored()
    {
        var invoice = AddInvoice(Code101, 1_000_000);
        var key = await Connect(_alice);

        await Send(key, 1, 1_000_000, Code101, type: "out");

        var tx = Assert.Single(await Transactions(_alice));
        Assert.Equal(BankTransactionStatus.Ignored, tx.Status);
        Assert.Equal(BankTransactionReason.Outgoing, tx.Reason);
        Assert.Empty(await PaymentsOf(invoice));
    }

    // ---- Chống trùng và xác thực ----

    [Fact]
    public async Task Redelivered_transaction_is_recorded_once()
    {
        var invoice = AddInvoice(Code101, 3_000_000);
        var key = await Connect(_alice);

        await Send(key, 7, 1_000_000, Content101);
        await Send(key, 7, 1_000_000, Content101);
        await Send(key, 7, 1_000_000, Content101);

        Assert.Single(await Transactions(_alice));
        Assert.Single(await PaymentsOf(invoice));
    }

    [Fact]
    public async Task Wrong_missing_or_old_key_is_rejected_and_nothing_is_saved()
    {
        var invoice = AddInvoice(Code101, 1_000_000);
        var first = await Connect(_alice);

        Assert.Equal(ErrorKind.Unauthorized, (await SendFails(first with { Secret = "sai-khoa" }, 1)).Kind);
        Assert.Equal(ErrorKind.Unauthorized, (await SendFails(first, 2, header: "")).Kind);
        Assert.Equal(ErrorKind.Unauthorized, (await SendFails(first, 3, header: "Bearer " + first.Secret)).Kind);
        Assert.Equal(ErrorKind.Unauthorized,
            (await SendFails(first with { IntegrationId = Guid.NewGuid() }, 4)).Kind);

        // Tạo lại khóa thì khóa cũ hết dùng được.
        var second = await Connect(_alice);
        Assert.Equal(first.IntegrationId, second.IntegrationId);
        Assert.Equal(ErrorKind.Unauthorized, (await SendFails(first, 5)).Kind);
        await Send(second, 6, 1_000_000, Code101);

        Assert.Single(await Transactions(_alice));
        Assert.Single(await PaymentsOf(invoice));
    }

    [Fact]
    public async Task Disconnected_feed_rejects_the_old_key()
    {
        AddInvoice(Code101, 1_000_000);
        var key = await Connect(_alice);

        await Feed(_alice).DisconnectAsync(default);

        Assert.False((await Feed(_alice).GetStatusAsync(default)).Connected);
        Assert.Equal(ErrorKind.Unauthorized, (await SendFails(key, 1)).Kind);
    }

    [Fact]
    public async Task Another_owners_key_cannot_pay_my_invoice()
    {
        var invoice = AddInvoice(Code101, 1_000_000);
        var bobKey = await Connect(_bob);

        await Send(bobKey, 1, 1_000_000, Code101);

        Assert.Empty(await PaymentsOf(invoice));
        Assert.Empty(await Transactions(_alice));
        var tx = Assert.Single(await Transactions(_bob));
        Assert.Equal(BankTransactionReason.NoCode, tx.Reason);
    }

    [Fact]
    public async Task Unknown_provider_and_bad_body_are_rejected()
    {
        var key = await Connect(_alice);

        var unknown = await Assert.ThrowsAsync<AppException>(() =>
            Webhook().ReceiveAsync("khac", key.IntegrationId, "Apikey " + key.Secret, "{}", default));
        Assert.Equal(ErrorKind.NotFound, unknown.Kind);

        var bad = await Assert.ThrowsAsync<AppException>(() =>
            Webhook().ReceiveAsync("sepay", key.IntegrationId, "Apikey " + key.Secret, "không phải json", default));
        Assert.Equal(ErrorKind.Validation, bad.Kind);
    }

    // ---- Chủ trọ xử lý tay ----

    [Fact]
    public async Task Pending_transaction_can_be_assigned_by_id_or_code()
    {
        var first = AddInvoice(Code101, 1_000_000);
        var second = AddInvoice(Code102, 2_000_000, room: _room102);
        var key = await Connect(_alice);
        await Send(key, 1, 1_000_000, "khong co ma");
        await Send(key, 2, 2_000_000, "cung khong co");
        var ids = (await Transactions(_alice)).Select(tx => tx.Id).ToList();

        var byId = await Feed(_alice).AssignAsync(ids[0], new AssignTransactionRequest { InvoiceId = first }, default);
        var byCode = await Feed(_alice).AssignAsync(
            ids[1], new AssignTransactionRequest { InvoiceCode = " nt1226p102x4ht " }, default);

        Assert.Equal(BankTransactionStatus.Matched, byId.Status);
        Assert.Equal(BankTransactionStatus.Matched, byCode.Status);
        Assert.Single(await PaymentsOf(first));
        Assert.Single(await PaymentsOf(second));
    }

    [Fact]
    public async Task Assign_rejects_matched_outgoing_and_unpayable_targets()
    {
        var invoice = AddInvoice(Code101, 1_000_000);
        var voided = AddInvoice(Code102, 1_000_000, room: _room102, status: InvoiceStatus.Void);
        var key = await Connect(_alice);
        await Send(key, 1, 1_000_000, Code101);
        await Send(key, 2, 500_000, "khong ma");
        await Send(key, 3, 700_000, "tien ra", type: "out");
        var all = await Transactions(_alice);
        var matched = all.Single(tx => tx.Status == BankTransactionStatus.Matched).Id;
        var pending = all.Single(tx => tx.Status == BankTransactionStatus.Pending).Id;
        var outgoing = all.Single(tx => tx.Reason == BankTransactionReason.Outgoing).Id;

        Assert.Equal("transaction_matched", (await AssignFails(matched, invoice)).Code);
        Assert.Equal("transaction_outgoing", (await AssignFails(outgoing, invoice)).Code);
        Assert.Equal("invoice_not_payable", (await AssignFails(pending, voided)).Code);
        Assert.Equal(ErrorKind.NotFound, (await AssignFails(pending, Guid.NewGuid())).Kind);
        var empty = await Assert.ThrowsAsync<AppException>(() =>
            Feed(_alice).AssignAsync(pending, new AssignTransactionRequest(), default));
        Assert.Equal("invoice_required", empty.Code);
    }

    [Fact]
    public async Task Assign_rejects_an_invoice_that_was_carried_forward()
    {
        var next = AddInvoice("NT1226P101ZZZZ", 5_000_000);
        var old = AddInvoice(Code101, 1_000_000, period: November, carriedTo: next);
        var key = await Connect(_alice);
        await Send(key, 1, 1_000_000, "khong ma");
        var pending = Assert.Single(await Transactions(_alice)).Id;

        Assert.Equal("invoice_carried", (await AssignFails(pending, old)).Code);
    }

    [Fact]
    public async Task Ignored_transaction_can_still_be_assigned_later()
    {
        var invoice = AddInvoice(Code101, 1_000_000);
        var key = await Connect(_alice);
        await Send(key, 1, 1_000_000, "khong ma");
        var id = Assert.Single(await Transactions(_alice)).Id;

        var ignored = await Feed(_alice).IgnoreAsync(id, default);
        Assert.Equal(BankTransactionStatus.Ignored, ignored.Status);
        Assert.Equal(BankTransactionReason.Manual, ignored.Reason);
        Assert.Equal("transaction_not_pending",
            (await Assert.ThrowsAsync<AppException>(() => Feed(_alice).IgnoreAsync(id, default))).Code);

        await Feed(_alice).AssignAsync(id, new AssignTransactionRequest { InvoiceId = invoice }, default);
        Assert.Single(await PaymentsOf(invoice));
    }

    [Fact]
    public async Task Rematch_picks_up_an_invoice_issued_after_the_transfer()
    {
        var key = await Connect(_alice);
        await Send(key, 1, 1_000_000, Code101);
        var id = Assert.Single(await Transactions(_alice)).Id;
        Assert.Equal(BankTransactionReason.NoCode, (await Feed(_alice).RematchAsync(id, default)).Reason);

        var invoice = AddInvoice(Code101, 1_000_000);
        var result = await Feed(_alice).RematchAsync(id, default);

        Assert.Equal(BankTransactionStatus.Matched, result.Status);
        Assert.Single(await PaymentsOf(invoice));
        Assert.Equal("transaction_not_pending",
            (await Assert.ThrowsAsync<AppException>(() => Feed(_alice).RematchAsync(id, default))).Code);
    }

    [Fact]
    public async Task Voiding_an_automatic_payment_sends_the_transaction_back_to_pending()
    {
        var wrong = AddInvoice(Code101, 1_000_000);
        var right = AddInvoice(Code102, 1_000_000, room: _room102);
        var key = await Connect(_alice);
        await Send(key, 1, 1_000_000, Code101);
        var tx = Assert.Single(await Transactions(_alice));
        var paymentId = Assert.Single(await PaymentsOf(wrong)).Id;

        await Payments(_alice).VoidAsync(wrong, paymentId, new VoidRequest { Reason = "Nhầm phòng" }, default);

        var after = Assert.Single(await Transactions(_alice));
        Assert.Equal(BankTransactionStatus.Pending, after.Status);
        Assert.Equal(BankTransactionReason.Manual, after.Reason);
        Assert.Null(after.Invoice);

        await Feed(_alice).AssignAsync(tx.Id, new AssignTransactionRequest { InvoiceId = right }, default);
        Assert.Equal(0, (await Transactions(_alice)).Single().Invoice!.Remaining);
    }

    [Fact]
    public async Task Owners_cannot_see_or_touch_each_others_transactions()
    {
        var key = await Connect(_alice);
        var bobInvoice = AddInvoice("NT1226P201CCCC", 1_000_000, owner: _bob, property: _bobHouse, room: _bobRoom);
        await Send(key, 1, 1_000_000, "khong ma");
        var id = Assert.Single(await Transactions(_alice)).Id;

        Assert.Empty(await Transactions(_bob));
        Assert.Equal(0, (await Feed(_bob).GetStatusAsync(default)).PendingCount);
        Assert.Equal(ErrorKind.NotFound,
            (await Assert.ThrowsAsync<AppException>(() => Feed(_bob).IgnoreAsync(id, default))).Kind);
        Assert.Equal(ErrorKind.NotFound,
            (await Assert.ThrowsAsync<AppException>(() =>
                Feed(_bob).AssignAsync(id, new AssignTransactionRequest { InvoiceId = bobInvoice }, default))).Kind);
    }

    // ---- Kết nối ----

    [Fact]
    public async Task Status_reports_connection_pending_count_and_last_received()
    {
        Assert.False((await Feed(_alice).GetStatusAsync(default)).Connected);
        var key = await Connect(_alice);
        await Send(key, 1, 1_000_000, "khong ma");

        var status = await Feed(_alice).GetStatusAsync(default);

        Assert.True(status.Connected);
        Assert.Equal(key.IntegrationId, status.IntegrationId);
        Assert.Equal(1, status.PendingCount);
        Assert.Equal(Now, status.LastReceivedAt);
    }

    [Fact]
    public async Task Listing_filters_by_status_and_pages()
    {
        AddInvoice(Code101, 1_000_000);
        var key = await Connect(_alice);
        await Send(key, 1, 1_000_000, Code101);
        for (var i = 2; i <= 22; i++) await Send(key, i, 1_000, "khong ma");

        var pending = await Feed(_alice).ListAsync(BankTransactionStatus.Pending, 1, default);
        var second = await Feed(_alice).ListAsync(BankTransactionStatus.Pending, 2, default);
        var matched = await Feed(_alice).ListAsync(BankTransactionStatus.Matched, 1, default);
        var all = await Feed(_alice).ListAsync(null, 1, default);

        Assert.Equal(21, pending.Total);
        Assert.Equal(20, pending.Items.Count);
        Assert.Single(second.Items);
        Assert.Single(matched.Items);
        Assert.Equal(22, all.Total);
    }

    // ---- Đọc nội dung SePay ----

    [Fact]
    public void SePay_payload_is_parsed_with_vietnam_time()
    {
        var parsed = new SePayFeedProvider().Parse("""
            {"id": 92704, "gateway": "Vietcombank", "transactionDate": "2026-12-13 20:15:00",
             "accountNumber": "0123456789", "code": null, "content": "NT1226P101K7QM",
             "transferType": "in", "transferAmount": 3250000, "accumulated": 19077000}
            """);

        Assert.Equal("92704", parsed.ExternalId);
        Assert.Equal("0123456789", parsed.AccountNumber);
        Assert.Equal(3_250_000, parsed.Amount);
        Assert.Equal("NT1226P101K7QM", parsed.Content);
        Assert.True(parsed.IsIncoming);
        Assert.Equal(new DateTimeOffset(2026, 12, 13, 13, 15, 0, TimeSpan.Zero), parsed.TransferredAt);
    }

    [Fact]
    public void SePay_payload_tolerates_string_numbers_and_merges_the_detected_code()
    {
        var parsed = new SePayFeedProvider().Parse(
            """{"id":"abc","transferAmount":"1500000.4","content":"chuyen tien","code":"NT1226P101K7QM","transferType":"OUT"}""");

        Assert.Equal("abc", parsed.ExternalId);
        Assert.Equal(1_500_000, parsed.Amount);
        Assert.Equal("chuyen tien NT1226P101K7QM", parsed.Content);
        Assert.False(parsed.IsIncoming);
        Assert.Null(parsed.TransferredAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"id":1}""")]
    [InlineData("""{"transferAmount":5}""")]
    [InlineData("""{"id":1,"transferAmount":"nhiều"}""")]
    public void SePay_payload_missing_required_fields_is_invalid(string body)
    {
        var error = Assert.Throws<AppException>(() => new SePayFeedProvider().Parse(body));

        Assert.Equal(ErrorKind.Validation, error.Kind);
    }

    [Theory]
    [InlineData("Apikey abc", "abc")]
    [InlineData("apikey   abc  ", "abc")]
    [InlineData("Apikey ", null)]
    [InlineData("Bearer abc", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void SePay_secret_is_read_from_the_apikey_header(string? header, string? expected) =>
        Assert.Equal(expected, new SePayFeedProvider().ExtractSecret(header));

    // ---- Chuẩn hóa nội dung ----

    [Fact]
    public void Normalize_strips_accents_case_and_symbols()
    {
        Assert.Equal("DONGTHANHTOANNT1226P101K7QM", BankReconciler.Normalize("đồng thanh-toán, nt1226 p101.k7qm"));
    }

    [Fact]
    public void Candidates_only_start_at_the_code_shape()
    {
        Assert.Empty(BankReconciler.FindCodeCandidates("khong co ma nao NT12 va NT1226X101K7QM"));
        Assert.Contains(Code101, BankReconciler.FindCodeCandidates("abc " + Code101));
    }

    // ---- Hỗ trợ ----

    private AppDbContext Db(Guid? userId) => new TestDb(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).UseSnakeCaseNamingConvention().Options,
        new FakeUser(userId));

    private static readonly TokenService Tokens = new(Options.Create(new JwtOptions { Secret = new string('k', 40) }));

    // Mỗi lần gọi dùng một DbContext mới, giống mỗi request.
    private IBankFeedService Feed(Guid userId)
    {
        var db = Db(userId);
        return new BankFeedService(
            new BankFeedRepository(db), new InvoiceRepository(db), Reconciler(db), [new SePayFeedProvider()],
            new FakeUser(userId), Tokens, db, new Clock());
    }

    // Webhook không đăng nhập: DbContext không có người dùng, chỉ biết chủ trọ sau khi xác thực khóa.
    private BankWebhookService Webhook()
    {
        var db = Db(null);
        return new BankWebhookService(
            [new SePayFeedProvider()], new BankFeedRepository(db), Reconciler(db), db, Tokens, db, new Clock());
    }

    private static BankReconciler Reconciler(AppDbContext db) => new(new InvoiceRepository(db), new Clock());

    private PaymentService Payments(Guid userId)
    {
        var db = Db(userId);
        var invoices = new InvoiceService(
            new InvoiceRepository(db),
            new ReadingService(
                new MeterReadingRepository(db), new RoomRepository(db), new PropertyRepository(db),
                new PricingRepository(db), new ServiceFeeRepository(db), new InvoiceRepository(db), db, new Clock()),
            new PropertyRepository(db), new BankAccountRepository(db), new PricingRepository(db), db, new Clock());
        return new PaymentService(
            new InvoiceRepository(db), new PropertyRepository(db), invoices, new BankFeedRepository(db), db, new Clock());
    }

    private async Task<BankFeedConnectionDto> Connect(Guid owner) =>
        await Feed(owner).ConnectAsync(BankFeedProvider.SePay, default);

    private Task Send(
        BankFeedConnectionDto key, long id, long amount, string content, string type = "in",
        string date = "2026-12-13 20:15:00") =>
        Webhook().ReceiveAsync("sepay", key.IntegrationId, "Apikey " + key.Secret, Body(id, amount, content, type, date), default);

    private Task<AppException> SendFails(BankFeedConnectionDto key, long id, string? header = null) =>
        Assert.ThrowsAsync<AppException>(() => Webhook().ReceiveAsync(
            "sepay", key.IntegrationId, header ?? "Apikey " + key.Secret, Body(id, 1_000_000, Code101, "in", "2026-12-13 20:15:00"),
            default));

    private Task<AppException> AssignFails(Guid transaction, Guid invoice) =>
        Assert.ThrowsAsync<AppException>(() =>
            Feed(_alice).AssignAsync(transaction, new AssignTransactionRequest { InvoiceId = invoice }, default));

    private static string Body(long id, long amount, string content, string type, string date) =>
        JsonSerializer.Serialize(new
        {
            id,
            gateway = "Vietcombank",
            transactionDate = date,
            accountNumber = "0123456789",
            content,
            transferType = type,
            transferAmount = amount,
        });

    private async Task<List<BankTransactionDto>> Transactions(Guid owner) =>
        [.. (await Feed(owner).ListAsync(null, 1, default)).Items.OrderBy(tx => tx.TransferredAt)];

    private async Task<List<Payment>> PaymentsOf(Guid invoice)
    {
        await using var db = Db(_alice);
        return await db.Payments.IgnoreQueryFilters().Where(payment => payment.InvoiceId == invoice)
            .OrderBy(payment => payment.CreatedAt).ToListAsync();
    }

    // Thêm một hóa đơn đã phát hành thẳng vào database.
    private Guid AddInvoice(
        string code, long total, Guid? room = null, InvoiceStatus status = InvoiceStatus.Issued,
        DateOnly? period = null, Guid? carriedTo = null, Guid? owner = null, Guid? property = null)
    {
        var id = Guid.NewGuid();
        using var db = Db(owner ?? _alice);
        db.Invoices.Add(new Invoice
        {
            Id = id, OwnerId = owner ?? _alice, PropertyId = property ?? _house, RoomId = room ?? _room101,
            Period = period ?? December, Status = status, RoomCode = "101", TenantName = "Anh Tuấn", Total = total,
            Code = code, CarriedToInvoiceId = carriedTo,
        });
        db.SaveChanges();
        return id;
    }

    private void AddPayment(Guid invoice, long amount)
    {
        using var db = Db(_alice);
        db.Payments.Add(new Payment
        {
            Id = Guid.NewGuid(), OwnerId = _alice, InvoiceId = invoice, Amount = amount,
            Method = PaymentMethod.Cash, PaidOn = December,
        });
        db.SaveChanges();
    }

    private static User MakeOwner(Guid id, string email) => new()
    {
        Id = id, Email = email, PasswordHash = "x", SecurityStamp = "x", FullName = "Chủ trọ",
    };

    private static Property MakeHouse(Guid id, Guid owner, string name) => new()
    {
        Id = id, OwnerId = owner, Name = name, Province = "Hà Nội", Ward = "x", AddressLine = "12",
    };

    private static Room MakeRoom(Guid id, Guid owner, Guid property, string code) => new()
    {
        Id = id, OwnerId = owner, PropertyId = property, Code = code, Floor = 1,
    };
}
