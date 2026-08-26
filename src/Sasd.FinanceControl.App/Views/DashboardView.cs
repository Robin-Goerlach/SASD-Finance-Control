using Sasd.FinanceControl.App.Presentation;

namespace Sasd.FinanceControl.App.Views;

/// <summary>
/// Displays a truthful Milestone 7 dashboard without inventing accounting
/// figures that are not yet derived from the domain model.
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

        layout.Controls.Add(CreateHeading("Milestone 7 – Eingangsrechnungen bereit"));
        layout.Controls.Add(CreateParagraph(
            "Eingangsrechnungen können jetzt mit Lieferant, Rechnungsdatum, Fälligkeit, Leistungszeitraum und stabilen " +
            "Rechnungspositionen erfasst sowie mit bereits archivierten Dokumenten verknüpft werden."));

        layout.Controls.Add(CreateGroup(
            "Banking ergänzt",
            "Neben CSV-Importen können Kontoauszüge jetzt auch manuell erfasst werden. Bis zum Abschließen bleibt die Eingabe " +
            "bearbeitbar; danach wird ein CSV-Nachweis archiviert und derselbe unveränderliche Banking-Pfad wie beim Import verwendet."));

        layout.Controls.Add(CreateGroup(
            "Fachlicher Leitgrundsatz",
            "Der Kontoauszug bleibt der Single Point of Truth für tatsächlich geflossene Zahlungen. Eine Rechnung beschreibt " +
            "eine Forderung des Lieferanten, behauptet aber noch nicht, dass diese bezahlt wurde."));

        layout.Controls.Add(CreateGroup(
            "Stabile Rechnungspositionen",
            "Jede Rechnungsposition besitzt bereits eine stabile technische ID. Das ist die Grundlage dafür, Positionen später " +
            "sauber auf Projekte und Kostenstellen aufzuteilen, ohne historische Rechnungsdaten umzubauen."));

        layout.Controls.Add(CreateGroup(
            "Zahlungsabgleich folgt",
            "Milestone 8 verbindet Rechnungen und Verträge mit unveränderlichen Banktransaktionen. Erst daraus werden bezahlt, " +
            "teilbezahlt oder offen abgeleitet; ein manuell gesetztes 'bezahlt'-Kennzeichen wird bewusst vermieden."));

        layout.Controls.Add(CreateGroup(
            "Noch nicht implementiert",
            "Bestellungen, Berichte und eine Benutzeroberfläche für Einstellungen bleiben bewusst spätere Ausbaustufen."));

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
