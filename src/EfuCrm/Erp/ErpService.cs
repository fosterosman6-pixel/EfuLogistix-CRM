using EfuCrm.Crm;
using EfuCrm.Data;
using Microsoft.EntityFrameworkCore;

namespace EfuCrm.Erp;

/// <summary>Money steps shared by Finance and Projects, so they always behave the same way.</summary>
public static class ErpService
{
    /// <summary>Creates an invoice with the next free number (INV-0001…). Retries if two people save at once.</summary>
    public static async Task<Invoice> CreateInvoiceAsync(ApplicationDbContext db, Invoice draft)
    {
        for (var attempt = 0; ; attempt++)
        {
            var numbers = await db.Invoices.Select(i => i.Number).ToListAsync();
            var next = numbers.Select(n => int.TryParse(n.Replace("INV-", ""), out var x) ? x : 0).DefaultIfEmpty(0).Max() + 1;
            draft.Number = $"INV-{next:0000}";
            if (draft.IssuedOn == default) draft.IssuedOn = MalawiTime.TodayDate;
            db.Invoices.Add(draft);
            try
            {
                await db.SaveChangesAsync();
                return draft;
            }
            catch (DbUpdateException) when (attempt < 3)
            {
                db.Entry(draft).State = EntityState.Detached;
                draft.Id = 0;
            }
        }
    }

    /// <summary>Marks an invoice paid and records its income once (the database refuses a second income line).</summary>
    public static async Task<bool> RecordPaymentAsync(ApplicationDbContext db, int invoiceId, DateOnly paidOn, string byName)
    {
        var inv = await db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (inv is null || inv.Status is InvoiceStatus.Paid or InvoiceStatus.Cancelled) return false;
        inv.Status = InvoiceStatus.Paid;
        inv.PaidOn = paidOn;
        db.MoneyEntries.Add(new MoneyEntry
        {
            Day = paidOn, Kind = MoneyKind.Income, Product = inv.Product, Category = "Client invoices",
            Description = $"{inv.Number} · {inv.ClientName}", Amount = inv.Amount, InvoiceId = inv.Id, AddedBy = byName
        });
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            return false; // someone recorded this payment at the same moment
        }
    }

    /// <summary>
    /// Puts a project's hours that are not invoiced yet on a new draft invoice (hours × the project's rate),
    /// and marks those hours as invoiced. Returns null when there is nothing to invoice.
    /// </summary>
    public static Task<Invoice?> InvoiceHoursAsync(ApplicationDbContext db, int projectId) =>
        // The database connection retries on short outages, so the transaction runs inside its retry strategy.
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync();
            var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == projectId);
            if (project is null) return null;
            var hours = await db.TimeEntries.Where(t => t.ProjectId == projectId && t.InvoiceId == null).ToListAsync();
            var total = hours.Sum(h => h.Hours);
            if (total <= 0 || project.HourlyRate <= 0) return null;
            var invoice = await CreateInvoiceAsync(db, new Invoice
            {
                ClientName = project.ClientName, ContactId = project.ContactId, ProjectId = project.Id,
                For = $"{project.Name} · {total:0.#} h", Product = Product.TechBranch, Amount = Math.Round(total * project.HourlyRate, 0),
                DueOn = MalawiTime.TodayDate.AddDays(14)
            });
            foreach (var h in hours) h.InvoiceId = invoice.Id;
            project.Billed += invoice.Amount;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return (Invoice?)invoice;
        });
}
