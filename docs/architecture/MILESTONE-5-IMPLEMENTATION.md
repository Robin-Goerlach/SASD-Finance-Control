# SASD Finance Control – Milestone 5 Implementation

## Ziel

Milestone 5 ergänzt auf der unveränderlichen Banking-Quelle eine **separate fachliche Zuordnungsschicht**.

Der zentrale Grundsatz bleibt unverändert:

> Der Kontoauszug ist der Single Point of Truth für tatsächlich geflossene Zahlungen.

Eine Zahlungszuordnung darf daher niemals Betrag, Buchungsdatum, Verwendungszweck, Zahlungspartner oder sonstige importierte Bankdaten ändern.

## Implementierte Funktionen

- Lieferant zu einer Banktransaktion zuordnen
- Finanzkategorie zu einer Banktransaktion zuordnen
- Klärungsstatus pflegen:
  - `Unresolved` – ungeklärt
  - `Resolved` – geklärt
  - `Ignored` – bewusst nicht relevant
- interne Klärungsnotiz speichern
- neue importierte Banktransaktionen automatisch als ungeklärt anzeigen
- nach Konto, Zeitraum, Soll/Haben, Text und Klärungsstatus filtern
- nach Zahlungspartner, IBAN, Referenzen, Lieferant, Kategorie und Notiz suchen
- deaktivierte Lieferanten/Kategorien in historischen Zuordnungen erhalten
- deaktivierte Stammdaten für neue Zuordnungen sperren
- Zuordnungen aktualisieren, aber nicht still löschen

## Architektur

### Domain

`PaymentAssignment` repräsentiert ausschließlich die **Interpretation** einer bereits persistierten `BankTransaction`.

Die Domain erzwingt unter anderem:

- eine gültige persistierte Transaktions-ID
- `Resolved` benötigt mindestens Lieferant oder Kategorie
- `Ignored` darf weder Lieferant noch Kategorie enthalten
- Notizen sind auf 2000 Zeichen begrenzt
- die ursprüngliche Transaktions-ID und der Erstellungszeitpunkt bleiben unveränderlich

### Application

`PaymentAssignmentService` koordiniert:

- Validierung der existierenden Banktransaktion
- Prüfung von Lieferanten und Kategorien
- Schutz vor neuen Zuordnungen auf deaktivierte Stammdaten
- Erhalt bereits vorhandener historischer Zuordnungen auf später deaktivierte Stammdaten
- Erzeugung/Aktualisierung des Domain-Objekts

Die Application-Schicht kennt weder SQLite noch WinForms.

### Infrastructure

`SqlitePaymentAssignmentRepository` speichert die Zuordnungen in `bank_transaction_assignments`.

Die Liste der Zahlungszuordnungen entsteht über einen `LEFT JOIN` auf alle Banktransaktionen. Dadurch gilt:

- existiert noch keine Zuordnungszeile, wird die Zahlung als `Unresolved` projiziert
- es ist kein nachträglicher Initialisierungslauf für neue Bankimporte erforderlich
- neue Banktransaktionen erscheinen automatisch in der Arbeitsliste

### UI

Ein eigener Navigationspunkt **Zahlungszuordnung** wurde ergänzt.

Die Oberfläche enthält:

- Konto-Filter
- Zeitraumfilter
- Soll/Haben-Filter
- Statusfilter
- Volltextsuche
- Übersicht mit Lieferant, Kategorie und Status
- Dialog zur Bearbeitung einer ausgewählten Zahlung
- Treffer-/Statuszusammenfassung

## Warum keine Rechnungs-/Vertrags-/Bestell-Platzhalter?

Die frühe Roadmap nannte bereits Zahlungsbezüge auf Rechnungen, Verträge und Bestellungen. Diese Fachaggregate existieren in Milestone 5 jedoch noch nicht.

Milestone 5 erzeugt deshalb **bewusst keine generischen Fremdschlüssel oder frei eingegebenen Phantom-IDs**. Das würde die Datenintegrität schwächen und später Migrationsschulden erzeugen.

Stattdessen wird jetzt die stabile Zuordnungsschicht geschaffen. Konkrete Beziehungen werden mit echten Foreign Keys ergänzt, sobald die jeweiligen Fachmodule implementiert sind.

## Abgrenzung zu Projekten und Kostenstellen

Finanzkategorien bleiben eigenständige Klassifikationen. Sie werden nicht mit Projekten oder Kostenstellen vermischt.

Die später geplante Zuordnung einzelner Rechnungspositionen zu Projekten/Kostenstellen bleibt dadurch unabhängig und sauber modellierbar.

## Sicherheits- und Integritätsprinzipien

- `bank_transactions` bleibt durch die Milestone-4-Trigger unveränderlich
- `bank_transaction_assignments` darf fachlich geändert werden
- Zuordnungszeilen dürfen nicht physisch gelöscht werden
- Reset bedeutet: auf `Unresolved` zurücksetzen, nicht löschen
- Transaktions-ID und `created_at_utc` einer Zuordnung sind unveränderlich
- vollständiges Änderungsjournal folgt im Audit-Milestone

## Tests

Milestone 5 ergänzt Tests für:

- Domain-Invarianten der Zahlungszuordnung
- Application-Service-Regeln für aktive/inaktive Stammdaten
- SQLite-Projektion ungeklärter Zahlungen
- Join von Lieferant/Kategorie
- Nachweis, dass Bankquelldaten durch Zuordnungen nicht verändert werden
- Aktualisierbarkeit der Interpretation
- Datenbankseitigen Schutz vor physischem Löschen
- Navigation/Status des neuen UI-Bereichs
