using Finnanzze.Api.Data;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Demo;

/// <summary>Fills an empty database with invented data, to try the app without connecting a bank.</summary>
public static class DemoSeeder
{
    private const int Months = 6;

    // The invented descriptions are in Portuguese, so the categories are too
    private const string Culture = "pt-BR";

    // Icons identify the default categories in any language
    private static readonly MonthlyItem[] MonthlyItems =
    [
        new(1, -18.50m, "Padaria", "utensils", IsCard: true),
        new(5, 2400.00m, "Salário", "briefcase", IsCard: false),
        new(6, -650.00m, "Aluguel", "house", IsCard: false),
        new(8, -89.90m, "Internet", "plug", IsCard: false),
        new(10, -21.90m, "Streaming de música", "repeat", IsCard: true),
        new(12, -184.35m, "Supermercado Central", "shopping-cart", IsCard: true),
        new(14, -48.90m, "Entrega de comida", "utensils", IsCard: true),
        new(17, 35.00m, "Pix recebido de amigo", "arrow-down-left", IsCard: false),
        new(18, -23.40m, "Corrida de aplicativo", "car", IsCard: true),
        new(21, -67.35m, "PAG*LOJA 1042", null, IsCard: false),
        new(24, -142.80m, "Supermercado Central", "shopping-cart", IsCard: true),
        new(27, -59.00m, "Cinema", "gamepad-2", IsCard: true),
    ];

    /// <returns>False, without changing anything, when the database already has any data.</returns>
    public static async Task<bool> SeedAsync(
        FinnanzzeDbContext db, DateOnly today, CancellationToken cancellationToken)
    {
        if (await HasAnyDataAsync(db, cancellationToken))
        {
            return false;
        }

        var userId = Guid.CreateVersion7();
        var categories = DefaultCategories.CreateFor(userId, Culture);
        var bankA = Account.Create(userId, "Banco A", AccountType.Checking, "BRL", 820.00m).Value;
        var bankB = Account.Create(userId, "Banco B", AccountType.Checking, "BRL", 150.00m).Value;
        var card = Account.Create(userId, "Cartão Banco B", AccountType.CreditCard, "BRL", 0m).Value;

        db.AddRange(categories);
        db.AddRange(bankA, bankB, card);

        var currentMonth = new DateOnly(today.Year, today.Month, 1);

        for (var monthsAgo = Months - 1; monthsAgo >= 0; monthsAgo--)
        {
            var month = currentMonth.AddMonths(-monthsAgo);

            foreach (var item in MonthlyItems)
            {
                var transaction = Transaction.Create(
                    userId,
                    item.IsCard ? card.Id : bankA.Id,
                    Vary(item.Amount, monthsAgo),
                    month.AddDays(item.Day - 1),
                    item.Description).Value;

                transaction.Categorize(categories.FirstOrDefault(category => category.Icon == item.Icon)?.Id);
                AddIfNotInTheFuture(transaction);
            }

            var transferDate = month;
            var outgoing = Transaction.Create(userId, bankA.Id, -300.00m, transferDate, "Pix enviado para Banco B").Value;
            var incoming = Transaction.Create(userId, bankB.Id, 300.00m, transferDate, "Pix recebido de Banco A").Value;
            db.AddRange(outgoing, incoming, Transfer.Create(outgoing, incoming).Value);
        }

        await db.SaveChangesAsync(cancellationToken);
        return true;

        void AddIfNotInTheFuture(Transaction transaction)
        {
            if (transaction.Date <= today)
            {
                db.Add(transaction);
            }
        }
    }

    // Small purchases change a little every month, while salary and rent stay the same
    private static decimal Vary(decimal amount, int monthsAgo) =>
        amount is < 0 and > -200 ? amount - (monthsAgo * 1.37m) : amount;

    // Soft-deleted rows count as well: they prove that the database belongs to someone
    private static async Task<bool> HasAnyDataAsync(FinnanzzeDbContext db, CancellationToken cancellationToken) =>
        await db.Accounts.IgnoreQueryFilters().AnyAsync(cancellationToken)
        || await db.Categories.IgnoreQueryFilters().AnyAsync(cancellationToken);

    private sealed record MonthlyItem(int Day, decimal Amount, string Description, string? Icon, bool IsCard);
}
