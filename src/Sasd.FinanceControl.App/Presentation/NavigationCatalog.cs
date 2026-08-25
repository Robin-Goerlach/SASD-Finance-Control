namespace Sasd.FinanceControl.App.Presentation;

/// <summary>
/// Centralizes the labels and roadmap status for shell navigation.
/// </summary>
/// <remarks>
/// This is presentation metadata, not business logic. Future modules can later
/// replace placeholder pages without changing the navigation contract.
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
                "Milestone 1",
                IsImplemented: true),
            [NavigationTarget.Suppliers] = new(
                NavigationTarget.Suppliers,
                "Lieferanten",
                "Lieferantenstammdaten und Geschäftsbeziehungen.",
                "Phase 2 – Stammdaten",
                IsImplemented: false),
            [NavigationTarget.Documents] = new(
                NavigationTarget.Documents,
                "Dokumente",
                "Revisionsnahe Ablage, Hashes und Verknüpfungen.",
                "Phase 3 – Dokumentenarchiv",
                IsImplemented: false),
            [NavigationTarget.Banking] = new(
                NavigationTarget.Banking,
                "Banking",
                "Kontoauszüge und unveränderliche Banktransaktionen.",
                "Phase 4 – Banking",
                IsImplemented: false),
            [NavigationTarget.Contracts] = new(
                NavigationTarget.Contracts,
                "Verträge & Abos",
                "Vertragslaufzeiten, erwartete Zahlungen und Fristen.",
                "Phase 6 – Verträge & Abos",
                IsImplemented: false),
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
                "Anwendungs- und später fachliche Stammdatenkonfiguration.",
                "fortlaufend",
                IsImplemented: false),
        };

    /// <summary>
    /// Gets the descriptor for a navigation target.
    /// </summary>
    /// <param name="target">Requested destination.</param>
    /// <returns>Descriptor known to the shell.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the enum value is not registered.
    /// </exception>
    public static PageDescriptor Get(NavigationTarget target)
    {
        if (Pages.TryGetValue(target, out var descriptor))
        {
            return descriptor;
        }

        throw new ArgumentOutOfRangeException(nameof(target), target, "Unknown navigation target.");
    }
}
