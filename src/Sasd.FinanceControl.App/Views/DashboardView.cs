using Sasd.FinanceControl.App.Presentation;

namespace Sasd.FinanceControl.App.Views;

/// <summary>
/// Displays a truthful Milestone 6 dashboard without inventing accounting
/// figures that are not yet available in the domain model.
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

        layout.Controls.Add(CreateHeading("Milestone 6 – Verträge & Abos bereit"));
        layout.Controls.Add(CreateParagraph(
            "Lieferantenverträge und Abonnements besitzen jetzt einen eigenen Lebenszyklus mit SASD-Vertragsnummer, " +
            "Laufzeit, Kündigungsinformationen, Verlängerungsregeln, erwarteten Zahlungsrhythmen und Dokumentverknüpfungen."));

        layout.Controls.Add(CreateGroup(
            "Fachlicher Leitgrundsatz",
            "Der Kontoauszug bleibt der Single Point of Truth für tatsächlich geflossene Zahlungen. Verträge beschreiben " +
            "dagegen die erwartete Verpflichtung. Eine berechnete Vertragszahlung ist deshalb ausdrücklich keine echte Zahlung."));

        layout.Controls.Add(CreateGroup(
            "Fristen und Abonnements",
            "Für Verträge können Beginn, Ende, nächste konkrete Kündigungsfrist, Kündigungsdauer und automatische Verlängerung " +
            "gepflegt werden. Die explizite nächste Kündigungsfrist bleibt bewusst erfassbar, weil reale Vertragsklauseln nicht " +
            "immer zuverlässig aus einer einfachen Monatsformel ableitbar sind."));

        layout.Controls.Add(CreateGroup(
            "Erwartete Zahlungen",
            "Einmalige, monatliche, vierteljährliche, halbjährliche und jährliche Zahlungen können als Vorschau berechnet werden. " +
            "Die Vorschau bleibt eine Projektion und verändert weder Banktransaktionen noch die Zahlungszuordnung aus Milestone 5."));

        layout.Controls.Add(CreateGroup(
            "Dokumente",
            "Bereits revisionsnah archivierte Dokumente können append-only mit einem Vertrag verknüpft werden. Die Datei selbst " +
            "wird dadurch weder kopiert noch verändert; SHA-256 und Archividentität bleiben erhalten."));

        layout.Controls.Add(CreateGroup(
            "Als Nächstes",
            "Rechnungen und deren Positionen sind weiterhin bewusst getrennte Fachobjekte. Damit können wir im nächsten Schritt " +
            "Rechnungspositionen sauber für spätere Projekt-/Kostenstellen-Allokationen vorbereiten, ohne Vertrags- und Bankdaten zu vermischen."));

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
