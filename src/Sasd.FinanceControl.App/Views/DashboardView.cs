using Sasd.FinanceControl.App.Presentation;

namespace Sasd.FinanceControl.App.Views;

/// <summary>
/// Displays a truthful Milestone 8 dashboard without inventing accounting
/// figures that are not derived from persisted domain relations.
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

        layout.Controls.Add(CreateHeading("Milestone 8 – Zahlungsabgleich & Kostenallokation"));
        layout.Controls.Add(CreateParagraph(
            "Eingangsrechnungen können jetzt mit konkreten unveränderlichen Banktransaktionen abgeglichen werden. " +
            "Teilzahlungen und die Aufteilung einer Bankzahlung auf mehrere Rechnungen werden über eigene Allokationsdatensätze abgebildet."));

        layout.Controls.Add(CreateGroup(
            "Abgeleiteter Zahlungsstatus",
            "Offen, teilbezahlt und bezahlt werden nicht manuell gesetzt. Der Status entsteht aus der Rechnungssumme und den aktiven Zahlungsallokationen. " +
            "Stornierte Allokationen bleiben als Historie erhalten und zählen nicht mehr zum Zahlungsstand."));

        layout.Controls.Add(CreateGroup(
            "Verträge und tatsächliche Zahlungen",
            "Banktransaktionen können zusätzlich mit Verträgen und Abonnements verknüpft werden. Diese Vertragsverknüpfung ist bewusst keine zweite Geldallokation, " +
            "sondern erklärt, welcher Vertrag eine reale Bankbewegung verursacht hat."));

        layout.Controls.Add(CreateGroup(
            "Projekte & Kostenstellen",
            "Rechnungspositionen können auf Projekte, Kostenstellen oder beide Dimensionen verteilt werden. Die Kostenallokation arbeitet mit Netto-Beträgen; " +
            "dadurch bleibt Vorsteuer von den eigentlichen Projekt-/Kostenstellenkosten getrennt."));

        layout.Controls.Add(CreateGroup(
            "Fachlicher Leitgrundsatz",
            "Der Kontoauszug bleibt der Single Point of Truth für tatsächlich geflossene Zahlungen. Rechnungen, Verträge und Allokationen erklären die Bankbewegung, " +
            "verändern sie aber niemals."));

        layout.Controls.Add(CreateGroup(
            "Als Nächstes",
            "Milestone 9 ist für Bestellungen und Bestellpositionen vorgesehen. Berichte und Monatskontrolle folgen danach in Milestone 10."));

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
