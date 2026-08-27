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

Milestone 10 ergänzt **Berichte und Monatskontrolle**:

- Ein Kalender-Monat kann als konsistente Berichtssicht ausgewählt werden.
- Bankein- und -ausgänge werden exakt je Währung verdichtet.
- Offene und überfällige Eingangsrechnungen werden aus Rechnungsbeträgen und aktiven Zahlungsallokationen abgeleitet.
- Ungeklärte Bankbewegungen werden als Arbeitsvorrat sichtbar.
- Wiederkehrende Vertragszahlungen werden auf monatliche und jährliche Vergleichswerte normalisiert.
- Kündigungsfristen des ausgewählten Monats werden gemeinsam angezeigt.
- Kosten nach Lieferant und Kategorie basieren auf tatsächlichen Bankabflüssen.
- Kosten nach Projekt und Kostenstelle basieren auf zugeordneten Netto-Rechnungspositionen.
- Nicht vollständig zugeordnete Rechnungspositionen werden in der Monatskontrolle erkannt.
- Mehrere Währungen werden bewusst **nicht** ohne belastbare Wechselkursquelle zu einer Gesamtsumme addiert.
- Das Reporting ist rein lesend und verändert keine Bank-, Rechnungs-, Vertrags- oder Allokationsdaten.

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

- Einstellungen mit eigener Benutzeroberfläche
- Asset-Management aus Bestellpositions-Kandidaten
- erweiterte Bank-/Rechnungsimporte
- Audit- und Compliance-Ausbau
- Reporting-Export und spätere externe Buchhaltungs-/DATEV-Schnittstellen
