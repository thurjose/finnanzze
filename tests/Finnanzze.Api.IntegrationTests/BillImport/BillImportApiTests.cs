using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Data.Configurations;
using Finnanzze.Api.Features.BillImport;
using Finnanzze.Api.IntegrationTests.Features;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.BillImport;
using Finnanzze.Domain.CreditCards;
using Finnanzze.Domain.Installments;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.BillImport;

public sealed class BillImportApiTests(ApiFactory factory) : IntegrationTest(factory)
{
    private static readonly BillPdf December = new BillPdf()
        .Row("PADARIA CENTRAL", "18,50", "13", "DEZ")
        .Row("LOJA ONLINE ( 02/03 )", "100,00", "07", "DEZ")
        .Row("MERCADO NOVO", "45,90", "05", "DEZ")
        .Row("ESTORNO LOJA", "-10,00");

    private static string Url(Guid accountId) => $"/api/credit-cards/{accountId}/bill-import";

    private async Task<(Account Card, Transaction Manual, Transaction Installment)> SeedCardAsync()
    {
        var account = Account.Create(UserId, "Cartão", AccountType.CreditCard, "BRL", 0m).Value;
        var card = CreditCard.Create(UserId, account.Id, 5000m, closingDay: 1, dueDay: 10).Value;
        var manual = Transaction.Create(UserId, account.Id, -18.50m, new DateOnly(2026, 12, 12), "Padaria").Value;
        var plan = InstallmentPurchase.Create(UserId, account.Id, null, 300m, 3, new DateOnly(2026, 11, 7), "Loja online").Value;
        await SaveAsync([account, card, manual, plan.Purchase, .. plan.Installments]);
        return (account, manual, plan.Installments[1]);
    }

    private async Task<HttpResponseMessage> PreviewAsync(Guid accountId, byte[] pdf, string? password = null)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(pdf);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "file", "fatura.pdf");
        if (password is not null)
        {
            form.Add(new StringContent(password), "password");
        }

        return await Client.PostAsync(new Uri($"{Url(accountId)}/preview", UriKind.Relative), form, CancellationToken);
    }

    [Fact]
    public async Task The_preview_says_what_each_line_becomes_and_saves_nothing()
    {
        var (card, manual, installment) = await SeedCardAsync();

        using var response = await PreviewAsync(card.Id, December.Build());

        var preview = await response.ReadAsync<BillPreviewResponse>(HttpStatusCode.OK);
        preview.DueDate.Should().Be(new DateOnly(2027, 1, 10));
        preview.Total.Should().Be(154.40m);
        preview.Lines.Select(line => (line.Line.Description, line.Status, line.MatchedTransactionId)).Should().Equal(
            ("PADARIA CENTRAL", BillLineStatus.Manual, manual.Id),
            ("LOJA ONLINE", BillLineStatus.Installment, installment.Id),
            ("MERCADO NOVO", BillLineStatus.New, null),
            ("ESTORNO LOJA", BillLineStatus.New, null));
        preview.Lines[1].Line.Should().BeEquivalentTo(new { Amount = -100m, InstallmentNumber = 2, InstallmentCount = 3 });
        preview.Lines[3].Line.Should().BeEquivalentTo(new { Amount = 10m, Date = new DateOnly(2026, 12, 5) });
        (await WithDbAsync(db => db.Transactions.CountAsync(item => item.ExternalId != null, CancellationToken))).Should().Be(0);
    }

    [Fact]
    public async Task Confirming_merges_confirms_and_creates_and_importing_again_changes_nothing()
    {
        var (card, manual, installment) = await SeedCardAsync();
        using var previewResponse = await PreviewAsync(card.Id, December.Build());
        var preview = await previewResponse.ReadAsync<BillPreviewResponse>(HttpStatusCode.OK);
        var request = new ConfirmBillImportRequest([.. preview.Lines.Select(line => line.Line)]);

        using var confirm = await Client.PostAsJsonAsync(Url(card.Id), request, CancellationToken);

        (await confirm.ReadAsync<BillImportResultResponse>(HttpStatusCode.OK))
            .Should().Be(new BillImportResultResponse(Created: 2, Merged: 1, Confirmed: 1, Skipped: 0));
        var saved = await WithDbAsync(db => db.Transactions
            .IgnoreQueryFilters([EntityConfiguration<Transaction>.SoftDeleteFilter])
            .Where(item => item.AccountId == card.Id)
            .ToListAsync(CancellationToken));
        saved.Single(item => item.Id == manual.Id).DeletedAt.Should().NotBeNull("the bill line took its place");
        saved.Single(item => item.Id == installment.Id).ExternalId.Should().StartWith(BillLineKeys.Prefix);
        saved.Where(item => item.ExternalId is not null && item.DeletedAt is null && item.InstallmentPurchaseId is null)
            .Select(item => (item.Description, item.Amount)).Should().BeEquivalentTo(
                [("PADARIA CENTRAL", -18.50m), ("MERCADO NOVO", -45.90m), ("ESTORNO LOJA", 10m)]);
        // The installment was saved straight in the test, without the bills the app gives it; the new lines get theirs
        saved.Where(item => item.ExternalId is not null && item.DeletedAt is null && item.InstallmentPurchaseId is null)
            .Should().OnlyContain(item => item.BillId != null);

        using var again = await Client.PostAsJsonAsync(Url(card.Id), request, CancellationToken);

        (await again.ReadAsync<BillImportResultResponse>(HttpStatusCode.OK))
            .Should().Be(new BillImportResultResponse(Created: 0, Merged: 0, Confirmed: 0, Skipped: 4));
    }

    [Fact]
    public async Task An_installment_not_typed_comes_in_as_the_purchase_of_the_month()
    {
        var account = Account.Create(UserId, "Cartão", AccountType.CreditCard, "BRL", 0m).Value;
        await SaveAsync(account, CreditCard.Create(UserId, account.Id, 5000m, closingDay: 1, dueDay: 10).Value);
        var request = new ConfirmBillImportRequest([new BillImportLine(new DateOnly(2026, 12, 7), "LOJA ONLINE", -100m, 2, 10)]);

        using var confirm = await Client.PostAsJsonAsync(Url(account.Id), request, CancellationToken);

        (await confirm.ReadAsync<BillImportResultResponse>(HttpStatusCode.OK)).Created.Should().Be(1);
        (await WithDbAsync(db => db.Transactions.SingleAsync(CancellationToken))).Description.Should().Be("LOJA ONLINE (2/10)");
    }

    [Fact]
    public async Task The_card_of_another_user_and_an_account_that_is_not_a_card_are_not_found()
    {
        var otherUser = await CreateOtherUserAsync();
        var otherAccount = Account.Create(otherUser, "Cartão", AccountType.CreditCard, "BRL", 0m).Value;
        var checking = Account.Create(UserId, "Conta", AccountType.Checking, "BRL", 0m).Value;
        await SaveAsync(otherAccount, CreditCard.Create(otherUser, otherAccount.Id, 5000m, 1, 10).Value, checking);

        using var other = await PreviewAsync(otherAccount.Id, December.Build());
        using var notCard = await Client.PostAsJsonAsync(Url(checking.Id), new ConfirmBillImportRequest([]), CancellationToken);

        await other.ShouldFailAsync(HttpStatusCode.NotFound, "credit_card.not_found");
        await notCard.ShouldFailAsync(HttpStatusCode.NotFound, "credit_card.not_found");
    }

    [Fact]
    public async Task A_file_that_cannot_be_read_says_why()
    {
        var (card, _, _) = await SeedCardAsync();

        using var notPdf = await PreviewAsync(card.Id, "not a pdf at all"u8.ToArray());
        using var picture = await PreviewAsync(card.Id, BillPdf.WithoutText());
        using var otherLayout = await PreviewAsync(card.Id, OtherDocument());

        await notPdf.ShouldFailAsync(HttpStatusCode.BadRequest, "bill_import.invalid_file");
        await picture.ShouldFailAsync(HttpStatusCode.BadRequest, "bill_import.no_text");
        await otherLayout.ShouldFailAsync(HttpStatusCode.BadRequest, "bill_import.unknown_layout");
    }

    [Fact]
    public async Task A_line_sent_back_wrong_is_refused()
    {
        var (card, _, _) = await SeedCardAsync();
        var request = new ConfirmBillImportRequest([new BillImportLine(new DateOnly(2026, 12, 7), "LOJA", -10.001m, 3, 2)]);

        using var confirm = await Client.PostAsJsonAsync(Url(card.Id), request, CancellationToken);

        await confirm.ShouldRejectFieldAsync("lines[0]", "bill_import.invalid_lines");
    }

    [Fact]
    public async Task Neither_the_password_nor_the_lines_reach_the_logs()
    {
        var (card, _, _) = await SeedCardAsync();

        using var response = await PreviewAsync(card.Id, December.Build(), password: "SENHA-SECRETA-123");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        Factory.Logs.AllText.Should().NotContain("SENHA-SECRETA-123").And.NotContain("PADARIA").And.NotContain("18,50");
    }

    private static byte[] OtherDocument()
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        builder.AddPage(PageSize.Letter).AddText("Extrato de conta corrente", 10, new PdfPoint(40, 700), font);
        return builder.Build();
    }
}
