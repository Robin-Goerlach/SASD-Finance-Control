# SASD Finance Control – Milestone 10 Manifest

## Milestone

**Milestone 10 – Berichte & Monatskontrolle**

Milestone 10 ergänzt SASD Finance Control um eine read-only Auswertungsschicht für den monatlichen Finanzüberblick. Die vorhandenen fachlichen Daten bleiben die Quelle der Wahrheit; es werden keine redundanten Report-Summen persistiert.

## Funktionsumfang

### Monatskontrolle

- Cashflow pro Währung
- operative Kontrollpunkte mit Status `OK`, `Attention` oder `Information`
- offene und überfällige Rechnungen zum Monatsstichtag
- ungeklärte Banktransaktionen
- nicht vollständig Projekt-/Kostenstellen-zugeordnete Rechnungsnettokosten
- Vertragskündigungsfristen im gewählten Monat
- wiederkehrende Fixkostenprojektion
- Hinweis auf mehrere Währungen statt unzulässiger Währungssummen

### Kostenanalyse

- Lieferantenkosten auf Basis tatsächlicher Bank-Abflüsse
- Kategorienkosten auf Basis tatsächlicher Bank-Abflüsse
- Projektkosten auf Basis aktiver Netto-Allokationen von Rechnungspositionen
- Kostenstellenkosten auf Basis aktiver Netto-Allokationen von Rechnungspositionen

Projekt und Kostenstelle bleiben bewusst **parallele Dimensionen** und werden nicht miteinander addiert.

### Offene Rechnungen

- Stichtagsbetrachtung zum Monatsende
- Bruttorechnungsbetrag aus Rechnungspositionen
- aktive Zahlungsallokationen nur bis zum Stichtag
- Restbetrag und Überfälligkeit
- Teilzahlungen werden berücksichtigt

### Verträge

- wiederkehrende Fixkosten als Monats- und Jahresäquivalent
- monatlich, quartalsweise, halbjährlich und jährlich normalisiert
- einmalige bzw. nicht periodische Verträge nicht als wiederkehrende Fixkosten gezählt
- Kündigungsfristen des Berichtsmonats

## Architekturentscheidungen

1. **Read-only Reporting:** M10 schreibt keine fachlichen Reportdaten zurück.
2. **Keine neue DB-Migration:** Migrationen 1–8 reichen für die Auswertungen aus.
3. **Bank statement = Single Point of Truth:** Cash-Auswertungen stammen aus Banktransaktionen.
4. **Exact decimal:** Geld wird aus SQLite-Textwerten in .NET `decimal` geparst und dort summiert; SQLite `REAL`/Fließkomma-Summen werden vermieden.
5. **Währungen bleiben getrennt:** Ohne belastbare Wechselkursquelle gibt es keine künstliche Gesamtwährung.
6. **Monatskontrolle ≠ Buchungsabschluss:** M10 führt keine Periodensperre, keine Abschlussbuchung und keinen unveränderlichen Monats-Snapshot ein.
7. **Sequential reads:** Der Reporting-Service führt die einzelnen SQLite-Leseoperationen bewusst sequenziell aus, um Verhalten, Fehlersuche und Sperrverhalten einfach zu halten.

## Datenbankschema

Keine Migration 9.

Verwendete Daten stammen aus bestehenden Tabellen, unter anderem:

- `bank_transactions`
- `bank_transaction_assignments`
- `suppliers`
- `categories`
- `contracts`
- `invoices`
- `invoice_lines`
- `invoice_payment_allocations`
- `invoice_line_cost_allocations`
- `finance_projects`
- `cost_centers`

Details: `docs/data-model/MILESTONE-10-SQLITE-SCHEMA.md`.

## Neue Dateien

- `APPLY-MILESTONE-10.md`
- `MILESTONE-10-MANIFEST.md`
- `docs/architecture/MILESTONE-10-IMPLEMENTATION.md`
- `docs/data-model/MILESTONE-10-SQLITE-SCHEMA.md`
- `src/Sasd.FinanceControl.App/Views/Reports/ReportsView.cs`
- `src/Sasd.FinanceControl.Application/Reports/IReportingRepository.cs`
- `src/Sasd.FinanceControl.Application/Reports/ReportingModels.cs`
- `src/Sasd.FinanceControl.Application/Reports/ReportingService.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteReportingRepository.cs`
- `tests/Sasd.FinanceControl.Application.Tests/ReportingServiceTests.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/SqliteReportingPersistenceTests.cs`

## Geänderte Dateien

- `README.md`
- `docs/roadmap/060_Roadmap.md`
- `src/Sasd.FinanceControl.App/Forms/MainForm.cs`
- `src/Sasd.FinanceControl.App/Presentation/NavigationCatalog.cs`
- `src/Sasd.FinanceControl.App/Program.cs`
- `src/Sasd.FinanceControl.App/Views/DashboardView.cs`
- `src/Sasd.FinanceControl.App/Views/PageViewFactory.cs`
- `tests/Sasd.FinanceControl.App.Tests/NavigationCatalogTests.cs`

Keine Datei wird gelöscht.

## Tests

Neue Tests decken insbesondere ab:

- korrekte Kalender-Monatsgrenzen
- getrennte Währungen
- Monatskontrollstatus
- exakte Cashflow-/Lieferanten-/Kategorieaggregation
- offene Rechnungen mit stichtagsabhängigen Teilzahlungen
- Überfälligkeit
- offene Netto-Allokationen
- parallele Projekt-/Kostenstellen-Dimensionen
- Fixkosten-Normalisierung eines Jahresvertrags
- Navigation zum implementierten Berichtsbereich

## Statische Verifikation vor Paketierung

Im Erstellungsumfeld wurde geprüft:

- 192 C#-Dateien auf grundlegende lexikalische Struktur, Strings, Kommentare und Klammerbalance
- XML-Projektdateien und JSON-Konfiguration auf Parsebarkeit
- alle ProjectReferences auf vorhandene Ziele
- Projektabhängigkeitsgraph auf Zyklen
- Migrationen 1–8 sequenziell gegen SQLite
- `PRAGMA integrity_check = ok`
- Reporting-SQL einschließlich Lieferant/Kategorie/Projekt/Kostenstelle gegen ein migriertes Test-Schema
- keine neue Datenbankmigration erforderlich

**Wichtig:** Im Erstellungsumfeld ist kein .NET SDK installiert. Daher wurde hier **kein echter `dotnet build` und kein `dotnet test`** ausgeführt. Die verbindliche Compiler-/Testprüfung muss nach dem Einspielen auf der Zielmaschine erfolgen. Ziel bleibt 0 Warnungen, 0 Fehler und alle Tests grün.
