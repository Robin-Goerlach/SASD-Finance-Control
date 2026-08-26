using Sasd.FinanceControl.App.Presentation;

namespace Sasd.FinanceControl.App.Views;

/// <summary>
/// Displays a truthful Milestone 5 dashboard without inventing higher-level
/// accounting figures that are not yet available in the domain model.
/// </summary>
public sealed class DashboardView : UserControl
{
    /// <summary>Initializes the dashboard.</summary>
    public DashboardView(PageDescriptor page, ShellStatus? status)
    {
        ArgumentNullException.ThrowIfNull(page);
        AutoScroll = true;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 0,
            Padding = new Padding(0),
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        layout.Controls.Add(CreateHeading("Milestone 5 – Zahlungszuordnung bereit"));
        layout.Controls.Add(CreateParagraph(
            "Importierte Bankbewegungen können jetzt fachlich erklärt werden, ohne die Bankquelle zu verändern. " +
            "Lieferant, Finanzkategorie, Klärungsstatus und interne Notiz liegen in einer eigenen, veränderbaren " +
            "Zuordnungsschicht. Neue Banktransaktionen erscheinen automatisch in der Liste der ungeklärten Zahlungen."));

        layout.Controls.Add(CreateGroup(
            "Fachlicher Leitgrundsatz",
            "Der Kontoauszug bleibt der Single Point of Truth für tatsächlich geflossene Zahlungen. " +
            "Milestone 5 ergänzt ausschließlich eine Interpretationsebene; Betrag, Buchungsdatum, Zahlungspartner, " +
            "Verwendungszweck und sonstige Bankquelldaten bleiben unveränderlich."));

        layout.Controls.Add(CreateGroup(
            "Klärungsworkflow",
            "Eine Zahlung kann ungeklärt, geklärt oder bewusst als nicht relevant markiert werden. " +
            "Geklärte Zahlungen benötigen mindestens einen Lieferanten oder eine Finanzkategorie. " +
            "Deaktivierte Stammdaten bleiben bei historischen Zuordnungen erhalten, können aber nicht neu ausgewählt werden."));

        layout.Controls.Add(CreateGroup(
            "Saubere Trennung",
            "Finanzkategorien bleiben weiterhin weder Projekte noch Kostenstellen. Die spätere Zuordnung einzelner " +
            "Rechnungspositionen zu Projekten oder Kostenstellen bleibt damit als eigenständiges Kostenallokationsmodell möglich."));

        layout.Controls.Add(CreateGroup(
            "Noch bewusst zurückgestellt",
            "Verträge, Bestellungen und Rechnungen besitzen noch keine eigenen Fachaggregate. Deshalb erzeugt Milestone 5 " +
            "keine Schein-IDs oder schwach referenzierten Platzhalter. Konkrete Zahlungsbezüge auf diese Objekte werden " +
            "ergänzt, sobald die jeweiligen Module existieren."));

        if (status is not null)
        {
            layout.Controls.Add(CreateGroup(
                "Lokale Laufzeitumgebung",
                $"Environment: {status.EnvironmentName}{Environment.NewLine}" +
                $"Daten: {status.DataDirectory}{Environment.NewLine}" +
                $"Logs: {status.LogDirectory}"));
        }

        Controls.Add(layout);
    }

    private Label CreateHeading(string text)
        => new()
        {
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            Text = text,
            Margin = new Padding(0, 0, 0, 8),
        };

    private static Label CreateParagraph(string text)
        => new()
        {
            AutoSize = true,
            MaximumSize = new Size(850, 0),
            Text = text,
            Margin = new Padding(0, 0, 0, 18),
        };

    private static GroupBox CreateGroup(string title, string text)
    {
        var label = new Label
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            MaximumSize = new Size(800, 0),
            Text = text,
            Padding = new Padding(8),
        };

        var group = new GroupBox
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            Text = title,
            Padding = new Padding(8),
            Margin = new Padding(0, 0, 0, 14),
        };
        group.Controls.Add(label);
        return group;
    }
}
