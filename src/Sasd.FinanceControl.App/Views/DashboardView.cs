using Sasd.FinanceControl.App.Presentation;

namespace Sasd.FinanceControl.App.Views;

/// <summary>
/// Displays a truthful Milestone 3 dashboard without inventing financial
/// figures that are not yet backed by imported bank data.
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

        layout.Controls.Add(CreateHeading("Milestone 3 – Dokumentenarchiv bereit"));
        layout.Controls.Add(CreateParagraph(
            "Zusätzlich zu den persistenten Stammdaten verfügt die Anwendung jetzt über ein verwaltetes " +
            "Dokumentenarchiv. Originaldateien werden per SHA-256 identifiziert, inhaltsadressiert gespeichert, " +
            "nicht überschrieben und können mit Lieferanten verknüpft werden."));

        layout.Controls.Add(CreateGroup(
            "Fachlicher Leitgrundsatz",
            "Der Kontoauszug bleibt der Single Point of Truth für tatsächlich geflossene Zahlungen. " +
            "Milestone 2 speichert noch keine Banktransaktionen; diese folgen unveränderlich in Phase 4."));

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
            "Bankumsätze, Verträge, Bestellungen, Rechnungen und Reporting folgen in späteren Roadmap-Phasen. " +
            "Das Dokumentenarchiv kennt ihre späteren Verknüpfungstypen, erfindet aber noch keine fachlichen Datensätze. " +
            "Es werden weiterhin keine erfundenen Finanzkennzahlen angezeigt."));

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
