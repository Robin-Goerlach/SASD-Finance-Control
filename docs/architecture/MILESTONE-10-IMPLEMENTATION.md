# Milestone 10 – Berichte und Monatskontrolle

## Ziel

Milestone 10 ergänzt SASD Finance Control um eine **rein lesende Berichtsschicht**. Die in den vorherigen Milestones aufgebauten fachlichen Beziehungen werden erstmals zu einer gemeinsamen monatlichen Kontrollsicht verdichtet.

Der wichtigste Architekturgrundsatz bleibt unverändert:

> Der Kontoauszug ist der Single Point of Truth für tatsächlich geflossene Zahlungen.

Berichte dürfen deshalb keine Banktransaktion, Rechnung, Vertragsbeziehung oder Allokation verändern. Sie lesen ausschließlich persistierte Fakten und leiten daraus kontrollierbare Sichten ab.

## Neue Schichtbestandteile

### Application

`Application/Reports` enthält:

- `IReportingRepository`
- `ReportingModels`
- `ReportingService`

`ReportingService` orchestriert die Berichte für einen ausgewählten Kalendermonat. Der Service führt keine Buchungen und keinen buchhalterischen Monatsabschluss durch. Die „Monatskontrolle“ ist eine operative Review-Sicht.

### Infrastructure

`SqliteReportingRepository` implementiert die Read Models direkt auf der bestehenden SQLite-Datenbank.

Besonders wichtig: Geldbeträge sind in Finance Control als invariant formatierter `decimal`-Text gespeichert. Das Reporting verwendet deshalb **kein SQL `SUM(CAST(... AS REAL))`**. Jede Geldzeile wird als .NET-`decimal` gelesen und erst dann gruppiert/summiert. Damit bleibt die bereits etablierte exakte Dezimalarithmetik erhalten.

### App / WinForms

Der bisherige Platzhalter `Berichte` wird durch `ReportsView` ersetzt. Die Ansicht besitzt folgende Bereiche:

1. Monatskontrolle
2. offene Rechnungen
3. ungeklärte Zahlungen
4. Fixkosten & Vertragsfristen
5. Kostenanalyse nach Lieferant, Kategorie, Projekt und Kostenstelle

Der Benutzer wählt einen Kalendermonat. Alle Tabs beziehen sich auf denselben konsistenten Zeitraum bzw. auf dessen Monatsende.

## Datenbasis der Berichte

### Cashflow

Quelle: `bank_transactions`

- Zeitraum: `booking_date` innerhalb des Monats
- Eingang: `direction = credit`
- Ausgang: `direction = debit`
- Netto-Cashflow: Summe der signierten importierten Bankbeträge
- Reversals/Stornos bleiben Bestandteil des tatsächlichen Cashflows, da sie echte Bankbewegungen darstellen

### Kosten nach Lieferant

Quelle:

`bank_transactions -> bank_transaction_assignments -> suppliers`

Es werden tatsächliche Bankabgänge verwendet. Nur Transaktionen mit Lieferantenzuordnung und nicht als `ignored` markierter Interpretation fließen ein.

### Kosten nach Kategorie

Quelle:

`bank_transactions -> bank_transaction_assignments -> categories`

Auch hier handelt es sich um tatsächliche Bankabgänge.

### Kosten nach Projekt / Kostenstelle

Quelle:

`invoices -> invoice_lines -> invoice_line_cost_allocations -> projects / cost_centers`

Diese Werte sind **Netto-Rechnungskosten**, keine Bank-Cashflows. Zeitraum ist das Rechnungsdatum. Nur offene bzw. in Klärung befindliche Rechnungen und aktive, nicht stornierte Allokationen werden berücksichtigt.

Projekt und Kostenstelle sind parallele Analyse-Dimensionen. Eine Allokation darf in beiden Berichten vorkommen. Die Summen der beiden Dimensionen dürfen deshalb nicht miteinander addiert werden.

### Offene Rechnungen

Quelle:

- Rechnung und Rechnungspositionen
- aktive `invoice_payment_allocations`
- zugehörige unveränderliche Banktransaktion

Für den Monatsend-Stichtag gilt:

`Offen = Brutto-Rechnungsbetrag - aktive Zahlungen mit Buchungsdatum <= Monatsende`

Stornierte Rechnungen und Entwürfe werden nicht als offene Verbindlichkeiten behandelt.

Überfälligkeit gilt nur, wenn:

- ein Fälligkeitsdatum vorhanden ist,
- die Rechnung am Stichtag noch offen ist,
- und `Fälligkeit < Stichtag`.

### Ungeklärte Zahlungen

Quelle:

`bank_transactions LEFT JOIN bank_transaction_assignments`

Eine Transaktion gilt als ungeklärt, wenn:

- noch keine Zuordnungszeile existiert, oder
- `resolution_status = unresolved`.

### Fixkosten

Quelle: aktive bzw. gekündigte, aber noch laufende Verträge.

Berücksichtigt werden wiederkehrende Frequenzen:

- monatlich: Betrag / 1
- quartalsweise: Betrag / 3
- halbjährlich: Betrag / 6
- jährlich: Betrag / 12

Einmalige Zahlungen werden nicht als wiederkehrende Fixkosten klassifiziert.

Der normalisierte Monatswert und ein daraus abgeleiteter Jahresvergleich werden mit `decimal` berechnet und auf Cent gerundet.

### Vertragsfristen

Quelle: `contracts.next_cancellation_deadline`.

Es werden nur aktive bzw. bereits gekündigte, noch laufende Verträge betrachtet. Die Software erfindet keine Rechtsfrist; sie zeigt ausschließlich gepflegte Vertragsdaten.

### Nicht zugeordnete Rechnungspositionen

Für offene bzw. in Klärung befindliche Rechnungen am Monatsende wird je Position gerechnet:

`verbleibend = Netto-Positionsbetrag - aktive Kostenallokationen`

Ein positiver Rest erscheint als Kontrollhinweis.

## Monatskontrolle

Die Monatskontrolle erzeugt bewusst keine persistierte „Buchungsperiode“ und keinen irreversiblen Abschluss. Sie bewertet aktuell u. a.:

- Bankbewegungen vorhanden
- ungeklärte Zahlungen
- überfällige Rechnungen
- unvollständige Projekt-/Kostenstellen-Allokationen
- Vertragsfristen im ausgewählten Monat
- Fixkosten-Projektion
- mehrere Währungen

Statuswerte:

- `OK`
- `Prüfen`
- `Info`

Damit ist die Monatskontrolle ein Arbeitsinstrument und kein Ersatz für eine Finanzbuchhaltung.

## Mehrwährungsfähigkeit

Milestone 10 addiert unterschiedliche Währungen **niemals** zu einem gemeinsamen Geldbetrag.

Wenn z. B. EUR und USD vorhanden sind, erhält jede Währung eine eigene Monatszeile. Ein späteres währungsübergreifendes Reporting benötigt eine explizite, versionierte Wechselkursquelle mit Stichtagsregel.

## Keine Datenbankmigration

Milestone 10 benötigt keine neuen persistenten Tabellen. Das Reporting ist vollständig aus dem bisherigen Schema der Migrationen 1–8 ableitbar.

Dies ist absichtlich so gewählt:

- keine doppelte Speicherung berechneter Werte
- keine Gefahr, dass Report-Snapshots still von Quelldaten abweichen
- geringe fachliche Kopplung
- spätere Audit-/Snapshot-Funktionen können separat und explizit ergänzt werden

## Teststrategie

### Application Tests

Prüfen:

- korrekte Kalendermonatsgrenzen
- Bildung der Monatskontrolle
- Attention-/Info-Semantik
- strikte Trennung mehrerer Währungen

### Infrastructure Tests

Prüfen:

- exakte Dezimalaggregation
- Bankkosten nach Lieferant/Kategorie
- ungeklärte Transaktionen
- offene Rechnung vor/nach Teilzahlung
- Restkosten einer teilweise allokierten Rechnungsposition
- Projekt- und Kostenstellendimensionen
- Normalisierung jährlicher Fixkosten
- Vertragsfristen

### App Tests

Prüfen, dass `Berichte` in Phase 10 als implementierte Navigation verfügbar ist.

## Bewusste Grenzen von Milestone 10

Noch nicht enthalten sind:

- buchhalterischer Periodenabschluss oder Sperrlogik
- GuV/Bilanz
- Vorsteuer-/Umsatzsteuer-Auswertungen für Steuerzwecke
- Wechselkursdienst
- DATEV-Export
- PDF-/CSV-Berichtsexport
- persistierte historische Berichtssnapshots
- vollständiges Audit-Journal aller Stammdatenänderungen

Diese Grenzen verhindern, dass Finance Control versehentlich fachliche Sicherheit behauptet, die noch nicht implementiert ist.
