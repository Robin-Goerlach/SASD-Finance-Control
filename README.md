# SASD Finance Control

<p align="center">
  <img src="docs/screenshots/SASD-finance-control-dashboard-overview.png" alt="SASD Finance Control Dashboard" width="100%">
</p>

<p align="center">
  <strong>Interne Finanz- und Verwaltungsplattform der SASD-GmbH</strong>
</p>

<p align="center">
  Kontrolle von Banktransaktionen, Verträgen, Rechnungen, Lieferanten und Dokumenten –
  mit Fokus auf Nachvollziehbarkeit, Stabilität und Erweiterbarkeit.
</p>

---

# Überblick

**SASD Finance Control** ist eine interne Verwaltungsplattform der SASD-GmbH zur strukturierten Kontrolle und Dokumentation von:

- Bankkonten
- Kontoauszügen
- Banktransaktionen
- Lieferanten
- Verträgen
- Abonnements
- Bestellungen
- Rechnungen
- Belegen
- Zahlungszuordnungen
- Fixkosten
- Fristen
- Berichten

Der zentrale fachliche Grundsatz lautet:

> Der Kontoauszug ist der Single Point of Truth für tatsächlich geflossene Zahlungen.

---

# Projektziel

Das Projekt verfolgt bewusst **nicht** das Ziel, sofort ein vollständiges ERP- oder Buchhaltungssystem zu ersetzen.

Stattdessen entsteht zunächst eine:

- kleine
- robuste
- nachvollziehbare
- auditierbare
- wartbare

Grundlage für die interne Finanz- und Verwaltungsorganisation der SASD-GmbH.

Langfristig soll das System schrittweise in Richtung:

- ERP
- Vertragsmanagement
- Dokumentenmanagement
- Asset-Management
- Reporting
- CRM-nahe Funktionen

erweiterbar bleiben.

---

# Kernfunktionen (V1)

## Banking

- Import von Kontoauszügen
- CSV-Import
- immutable Banktransaktionen
- Dublettenerkennung
- Zahlungsanalyse

## Lieferanten & Verträge

- Lieferantenverwaltung
- Vertragsverwaltung
- Abonnements
- Kündigungsfristen
- erwartete Zahlungen

## Rechnungen & Dokumente

- Eingangsrechnungen
- Dokumentenarchiv
- SHA256-Dokumenthashes
- revisionsnahe Ablage
- Verknüpfung von Dokumenten mit Vorgängen

## Kontrolle & Transparenz

- offene Rechnungen
- ungeklärte Transaktionen
- Monatskontrollen
- Fixkostenübersichten
- Risiko- und Fristenübersichten

---

# Technologiestack

| Bereich | Technologie |
|---|---|
| Sprache | C# |
| Framework | .NET 8 |
| Plattform | Desktop-Anwendung |
| Datenbank | SQLite |
| Architektur | Schichtenarchitektur |
| Tests | xUnit |
| Logging | strukturiertes Logging |
| Dokumente | lokale revisionsnahe Ablage |

---

# Architektur

Das Projekt verwendet eine klare Schichtenarchitektur:

```text
src/
  Sasd.FinanceControl.App/
  Sasd.FinanceControl.Domain/
  Sasd.FinanceControl.Application/
  Sasd.FinanceControl.Infrastructure/
  Sasd.FinanceControl.Import/
  Sasd.FinanceControl.Export/
```

## Architekturprinzipien

- keine Geschäftslogik im UI
- kleine verständliche Klassen
- immutable Importdaten
- testbare Geschäftslogik
- nachvollziehbare Datenhaltung
- saubere Erweiterbarkeit

---

# Repository-Struktur

```text
docs/
  product/
  architecture/
  data-model/
  security/
  roadmap/
  decisions/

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
```

---

# Sicherheitsgrundsätze

Besonders wichtig:

- keine stillen Löschungen
- keine Manipulation von Importdaten
- revisionsnahe Dokumentenspeicherung
- Auditierbarkeit
- Dokumenthashing
- spätere Backup- und Integritätsprüfungen

---

# Entwicklungsstatus

Aktueller Fokus:

- Architekturgrundlage
- Domainmodell
- Datenmodell
- Build- und Teststruktur
- erste Kernmodule

Die Entwicklung erfolgt bewusst phasenweise und mit Fokus auf Stabilität statt maximaler Featuremenge.

---

# Roadmap (Kurzfassung)

| Phase | Schwerpunkt |
|---|---|
| 1 | Anwendungsschale |
| 2 | Stammdaten |
| 3 | Dokumentenarchiv |
| 4 | Banking |
| 5 | Zahlungszuordnung |
| 6 | Verträge & Abos |
| 7 | Bestellungen |
| 8 | Rechnungen |
| 9 | Monatskontrolle |
| 10 | Reporting |
| 11 | Audit & Sicherheit |
| 12+ | Erweiterte ERP-nahe Funktionen |

---

# Wichtige Abgrenzung

Dieses Projekt ersetzt aktuell:

- keine Steuerberatung
- keine vollständige Finanzbuchhaltung
- keine rechtliche Prüfung

Steuerliche Verarbeitung und Jahresabschluss bleiben zunächst außerhalb des Systems.

---

# Lizenz

Aktuell interne Entwicklung der SASD-GmbH.
Lizenzmodell noch nicht final definiert.
