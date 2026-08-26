# SASD Finance Control – Milestone 2 Implementation

## Status

Milestone 2 implementiert **Phase 2 – Stammdaten** der Roadmap auf dem getesteten Milestone-1-Fundament.

## Implementierter Umfang

- Lieferantenverwaltung
- automatisch reservierte, sichtbare Lieferantennummern (`SUP-000001`, ...)
- Lieferantensuche und Aktiv-/Inaktiv-Filter
- hierarchische Finanzkategorien
- Schutz vor Kategoriezyklen
- Bankkonten-Stammdaten
- IBAN-MOD-97-Prüfung und Normalisierung
- BIC-Strukturprüfung
- ISO-artige Währungsnormalisierung
- SQLite-Persistenz
- versionierte Datenbankmigrationen
- Soft-Deactivation statt physischem Löschen
- Application Services und Repository-Abstraktionen
- WinForms-Master-Data-Views
- zusätzliche Domain-, Application- und Infrastructure-/Integrationstests

## Bewusste Nicht-Ziele

Milestone 2 implementiert **nicht**:

- Kontoauszug-/Transaktionsimport
- Onlinebanking
- PIN/TAN/API-Secrets
- Dokumentenarchiv
- Verträge
- Bestellungen
- Rechnungen
- Projekte
- Kostenstellen
- Rechnungspositions-Allokationen
- Reporting

Diese Grenze ist wichtig: Bankkonten sind in Milestone 2 lediglich Stammdaten. Der Kontoauszug bleibt später der Single Point of Truth für tatsächliche Cash-Bewegungen.

## Schichten

```text
WinForms App
    |
    v
Application Services
    |
    v
Domain

Infrastructure implements Application repository contracts
and persists Domain entities in SQLite.
```

### Domain

Die Domain enthält Invarianten und Normalisierung für:

- `Supplier`
- `Category`
- `BankAccount`
- `IbanValidator`
- `BicValidator`

Die Domain kennt weder WinForms noch SQLite.

### Application

Application Services koordinieren Use Cases:

- `SupplierService`
- `CategoryService`
- `BankAccountService`

Repository-Interfaces liegen ebenfalls in Application. Dadurch kann die Fachlogik ohne SQLite getestet werden.

### Infrastructure

Infrastructure enthält:

- `SqliteConnectionFactory`
- `SqliteDatabaseInitializer`
- Migration Catalog
- `SqliteSupplierRepository`
- `SqliteCategoryRepository`
- `SqliteBankAccountRepository`

### App

`PageViewFactory` erzeugt die konkreten Master-Data-Views. `MainForm` bleibt damit von konkreten Fachservices entkoppelt und kennt lediglich die View-Factory.

## Identitäten

Alle neuen Stammdaten verwenden `Guid` als stabile technische ID.

Lieferanten erhalten zusätzlich eine für Menschen geeignete Nummer. Die Nummer wird über eine SQLite-Sequenz atomar reserviert. Lücken sind zulässig; Nummern werden nicht wiederverwendet.

## Löschen vs. Deaktivieren

Stammdaten werden nicht physisch gelöscht. Das ist für Finanzsoftware wichtig, weil spätere Rechnungen, Verträge, Bestellungen oder Bankzuordnungen historische Referenzen behalten müssen.

Daher besitzen Lieferanten, Kategorien und Bankkonten einen Aktivstatus.

## Kategorien sind keine Kostenstellen

Die Kategoriehierarchie beantwortet die Frage „Welche Art von Kosten/Ausgaben ist das?“.

Sie wird ausdrücklich **nicht** als Ersatz für Projekte oder Kostenstellen verwendet. Für spätere Rechnungspositionen bleibt deshalb ein separates Allocation-Modell möglich, zum Beispiel:

```text
InvoiceLine
    |
    +-- Allocation 60 % -> Project A / CostCenter Development
    +-- Allocation 40 % -> Project B / CostCenter Infrastructure
```

Diese spätere Erweiterung erzwingt in Milestone 2 noch keine ungenutzten Tabellen.

## Datenbankstart

Die Datenbank wird vor dem Anzeigen des Hauptfensters initialisiert. Falls eine Migration scheitert, schlägt der Start kontrolliert fehl, statt eine Oberfläche mit nicht vertrauenswürdiger Persistenz anzubieten.

Pro Verbindung werden mindestens aktiviert:

- Foreign Keys
- Busy Timeout
- `synchronous = FULL`

Die Datenbank wird auf WAL-Journalmodus umgestellt.

## Migrationsregel für folgende Milestones

Migration `1` ist nach Veröffentlichung unveränderlich.

Schemaänderungen werden künftig als Migration `2`, `3`, ... ergänzt. Das verhindert, dass bestehende Entwicklungsdaten nur deshalb unbrauchbar werden, weil eine alte Migration nachträglich verändert wurde.

## Sicherheit

Bankkonten enthalten ausdrücklich keine Authentisierungsdaten. Felder wie PIN, TAN, Passwort, Client Secret oder API Token gehören nicht in dieses Datenmodell.

Alle SQL-Schreib- und Suchoperationen verwenden Parameter statt zusammengesetzter Benutzereingaben.
