# Pflichtenheft  
## SASD Finance Control  
**Arbeitsname:** SASD Finance Control  
**Zweck:** Verwaltung und Kontrolle von SASD-Geldflüssen, Verträgen, Abos, Bestellungen, Lieferanten, Rechnungen und Belegen  
**Status:** Entwurf V0.1  
**Zielsystem:** Interne SASD-GmbH-Verwaltungsanwendung

---

## 1. Ziel des Systems

Die Anwendung soll der SASD-GmbH helfen, ihre geschäftlichen Geldflüsse nachvollziehbar, prüfbar und übersichtlich zu verwalten.

Der zentrale Grundsatz lautet:

> Der Kontoauszug ist der Single Point of Truth für tatsächlich geflossene Zahlungen.

Die Anwendung ersetzt in der ersten Ausbaustufe keine vollständige Buchhaltung, kein ERP-System, kein CRM und keine Lagerverwaltung. Sie schafft aber eine solide, erweiterbare Grundlage, damit spätere Module wie Buchhaltungsunterstützung, Kundenverwaltung, Lagerverwaltung oder Projektkostenrechnung sauber ergänzt werden können.

---

## 2. Abgrenzung

### 2.1 Das System ist in V1

Eine interne Verwaltungssoftware für:

- Bankkonten
- Kontoauszüge
- Banktransaktionen
- Lieferanten
- Verträge
- Abonnements
- Bestellungen
- Rechnungen
- Belege
- Zahlungszuordnungen
- Fristen
- Fixkosten
- einfache Auswertungen
- Vorbereitung von Unterlagen für Steuerberater oder Buchhaltung

### 2.2 Das System ist in V1 nicht

Kein Ersatz für:

- Lexware
- DATEV
- sevDesk
- ERP-Systeme
- CRM-Systeme
- Warenwirtschaft
- Lagerverwaltung
- Lohnbuchhaltung
- vollständige doppelte Buchführung
- Jahresabschluss
- Umsatzsteuer-Voranmeldung
- Bankprogramm mit Zahlungsfreigabe

---

## 3. Leitprinzipien

1. Kontoauszug bleibt unverändert  
2. Anreicherungen getrennt speichern  
3. Nachvollziehbarkeit vor Komfort  
4. Klein starten, sauber erweitern  
5. Belege gehören zur Zahlung  
6. Verträge erzeugen erwartete Zahlungen  
7. Lieferanten sind zentrale Stammdaten

---

## 4. Systemmodule

### 4.1 Stammdatenmodul

#### Funktionen

- Lieferantenverwaltung
- Bankkontenverwaltung
- Kategorienverwaltung
- Zahlungsarten
- Vertragsarten
- Dokumenttypen
- Kostenarten

---

### 4.2 Lieferantenverwaltung

#### Pflichtdaten

- Lieferantenname
- rechtlicher Name
- Lieferantentyp
- Adresse
- E-Mail
- Telefon
- Website
- Ansprechpartner
- Umsatzsteuer-ID
- Standard-Zahlungsziel
- Standard-Kategorie
- Notizen
- Aktiv/Inaktiv-Status

---

### 4.3 Bankkontenverwaltung

#### Pflichtdaten

- Kontobezeichnung
- Bankname
- IBAN
- BIC
- Währung
- Startsaldo
- Aktiv/Inaktiv

---

### 4.4 Kontoauszugsmodul

#### Funktionen

- Kontoauszüge importieren
- Originaldatei speichern
- Hashwert bilden
- Auszugsdaten erfassen
- Dubletten erkennen

#### Unterstützte Importarten V1

- CSV
- manuelle strukturierte Erfassung

---

### 4.5 Banktransaktionsmodul

#### Pflichtdaten

- Buchungsdatum
- Wertstellungsdatum
- Betrag
- Soll/Haben
- Währung
- Originaltext
- Zahlungspartner
- Referenzen
- Transaktionshash

#### Pflichtfunktionen

- suchen
- filtern
- kategorisieren
- Lieferanten zuordnen
- Rechnungen zuordnen
- Verträge zuordnen
- ungeklärte Zahlungen anzeigen

---

### 4.6 Vertrags- und Aboverwaltung

#### Beispiele

- Miete
- Telefon
- Internet
- Hosting
- Domains
- Software-Abos
- Versicherungen

#### Pflichtfunktionen

- Verträge anlegen
- Fristen erfassen
- erwartete Zahlungen erzeugen
- Preisabweichungen erkennen
- Kündigungsfristen anzeigen

---

### 4.7 Bestellverwaltung

#### Beispiele

- Bücher
- Hardware
- Kabel
- Monitore
- Router
- Software

#### Pflichtfunktionen

- Bestellung anlegen
- Positionen erfassen
- Status verwalten
- geschäftlichen Zweck dokumentieren

---

### 4.8 Rechnungsverwaltung

#### Pflichtfunktionen

- Rechnungen erfassen
- Dokumente verknüpfen
- Rechnungen Lieferanten zuordnen
- Zahlungen zuordnen
- offene Rechnungen anzeigen

---

### 4.9 Dokumenten- und Belegarchiv

#### Pflichtfunktionen

- Dokumente importieren
- Dokumente hashen
- Dokumente kategorisieren
- Dokumente verknüpfen
- Dokumente öffnen
- Dokumente revisionsnah speichern

---

### 4.10 Zahlungszuordnung

#### Pflichtfunktionen

- Zahlung ↔ Rechnung
- Zahlung ↔ Vertrag
- Zahlung ↔ Lieferant
- Zahlung ↔ Bestellung

#### Prüfungen

- Zahlung ohne Beleg
- Rechnung ohne Zahlung
- doppelte Zahlung
- unerwartete Zahlung

---

### 4.11 Kategorien und Kostenarten

#### Beispielkategorien

- Miete
- Telekommunikation
- Hosting
- Hardware
- Software
- Fachliteratur
- Versicherung
- Steuerberatung

---

### 4.12 Berichte und Übersichten

#### Pflichtberichte

- ungeklärte Transaktionen
- offene Rechnungen
- monatliche Fixkosten
- aktive Verträge
- nächste Kündigungsfristen
- Ausgaben nach Lieferant
- Ausgaben nach Kategorie
- erwartete Zahlungen

---

## 5. Zielarchitektur

### Projektstruktur

```text
Sasd.FinanceControl.sln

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

docs/
  010_Lastenheft.md
  020_Pflichtenheft.md
  030_Domain_Model.md
  040_Data_Model.md
  050_Workflows.md
  060_Security_Concept.md
```

---

## 6. Erweiterbare Module

### Spätere ERP-nahe Erweiterungen

- CRM
- Inventarverwaltung
- Lagerverwaltung
- Projektkostenrechnung
- DATEV-Export
- Kundenverwaltung
- Angebotsverwaltung
- Geräteverwaltung
- Projektbudgetierung

---

## 7. Datenhaltung

### V1

- SQLite
- lokale Dokumentenablage
- JSON-Konfiguration
- Backup-ZIP-Dateien

### Später

- PostgreSQL
- MariaDB
- MS SQL Server
- REST-API
- Mehrbenutzerbetrieb

---

## 8. Sicherheitsanforderungen

### Pflichtanforderungen

- Originaldaten unverändert speichern
- Hashwerte erzeugen
- Änderungen protokollieren
- Backups ermöglichen
- keine Klartext-Passwörter
- keine stillen Löschungen

---

## 9. Audit-Trail

### Zu protokollierende Aktionen

- Lieferant angelegt/geändert
- Vertrag angelegt/geändert
- Rechnung angelegt/geändert
- Dokument importiert
- Kontoauszug importiert
- Transaktion zugeordnet
- Backup erstellt

---

## 10. Monatsabschluss

### Prüfungen

- Sind alle Kontoauszüge importiert?
- Gibt es ungeklärte Zahlungen?
- Gibt es Zahlungen ohne Beleg?
- Gibt es doppelte Zahlungen?
- Sind Kündigungsfristen offen?
- Wurde ein Backup erstellt?

---

## 11. Technologievorschlag

### Empfohlener Stack

- C#
- .NET 8 oder .NET 9
- WinForms oder WPF
- SQLite
- Repository Pattern
- xUnit
- lokales Logging

---

## 12. MVP-Phasenplan

### Phase 0

- Lastenheft
- Pflichtenheft
- Datenmodell
- Sicherheitskonzept

### Phase 1

- Anwendungsschale
- Logging
- Konfiguration

### Phase 2

- Lieferantenverwaltung

### Phase 3

- Dokumentenarchiv

### Phase 4

- Kontoauszüge und Transaktionen

### Phase 5

- Zahlungszuordnung

### Phase 6

- Verträge und Abos

### Phase 7

- Bestellungen und Rechnungen

### Phase 8

- Berichte und Monatskontrolle

---

## 13. Qualitätsanforderungen

Das System muss:

- nachvollziehbar
- robust
- testbar
- dokumentiert
- modular
- erweiterbar
- wartbar

sein.

---

## 14. Risiken

| Risiko | Gegenmaßnahme |
|---|---|
| Projekt wird zu groß | V1 begrenzen |
| Buchhaltung wird versehentlich nachgebaut | klare Abgrenzung |
| Datenverlust | Backups |
| Belege fehlen | Prüfmechanismen |
| Verträge vergessen | Vertragsmodul früh |
| PDF-Import fehlerhaft | CSV zuerst |

---

## 15. Kernentscheidung

SASD Finance Control verwaltet nicht die Buchhaltung selbst, sondern die fachliche Wahrheit hinter den Geldbewegungen.

Die Anwendung beantwortet:

- Wohin floss Geld?
- Warum floss Geld?
- Welche Verpflichtung steckt dahinter?
- Gibt es Nachweise?
- Welche Fixkosten existieren?
- Welche Risiken bestehen?
