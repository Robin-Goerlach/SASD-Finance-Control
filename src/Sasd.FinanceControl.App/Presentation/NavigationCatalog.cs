namespace Sasd.FinanceControl.App.Presentation;

/// <summary>
/// Centralizes the labels and roadmap status for shell navigation.
/// </summary>
/// <remarks>
/// This is presentation metadata, not business logic. Deferred modules stay
/// visible as roadmap placeholders while Milestone 6 adds contract and
/// subscription lifecycle management on top of the existing financial core.
/// </remarks>
public static class NavigationCatalog
{
    private static readonly IReadOnlyDictionary<NavigationTarget, PageDescriptor> Pages =
        new Dictionary<NavigationTarget, PageDescriptor>
        {
            [NavigationTarget.Dashboard] = new(
                NavigationTarget.Dashboard,
                "Dashboard",
                "Technischer Startpunkt und Überblick über den aktuellen Entwicklungsstand.",
                "Milestone 6",
                IsImplemented: true),
            [NavigationTarget.Suppliers] = new(
                NavigationTarget.Suppliers,
                "Lieferanten",
                "Persistente Lieferantenstammdaten mit Suche, Bearbeitung und Aktivstatus.",
                "Phase 2 – Stammdaten",
                IsImplemented: true),
            [NavigationTarget.Categories] = new(
                NavigationTarget.Categories,
                "Kategorien",
                "Hierarchische Finanz- und Kostenkategorien mit Zyklenschutz.",
                "Phase 2 – Stammdaten",
                IsImplemented: true),
            [NavigationTarget.Documents] = new(
                NavigationTarget.Documents,
                "Dokumente",
                "Inhaltsadressierte, unveränderliche Ablage mit SHA-256, Integritätsprüfung und Verknüpfungen.",
                "Phase 3 – Dokumentenarchiv",
                IsImplemented: true),
            [NavigationTarget.Banking] = new(
                NavigationTarget.Banking,
                "Banking",
                "Bankkonten, unveränderliche CSV-Kontoauszüge, Transaktionen und Dublettenerkennung.",
                "Phase 4 – Banking",
                IsImplemented: true),
            [NavigationTarget.Payments] = new(
                NavigationTarget.Payments,
                "Zahlungszuordnung",
                "Unveränderliche Bankbewegungen fachlich mit Lieferanten, Kategorien und Klärungsstatus erklären.",
                "Phase 5 – Zahlungszuordnung",
                IsImplemented: true),
            [NavigationTarget.Contracts] = new(
                NavigationTarget.Contracts,
                "Verträge & Abos",
                "Vertragslaufzeiten, Abonnements, Kündigungsfristen, Dokumente und erwartete Zahlungen.",
                "Phase 6 – Verträge & Abos",
                IsImplemented: true),
            [NavigationTarget.Orders] = new(
                NavigationTarget.Orders,
                "Bestellungen",
                "Beschaffung, Positionen und Lieferantenbezug.",
                "Phase 7 – Bestellungen",
                IsImplemented: false),
            [NavigationTarget.Invoices] = new(
                NavigationTarget.Invoices,
                "Rechnungen",
                "Eingangsrechnungen, Positionen und Zahlungsstatus.",
                "Phase 8 – Rechnungen",
                IsImplemented: false),
            [NavigationTarget.Reports] = new(
                NavigationTarget.Reports,
                "Berichte",
                "Fixkosten-, Lieferanten- und Kostenanalysen.",
                "Phase 10 – Reporting",
                IsImplemented: false),
            [NavigationTarget.Settings] = new(
                NavigationTarget.Settings,
                "Einstellungen",
                "Anwendungs- und spätere fachliche Konfiguration.",
                "fortlaufend",
                IsImplemented: false),
        };

    /// <summary>Gets the descriptor for a navigation target.</summary>
    public static PageDescriptor Get(NavigationTarget target)
    {
        if (Pages.TryGetValue(target, out var descriptor))
        {
            return descriptor;
        }

        throw new ArgumentOutOfRangeException(nameof(target), target, "Unknown navigation target.");
    }
}
