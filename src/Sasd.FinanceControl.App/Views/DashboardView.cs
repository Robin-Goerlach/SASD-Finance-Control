using Sasd.FinanceControl.App.Presentation;

namespace Sasd.FinanceControl.App.Views;

/// <summary>
/// Displays the Milestone 1 technical dashboard without inventing financial
/// figures that are not yet backed by persisted data.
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

        layout.Controls.Add(CreateHeading("Anwendungsschale bereit"));
        layout.Controls.Add(CreateParagraph(
            "Milestone 1 schafft die technische Grundlage: WinForms-Host, Navigation, " +
            "Konfiguration, Dependency Injection, strukturiertes Logging, Fehlergrenzen " +
            "und Teststruktur."));

        layout.Controls.Add(CreateGroup(
            "Fachlicher Leitgrundsatz",
            "Der Kontoauszug ist der Single Point of Truth für tatsächlich geflossene Zahlungen. " +
            "Importierte Banktransaktionen werden später nicht verändert; fachliche Zuordnungen " +
            "werden separat gespeichert."));

        layout.Controls.Add(CreateGroup(
            "Noch bewusst ohne Fachdaten",
            "Es werden in Milestone 1 keine Beispielumsätze oder erfundenen Kennzahlen angezeigt. " +
            "Lieferanten, Dokumente, Banking, Verträge, Bestellungen und Rechnungen folgen gemäß Roadmap."));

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
    {
        return new Label
        {
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            Text = text,
            Margin = new Padding(0, 0, 0, 8),
        };
    }

    private static Label CreateParagraph(string text)
    {
        return new Label
        {
            AutoSize = true,
            MaximumSize = new Size(850, 0),
            Text = text,
            Margin = new Padding(0, 0, 0, 18),
        };
    }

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
