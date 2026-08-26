using Sasd.FinanceControl.App.Presentation;

namespace Sasd.FinanceControl.App.Views;

/// <summary>
/// Displays a truthful Milestone 4 dashboard backed by immutable imported
/// bank data without inventing higher-level accounting figures.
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

        layout.Controls.Add(CreateHeading("Milestone 4 – Banking-Grundlage bereit"));
        layout.Controls.Add(CreateParagraph(
            "Zusätzlich zu Stammdaten und Dokumentenarchiv kann die Anwendung jetzt CSV-Kontoauszüge vorab prüfen, " +
            "unveränderlich importieren und einzelne Banktransaktionen durchsuchen. Originaldateien und Importdaten " +
            "werden über SHA-256 nachvollziehbar miteinander verbunden."));

        layout.Controls.Add(CreateGroup(
            "Fachlicher Leitgrundsatz",
            "Der Kontoauszug bleibt der Single Point of Truth für tatsächlich geflossene Zahlungen. " +
            "Milestone 4 speichert importierte Kontoauszüge und Banktransaktionen unveränderlich; spätere fachliche " +
            "Zuordnungen verändern diese Quelldaten nicht."));

        layout.Controls.Add(CreateGroup(
            "Dokumentintegrität",
            "Dateiinhalt und beschreibende Metadaten sind getrennt. Der archivierte Inhalt erhält einen SHA-256-Hash " +
            "und Read-only-Schutz; vor dem Öffnen wird geprüft, ob die gespeicherten Bytes noch unverändert sind."));

        layout.Controls.Add(CreateGroup(
            "Saubere Trennung",
            "Finanzkategorien sind weiterhin weder Projekte noch Kostenstellen. Die spätere Zuordnung einzelner " +
            "Rechnungspositionen zu Projekten/Kostenstellen bleibt damit ohne Datenmodell-Trick möglich."));

        layout.Controls.Add(CreateGroup(
            "Noch bewusst zurückgestellt",
            "Zahlungszuordnungen, Verträge, Bestellungen, Rechnungen und Reporting folgen in späteren Roadmap-Phasen. " +
            "Insbesondere werden Lieferanten-, Kategorien-, Projekt- oder Rechnungsbezüge noch nicht in importierte " +
            "Banktransaktionen hineingeschrieben. Es werden weiterhin keine erfundenen Finanzkennzahlen angezeigt."));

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
