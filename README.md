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

## Geplanter Technologiestack

- C# / .NET 8
- Desktop-Anwendung, zunächst vorzugsweise WinForms oder WPF
- SQLite als lokale Datenbank
- lokale Dokumentenablage
- modulare Schichtenarchitektur
- xUnit Tests

## Repository-Struktur

```text
docs/
  product/          Lastenheft, Pflichtenheft, fachliche Projektbeschreibung
  architecture/     Architektur, Modulstruktur, technische Entscheidungen
  data-model/       Datenmodell, Tabellenentwurf, spätere Migrationen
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
  Sasd.FinanceControl.Domain.Tests/
  Sasd.FinanceControl.Application.Tests/

scripts/
  Hilfsskripte für Build, Test, Dokumentation und spätere Migrationen
```

## Wichtige Abgrenzung

Dieses Projekt dient zunächst der internen Kontrolle und Dokumentation. Steuerliche und buchhalterische Verarbeitung bleibt zunächst außerhalb des Systems und muss mit Steuerberater oder Buchhaltungsstelle abgestimmt werden.

## Empfohlener nächster Schritt

Milestone 8 verbindet die jetzt vorhandenen Fachobjekte belastbar miteinander:

1. Rechnungen konkreten Banktransaktionen zuordnen
2. Teilzahlungen und Mehrfachzuordnungen unterstützen
3. Verträge mit tatsächlichen Zahlungen abgleichen
4. Rechnungspositionen Projekten und Kostenstellen zuordnen
5. Zahlungsstatus ausschließlich aus diesen Beziehungen ableiten


## Aktueller Entwicklungsstand

Milestone 7 ergänzt Eingangsrechnungen mit stabilen Rechnungspositionen und Dokumentverknüpfungen. Kontoauszüge können neben CSV-Importen nun auch manuell erfasst und anschließend unveränderlich abgeschlossen werden. Der Zahlungsstatus von Rechnungen wird bewusst erst aus dem späteren Abgleich mit Banktransaktionen abgeleitet.
