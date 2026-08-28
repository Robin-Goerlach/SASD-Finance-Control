# SASD Finance Control

**SASD Finance Control** ist ein internes Verwaltungsprojekt der SASD-GmbH zur Kontrolle und Dokumentation von Geldflüssen, Lieferanten, Verträgen, Abonnements, Bestellungen, Rechnungen und Belegen.

Der zentrale fachliche Grundsatz lautet:

> Der Kontoauszug ist der Single Point of Truth für tatsächlich geflossene Zahlungen.

Das System ist in der ersten Ausbaustufe **keine vollwertige Buchhaltung**, kein ERP-System, kein CRM und keine Lagerverwaltung. Es soll aber eine robuste und erweiterbare Grundlage für spätere SASD-Verwaltungsmodule bilden.

## Ziele

- Banktransaktionen nachvollziehbar verwalten
- Kontoauszüge unverändert als Primärquelle speichern
- Lieferanten, Verträge, Abos, Bestellungen und Rechnungen verbinden
- Belege strukturiert archivieren
- monatliche Fixkosten sichtbar machen
- ungeklärte Zahlungen, fehlende Belege und offene Verpflichtungen erkennen
- spätere Erweiterbarkeit in Richtung ERP, CRM, Inventar und Projektkostenrechnung vorbereiten

## Technologiestack

- C# / .NET 8
- WinForms Desktop-Anwendung
- SQLite als lokale Datenbank
- lokale, inhaltsadressierte Dokumentenablage
- modulare Schichtenarchitektur
- xUnit Tests

## Repository-Struktur

```text
docs/
  product/          Lastenheft, Pflichtenheft, fachliche Projektbeschreibung
  architecture/     Architektur, Modulstruktur, technische Entscheidungen
  data-model/       Datenmodell, Tabellenentwurf, Migrationen
  security/         Sicherheitskonzept, Audit, Backup, Datenschutz
  roadmap/          Phasenplan und Ausbaustufen
  decisions/        Architecture Decision Records

src/
  Sasd.FinanceControl.App/
  Sasd.FinanceControl.Domain/
  Sasd.FinanceControl.Application/
  Sasd.FinanceControl.Infrastructure/
  Sasd.FinanceControl.Import/
  Sasd.FinanceControl.Export/

tests/
  Sasd.FinanceControl.App.Tests/
  Sasd.FinanceControl.Domain.Tests/
  Sasd.FinanceControl.Application.Tests/
  Sasd.FinanceControl.Infrastructure.Tests/
  Sasd.FinanceControl.Import.Tests/
  Sasd.FinanceControl.Architecture.Tests/
```

## Wichtige Abgrenzung

Dieses Projekt dient zunächst der internen Kontrolle und Dokumentation. Steuerliche und buchhalterische Verarbeitung bleibt außerhalb des Systems und muss mit Steuerberater oder Buchhaltungsstelle abgestimmt werden.

## Aktueller Entwicklungsstand

Milestone 13 erweitert die vorhandene Rechnungsverwaltung um einen kontrollierten
**CSV-Import für Rechnungspositionen** und räumt zwei im praktischen Windows-Lauf
sichtbare Qualitätsprobleme auf:

- CSV-Positionen werden zunächst ausschließlich als Vorschau geparst.
- Deutsche und englische Spaltenbezeichnungen sowie Semikolon, Komma und Tabulator
  werden unterstützt.
- Fehlerhafte Datenzeilen blockieren den Gesamtimport und nennen die Quellzeile.
- Netto-, Steuer- und Bruttowerte verwenden dieselbe Domainlogik wie manuell
  erfasste Rechnungspositionen.
- Bestätigte CSV-Quelldateien werden nach erfolgreichem Rechnungsspeichern im
  vorhandenen Dokumentenarchiv gesichert und mit Rechnung/Lieferant verknüpft.
- Die Lieferantenansicht prüft einen frisch gespeicherten Lieferanten per ID-Read-back
  und setzt einen Suchfilter zurück, wenn dieser den Datensatz nur ausblendet.
- Der Asset-Editor ist lesbar formatiert; die M12-Nullable-Warnungen `CS8600` und
  `CS8602` werden durch saubere Typprüfung beseitigt statt unterdrückt.
- Es ist keine neue SQLite-Migration erforderlich; Schema-Version 9 bleibt aktuell.

## Fachliche Berichtsbasis

```text
Bankkonto / Kontoauszug
        ↓
  Banktransaktion ──────────────→ Cashflow
        ↓                              ↓
Zahlungszuordnung               Lieferant / Kategorie
        ↓
Rechnungs-Zahlungsallokation
        ↓
     Rechnung
        ↓
 Rechnungsposition
        ↓
Projekt / Kostenstelle
```

Die unterschiedlichen Auswertungsbasen werden in der Oberfläche ausdrücklich getrennt. Insbesondere sind Projekt- und Kostenstellenwerte parallele Dimensionen und dürfen nicht miteinander addiert werden.

## Nächste mögliche Ausbaustufen

- konfigurierbare Bankimport-Profile und weitere Bankformate
- E-Rechnung/PDF-Metadatenimport nach eigener Format- und Sicherheitsentscheidung
- Audit- und Compliance-Ausbau
- Reporting-Export und spätere externe Buchhaltungs-/DATEV-Schnittstellen

## Milestone 12 – Assets

Operatives Asset- und Betriebsmittelregister mit stabiler Herkunft aus
Asset-Kandidaten der Beschaffung.

## Milestone 13 – Erweiterte Rechnungsimporte I

Kontrollierter CSV-Positionsimport mit Vorschau, Quellzeilen-Diagnostik und
Archivierung der bestätigten Importquelle.

## Milestone 13 Hardening 1 – UI-Zustand und Async-Races

Vor dem nächsten fachlichen Ausbau wird der aktuelle Stand technisch gehärtet:

- `EditorSession` bleibt die autoritative Entscheidung für Create/Edit.
- `AsyncRequestGate` etabliert ein wiederverwendbares `latest request wins`-Muster.
- Assets, Lieferanten und Verträge verwerfen beziehungsweise canceln veraltete
  asynchrone Selection-Loads.
- Ein Regressionstest bildet die ursprüngliche Ereignisfolge
  `SelectionChanged -> Neu -> verspäteter Load -> Save` explizit nach.
- GitHub Actions baut Release mit `-warnaserror`, damit neue Compilerwarnungen
  nicht unbemerkt in `main` gelangen.

Die größeren Persistenz-Härtungen (Dokument-Import-Recovery und
Migrations-Checksums) folgen bewusst als eigener technischer Block.

## Manuelle Kontoauszugserfassung

Im Banking-Arbeitsbereich kann für genau ein ausgewähltes Bankkonto ein kompletter
Kontoauszug über **„Manuell erfassen …“** erfasst und abgeschlossen werden. Der
Dialog zeigt laufende Soll-/Haben-Summen, die Nettoveränderung und bei vorhandenem
Anfangssaldo den erwarteten Endsaldo. Bis zum Abschluss bleiben alle Eingaben rein
transient.

Beim Abschluss validiert die Anwendung Zeitraum, Buchungen und Salden, erzeugt eine
deterministische CSV-Nachweisdatei, prüft diese erneut mit dem normalen Banking-
Parser und archiviert sie ausdrücklich als erzeugten manuellen Nachweis. Anschließend
gelten dieselben Dubletten- und Unveränderlichkeitsregeln wie für importierte
Kontoauszüge.
