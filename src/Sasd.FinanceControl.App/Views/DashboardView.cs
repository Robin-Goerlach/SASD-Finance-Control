using Sasd.FinanceControl.App.Presentation;

namespace Sasd.FinanceControl.App.Views;

/// <summary>
/// Displays the Milestone 10 dashboard and the current financial-control
/// architecture without inventing figures before the dedicated report is
/// opened.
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

        layout.Controls.Add(CreateHeading("Milestone 10 – Berichte & Monatskontrolle"));
        layout.Controls.Add(CreateParagraph(
            "Finance Control kann die in den vorherigen Milestones erfassten Daten jetzt zu einer monatlichen Kontrollsicht zusammenführen. " +
            "Berichte bleiben reine Read Models: Sie verändern weder Bankbewegungen noch Rechnungen, Verträge oder Allokationen."));

        layout.Controls.Add(CreateGroup(
            "Monatskontrolle",
            "Für einen ausgewählten Kalendermonat werden Bankbewegungen, ungeklärte Zahlungen, offene und überfällige Rechnungen, " +
            "noch nicht allokierte Rechnungskosten sowie Vertragsfristen gemeinsam geprüft."));

        layout.Controls.Add(CreateGroup(
            "Fixkosten und Fristen",
            "Wiederkehrende aktive Vertragszahlungen werden auf einen monatlichen und jährlichen Vergleichswert normalisiert. " +
            "Kündigungsfristen stammen ausschließlich aus den gepflegten Vertragsdaten."));

        layout.Controls.Add(CreateGroup(
            "Kostenanalysen mit klarer Datenbasis",
            "Lieferanten- und Kategorieauswertungen verwenden tatsächliche Bankabflüsse. Projekt- und Kostenstellenanalysen verwenden " +
            "zugeordnete Netto-Rechnungspositionen. Diese unterschiedlichen Basen werden in der Oberfläche ausdrücklich gekennzeichnet."));

        layout.Controls.Add(CreateGroup(
            "Währungsdisziplin",
            "EUR, USD und andere Währungen werden separat ausgewiesen. Ohne belastbare Wechselkursquelle erzeugt Finance Control keine " +
            "scheinpräzise Gesamtsumme über mehrere Währungen."));

        layout.Controls.Add(CreateGroup(
            "Fachlicher Leitgrundsatz",
            "Der Kontoauszug bleibt der Single Point of Truth für tatsächlich geflossene Zahlungen. Berichte verdichten und erklären Daten, " +
            "schreiben aber keine Finanzquelle um."));

        layout.Controls.Add(CreateGroup(
            "Nächste Ausbaustufen",
            "Nach dem Kern-MVP können Einstellungen, Asset-Management, erweiterte Importe sowie Audit-/Compliance-Funktionen schrittweise ergänzt werden."));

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
