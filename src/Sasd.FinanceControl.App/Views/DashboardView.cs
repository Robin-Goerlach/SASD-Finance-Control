using Sasd.FinanceControl.App.Presentation;

namespace Sasd.FinanceControl.App.Views;

/// <summary>
/// Displays the Milestone 12 dashboard and summarizes the current operational
/// safeguards without duplicating the detailed report or settings views.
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

        layout.Controls.Add(CreateHeading("Milestone 12 – Einstellungen & Backup"));
        layout.Controls.Add(CreateParagraph(
            "Finance Control ergänzt den fachlichen MVP um sichere lokale Betriebsfunktionen. " +
            "Einstellungen werden benutzerspezifisch gespeichert und der vollständige lokale Datenbestand kann konsistent gesichert und kryptographisch geprüft werden."));

        layout.Controls.Add(CreateGroup(
            "Verifizierte Backups",
            "Die SQLite-Datenbank wird nicht als laufende Datei kopiert, sondern über die SQLite Online Backup API als konsistenter Snapshot erzeugt. " +
            "Dokumente, Konfiguration und optional Logs werden gemeinsam in ein ZIP geschrieben."));

        layout.Controls.Add(CreateGroup(
            "Integritätsprüfung",
            "Der Datenbank-Snapshot muss PRAGMA integrity_check bestehen. Zusätzlich erhält jede Nutzdatei im Backup-Manifest Länge und SHA-256. " +
            "Die Einstellungsseite kann ein Backup anschließend vollständig gegen dieses Manifest zurücklesen."));

        layout.Controls.Add(CreateGroup(
            "Betriebseinstellungen",
            "Umgebungsname, Single-Instance-Verhalten, Log-Level sowie Backup-Inhalt und Aufbewahrung können ohne Secrets in einer per-user Konfiguration gespeichert werden. " +
            "Startup-bezogene Änderungen gelten bewusst erst nach einem Neustart."));

        layout.Controls.Add(CreateGroup(
            "Finanzielle Kontrolle",
            "Milestone 10 bleibt vollständig erhalten: Monatskontrolle, offene Rechnungen, ungeklärte Zahlungen, Vertragsfristen sowie Kostenanalysen stehen weiterhin im Bereich Berichte zur Verfügung."));

        layout.Controls.Add(CreateGroup(
            "Fachlicher Leitgrundsatz",
            "Der Kontoauszug bleibt der Single Point of Truth für tatsächlich geflossene Zahlungen. Backup und Einstellungen verändern keine importierten Bankquellen und erzeugen keine parallele Finanzwahrheit."));

        layout.Controls.Add(CreateGroup(
            "Nächste Ausbaustufen",
            "Als nächste fachliche Erweiterung bietet sich Asset-Management aus den bereits markierten Bestellpositions-Kandidaten an; danach können Audit/Compliance, erweiterte Importe und Export-Schnittstellen folgen."));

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
