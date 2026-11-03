using OutsourceCrm.Api.Features.Invoicing;
using OutsourceCrm.Api.Infrastructure;

namespace OutsourceCrm.UnitTests.Invoicing;

public sealed class InvoiceTests
{
    private static readonly BillingMonth April = new(2026, 4);
    private static readonly Guid Maya = Guid.CreateVersion7();
    private static readonly Guid Jonah = Guid.CreateVersion7();

    private static Invoice Draft(decimal taxPercent = 10m) => Invoice.Draft(Guid.CreateVersion7(), Guid.CreateVersion7(), April, taxPercent);

    [Fact]
    public void Seat_lines_bill_each_deployment_for_its_share_of_the_month()
    {
        var lines = InvoiceLines.Build(April,
        [
            new SeatInput(Maya, "Maya Lindqvist", "Support Agent", new DateOnly(2026, 1, 5), null, [new RatePeriod(new DateOnly(2026, 1, 1), null, 3000m)]),
            new SeatInput(Jonah, "Jonah Reyes", "Support Agent", new DateOnly(2026, 4, 16), null, [new RatePeriod(new DateOnly(2026, 1, 1), null, 3000m)]),
        ], []);

        lines.Select(l => (l.Kind, l.Amount, l.DeploymentId)).ShouldBe([(InvoiceLineKind.Seat, 3000m, (Guid?)Maya), (InvoiceLineKind.Seat, 1500m, Jonah)]);
        lines[1].Description.ShouldBe("Jonah Reyes, Support Agent: 16 Apr to 30 Apr (15 of 30 days)");
    }

    [Fact]
    public void Hours_are_billed_per_person_and_rate_and_earlier_months_are_labelled()
    {
        var lines = InvoiceLines.Build(April, [],
        [
            new HoursInput(Maya, "Maya Lindqvist", "QA Analyst", new DateOnly(2026, 4, 6), 8m, 18.50m),
            new HoursInput(Maya, "Maya Lindqvist", "QA Analyst", new DateOnly(2026, 4, 7), 7.5m, 18.50m),
            new HoursInput(Maya, "Maya Lindqvist", "QA Analyst", new DateOnly(2026, 3, 31), 8m, 18.50m),
        ]);

        lines.Select(l => (l.Description, l.Quantity, l.UnitPrice, l.Amount)).ShouldBe(
        [
            ("Maya Lindqvist, QA Analyst: hours approved late from March 2026", 8m, 18.50m, 148m),
            ("Maya Lindqvist, QA Analyst: hours in April 2026", 15.5m, 18.50m, 286.75m),
        ]);
    }

    [Fact]
    public void Totals_add_the_lines_and_apply_the_tax_rate()
    {
        var invoice = Draft(taxPercent: 12m);

        invoice.ReplaceGeneratedLines([new InvoiceLineDraft(InvoiceLineKind.Seat, "Seat", 1, 1234.55m, 1234.55m, null, null)], warnings: []);

        (invoice.Subtotal, invoice.Tax, invoice.Total).ShouldBe((1234.55m, 148.15m, 1382.70m));
    }

    [Fact]
    public void Manual_lines_survive_a_rebuild()
    {
        var invoice = Draft();
        invoice.AddManualLine("Equipment shipping", 1m, 85m);

        invoice.ReplaceGeneratedLines([new InvoiceLineDraft(InvoiceLineKind.Seat, "Seat", 1, 3000m, 3000m, null, null)], warnings: []);
        invoice.ReplaceGeneratedLines([new InvoiceLineDraft(InvoiceLineKind.Seat, "Seat", 1, 2900m, 2900m, null, null)], warnings: []);

        invoice.Lines.Select(l => (l.Kind, l.Amount)).ShouldBe([(InvoiceLineKind.Manual, 85m), (InvoiceLineKind.Seat, 2900m)], ignoreOrder: true);
    }

    [Theory]
    [InlineData(-1, 85, "quantity")]
    [InlineData(0, 85, "quantity")]
    [InlineData(0.335, 100, "quantity")]
    [InlineData(1, -85, "unitPrice")]
    [InlineData(1, 85.001, "unitPrice")]
    [InlineData(999_999, 9_999_999_999_999_999, "unitPrice")]
    public void A_manual_line_is_a_positive_quantity_at_a_price_that_fits(decimal quantity, decimal unitPrice, string field)
    {
        var invoice = Draft();

        Should.Throw<FieldValidationException>(() => invoice.AddManualLine("Equipment shipping", quantity, unitPrice))
            .Field.ShouldBe(field);
    }

    [Fact]
    public void A_manual_line_multiplies_out_to_its_amount()
    {
        var invoice = Draft();

        var line = invoice.AddManualLine("Overtime", 2.5m, 33.33m);

        (line.Quantity, line.UnitPrice, line.Amount).ShouldBe((2.5m, 33.33m, 83.33m));
    }

    [Fact]
    public void Removing_a_line_the_invoice_does_not_have_is_not_found()
    {
        var invoice = Draft();

        invoice.RemoveManualLine(Guid.CreateVersion7()).ShouldBeFalse();
    }

    [Fact]
    public void Issuing_numbers_the_invoice_sets_the_due_date_and_freezes_it()
    {
        var invoice = Draft();
        invoice.AddManualLine("Setup", 1m, 500m);

        invoice.Issue("INV-2026-0007", new DateOnly(2026, 5, 2), paymentTermsDays: 30);

        (invoice.Status, invoice.Number, invoice.DueOn).ShouldBe((InvoiceStatus.Issued, "INV-2026-0007", new DateOnly(2026, 6, 1)));
        Should.Throw<DomainException>(() => invoice.AddManualLine("Late extra", 1m, 10m));
        Should.Throw<DomainException>(() => invoice.ReplaceGeneratedLines([], []));
    }

    [Fact]
    public void An_invoice_that_totals_nothing_is_not_issued()
    {
        Should.Throw<DomainException>(() => Draft().Issue("INV-2026-0001", new DateOnly(2026, 5, 2), 30));
    }

    [Fact]
    public void Paid_needs_a_payment_date_on_or_after_issue_and_void_only_comes_from_issued()
    {
        var invoice = Draft();
        invoice.AddManualLine("Setup", 1m, 500m);
        Should.Throw<DomainException>(invoice.Void);
        invoice.Issue("INV-2026-0001", new DateOnly(2026, 5, 2), 30);

        Should.Throw<FieldValidationException>(() => invoice.MarkPaid(new DateOnly(2026, 5, 1), new DateOnly(2026, 6, 1))).Field.ShouldBe("paidOn");
        Should.Throw<FieldValidationException>(() => invoice.MarkPaid(new DateOnly(2026, 6, 2), new DateOnly(2026, 6, 1))).Field.ShouldBe("paidOn");
        invoice.MarkPaid(new DateOnly(2026, 5, 20), new DateOnly(2026, 6, 1));

        invoice.Status.ShouldBe(InvoiceStatus.Paid);
        Should.Throw<DomainException>(invoice.Void);
    }

    [Fact]
    public void An_issued_invoice_is_overdue_after_its_due_date()
    {
        var invoice = Draft();
        invoice.AddManualLine("Setup", 1m, 500m);
        invoice.Issue("INV-2026-0001", new DateOnly(2026, 5, 2), 30);

        (invoice.IsOverdueOn(new DateOnly(2026, 6, 1)), invoice.IsOverdueOn(new DateOnly(2026, 6, 2))).ShouldBe((false, true));
    }

    [Fact]
    public void A_rebuild_applies_the_current_tax_rate()
    {
        var invoice = Draft(taxPercent: 10m);
        invoice.ReplaceGeneratedLines([new InvoiceLineDraft(InvoiceLineKind.Seat, "Seat", 1, 1000m, 1000m, null, null)], warnings: []);

        invoice.ReplaceGeneratedLines([new InvoiceLineDraft(InvoiceLineKind.Seat, "Seat", 1, 1000m, 1000m, null, null)], warnings: [], taxRatePercent: 12m);

        (invoice.TaxRatePercent, invoice.Tax).ShouldBe((12m, 120m));
    }
}
