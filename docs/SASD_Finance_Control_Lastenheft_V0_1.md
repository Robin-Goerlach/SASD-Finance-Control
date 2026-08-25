# Lastenheft  
# SASD Finance Control  
## Strategisches Fachkonzept für eine interne SASD-GmbH Finanz- und Verwaltungsplattform

**Dokumenttyp:** Lastenheft  
**Version:** 0.1  
**Status:** Strategischer Entwurf  
**Projektname:** SASD Finance Control  
**Erstellt für:** SASD-GmbH – Scientific and Software Development

---

# 1. Einleitung

## 1.1 Ausgangssituation

Die SASD-GmbH benötigt eine zentrale Anwendung zur Verwaltung geschäftlicher Geldflüsse, Verträge, Abonnements, Bestellungen, Rechnungen, Belege und Lieferanten.

Die bisherige Situation ist geprägt durch:

- verteilte Informationen
- Dokumente in unterschiedlichen Verzeichnissen
- fehlende zentrale Übersicht über laufende Verpflichtungen
- eingeschränkte Transparenz über monatliche Fixkosten
- fehlende strukturierte Zuordnung von Kontoauszügen zu Verträgen, Bestellungen und Rechnungen
- starke Abhängigkeit von externer Buchhaltungssoftware
- fehlende technische Grundlage für spätere ERP-nahe Erweiterungen

Die SASD-GmbH besitzt keine Barkasse.  
Alle geschäftlichen Geldbewegungen laufen über Bankkonten.

Daraus ergibt sich folgende Grundannahme:

> Der Kontoauszug bildet die primäre Wahrheit über tatsächlich geflossene Zahlungen.

---

# 2. Projektziel

## 2.1 Hauptziel

Das Projekt soll eine interne Plattform schaffen, welche die fachliche und organisatorische Wahrheit hinter den Geldbewegungen der SASD-GmbH verwaltet.

Das System soll insbesondere:

- Geldbewegungen nachvollziehbar machen
- Verträge und Verpflichtungen sichtbar machen
- wiederkehrende Kosten kontrollierbar machen
- Lieferantenbeziehungen strukturieren
- Rechnungen und Belege nachvollziehbar verwalten
- Risiken frühzeitig sichtbar machen
- Entscheidungsgrundlagen liefern
- eine stabile technische Grundlage für spätere Erweiterungen schaffen

---

# 3. Strategische Zielsetzung

## 3.1 Langfristige Zielrichtung

Das System soll langfristig die Grundlage für ein mögliches SASD-Verwaltungsökosystem bilden.

Mögliche spätere Erweiterungen:

- ERP-nahe Funktionen
- CRM-Funktionen
- Inventarverwaltung
- Lagerverwaltung
- Projektkostenrechnung
- Asset-Management
- Budgetplanung
- DATEV-nahe Exporte
- Kundenverwaltung
- Angebotsverwaltung
- Beschaffungssysteme
- Geräteverwaltung
- Projekt- und Forschungsverwaltung

---

# 4. Projektabgrenzung

## 4.1 Nichtziel des Projekts

Das System soll in der ersten Ausbaustufe ausdrücklich NICHT sein:

- vollständige Buchhaltungssoftware
- Ersatz für DATEV
- Ersatz für Lexware
- vollständiges ERP-System
- vollständiges CRM-System
- Lohnbuchhaltung
- Bilanzierungssoftware
- Jahresabschlusssystem
- Steuerberechnungssoftware
- Warenwirtschaft
- Bankingsoftware mit Zahlungsfreigaben

---

# 5. Fachliche Leitprinzipien

## 5.1 Kontoauszug als Wahrheit

Importierte Bankdaten gelten als unveränderliche Primärquelle.

## 5.2 Nachvollziehbarkeit vor Komfort

Das System soll prüfbar und nachvollziehbar arbeiten.

## 5.3 Erweiterbarkeit vor Schnelllösung

Die Architektur muss spätere Erweiterungen ermöglichen.

## 5.4 Kleine, robuste Kernversion

Version 1 soll bewusst klein bleiben, aber stabil und fachlich korrekt sein.

## 5.5 Fachliche Transparenz

Das System soll erklären können:

- warum Geld geflossen ist
- an wen Geld geflossen ist
- welche Verpflichtung dahintersteht
- welche Belege existieren
- welche Risiken bestehen

---

# 6. Fachlicher Nutzen

## 6.1 Transparenz

Das System soll Transparenz schaffen über:

- laufende Verpflichtungen
- wiederkehrende Kosten
- monatliche Fixkosten
- Lieferantenabhängigkeiten
- offene Rechnungen
- unklare Zahlungen
- kritische Verträge
- Kündigungsfristen

---

## 6.2 Kontrolle

Das System soll helfen:

- doppelte Zahlungen zu erkennen
- unerwartete Abbuchungen zu erkennen
- fehlende Belege zu identifizieren
- Preissteigerungen sichtbar zu machen
- Risiken frühzeitig zu erkennen

---

## 6.3 Wissenssicherung

Das System soll organisatorisches Wissen dauerhaft sichern.

Beispiele:

- Warum wurde etwas gekauft?
- Welche Hardware wurde bestellt?
- Welche Verträge existieren?
- Welche Anbieter werden genutzt?
- Welche Kosten sind verpflichtend?

---

# 7. Zielgruppen

## 7.1 Primäre Zielgruppe

- Geschäftsführung der SASD-GmbH

## 7.2 Sekundäre Zielgruppen

Später möglich:

- Buchhaltung
- Assistenz
- Projektmanagement
- Einkauf
- externe Steuerberater
- Administratoren

---

# 8. Kernmodule

## 8.1 Lieferantenverwaltung

Verwaltung aller Geschäftspartner.

### Beispiele

- Telekommunikationsanbieter
- Hostinganbieter
- Hardwarelieferanten
- Softwareanbieter
- Vermieter
- Versicherungen
- Steuerberater
- Buchhändler

---

## 8.2 Bankkonten und Kontoauszüge

Verwaltung der geschäftlichen Bankkonten und Kontoauszüge.

### Anforderungen

- Importierbarkeit
- Prüfbarkeit
- Unveränderbarkeit
- Dublettenerkennung

---

## 8.3 Banktransaktionen

Verwaltung einzelner Geldbewegungen.

### Anforderungen

- Suche
- Filterung
- Zuordnung
- Kategorisierung
- Kommentierung
- Prüfstatus

---

## 8.4 Verträge und Abonnements

Verwaltung wiederkehrender Verpflichtungen.

### Beispiele

- Miete
- Internet
- Telefon
- Hosting
- Domains
- Versicherungen
- Software-Abos

### Anforderungen

- Fristen
- Kündigungsinformationen
- erwartete Zahlungen
- Preisentwicklung

---

## 8.5 Bestellungen

Dokumentation geplanter und erfolgter Beschaffungen.

### Beispiele

- Bücher
- Monitore
- Router
- Kabel
- PC-Komponenten
- Softwarelizenzen

---

## 8.6 Rechnungen und Belege

Verwaltung fachlicher Nachweise.

### Anforderungen

- revisionsnahe Speicherung
- Verknüpfung mit Zahlungen
- Verknüpfung mit Lieferanten
- Verknüpfung mit Verträgen
- Verknüpfung mit Bestellungen

---

## 8.7 Berichte und Auswertungen

Bereitstellung fachlicher Übersichten.

### Wichtige Managementfrage

> Was kostet die SASD-GmbH monatlich, selbst wenn kein Auftrag eingeht?

---

# 9. Nichtfunktionale Anforderungen

## 9.1 Stabilität

Das System muss stabil und robust arbeiten.

## 9.2 Wartbarkeit

Die Architektur muss langfristig wartbar bleiben.

## 9.3 Erweiterbarkeit

Neue Module müssen später integrierbar sein.

## 9.4 Nachvollziehbarkeit

Änderungen müssen protokollierbar sein.

## 9.5 Datensicherheit

Geschäftsdaten müssen geschützt gespeichert werden.

## 9.6 Testbarkeit

Geschäftslogik muss testbar sein.

---

# 10. Sicherheitsanforderungen

## 10.1 Grundanforderungen

Das System muss:

- Originaldaten unverändert speichern
- Hashwerte bilden
- Dokumente nachvollziehbar speichern
- Änderungen protokollieren
- Backups ermöglichen
- Datenverluste minimieren

---

## 10.2 Sensible Daten

Das System verarbeitet sensible Geschäftsdaten.

Deshalb müssen berücksichtigt werden:

- Datenschutz
- Zugriffsschutz
- sichere Datenspeicherung
- Backupstrategien
- spätere Verschlüsselbarkeit

---

# 11. Dokumentenmanagement

## 11.1 Grundsatz

Belege und Dokumente sind integraler Bestandteil des Systems.

## 11.2 Dokumenttypen

- Rechnungen
- Verträge
- Kontoauszüge
- Lieferscheine
- Angebote
- Bestellungen
- Kündigungen
- Garantieunterlagen
- E-Rechnungen

---

# 12. Audit und Nachvollziehbarkeit

Das System soll wichtige Aktionen protokollieren.

Beispiele:

- Import von Kontoauszügen
- Änderung von Lieferanten
- Zuordnung von Zahlungen
- Import von Dokumenten
- Erstellung von Backups

---

# 13. Technische Zielrichtung

## 13.1 Empfohlene V1-Technologie

- C#
- .NET 8 oder neuer
- Desktopanwendung
- SQLite
- lokale Dokumentenablage
- modulare Architektur

---

## 13.2 Zielarchitektur

Die Architektur soll fachlich getrennte Module besitzen.

### Beispielbereiche

- Finance
- Contracts
- Procurement
- Documents
- Reporting
- Audit

---

# 14. Benutzeroberfläche

## 14.1 Zielsetzung

Die Oberfläche soll:

- ruhig
- verständlich
- sachlich
- effizient
- nachvollziehbar

sein.

---

## 14.2 Erwartete Bedienkonzepte

- Suchfunktionen
- Filter
- Tabellenansichten
- Detailansichten
- Kontextmenüs
- Doppelklick-Aktionen
- Statusanzeigen
- Warnhinweise

---

# 15. Datenhaltung

## 15.1 V1

- SQLite-Datenbank
- lokale Dokumentenablage
- ZIP-Backups
- JSON-Konfiguration

---

## 15.2 Spätere Optionen

- PostgreSQL
- MariaDB
- MS SQL Server
- REST-API
- Mehrbenutzerbetrieb
- Serverbetrieb

---

# 16. Integrationsmöglichkeiten

## 16.1 Spätere Integration mit anderen SASD-Projekten

Mögliche spätere Integration mit:

- SASD Secret Manager
- SASD Prompt Manager
- SASD Dashboard
- SASD Geräteverwaltung
- SASD Forschungsplattformen

---

# 17. Risiken

## 17.1 Projektrisiken

### Risiko: Projekt wird zu groß

Gegenmaßnahme:
- MVP klar begrenzen

### Risiko: Fachliche Komplexität

Gegenmaßnahme:
- klare Domänentrennung

### Risiko: Fehlende Belege

Gegenmaßnahme:
- Prüfmechanismen

### Risiko: Datenverlust

Gegenmaßnahme:
- Backups ab Projektbeginn

### Risiko: Fehlende Erweiterbarkeit

Gegenmaßnahme:
- modulare Architektur

---

# 18. MVP-Strategie

## 18.1 Ziel

Die erste Version soll:

- klein
- stabil
- nachvollziehbar
- prüfbar
- erweiterbar

sein.

---

## 18.2 MVP-Schwerpunkte

- Lieferanten
- Dokumente
- Kontoauszüge
- Transaktionen
- Verträge
- Rechnungen
- einfache Berichte

---

# 19. Erwarteter Nutzen für die SASD-GmbH

## 19.1 Organisatorischer Nutzen

- bessere Übersicht
- weniger Wissensverlust
- bessere Nachvollziehbarkeit
- strukturierte Dokumentation

---

## 19.2 Wirtschaftlicher Nutzen

- Kontrolle laufender Kosten
- Vermeidung unnötiger Ausgaben
- frühzeitige Risikoerkennung
- bessere Entscheidungsgrundlagen

---

## 19.3 Strategischer Nutzen

- Grundlage für spätere ERP-nahe Systeme
- Vorbereitung auf Wachstum
- bessere interne Strukturierung
- Wiederverwendbarkeit von Architekturprinzipien

---

# 20. Abschlussbemerkung

Das Projekt soll bewusst nicht mit maximaler Funktionsmenge beginnen.

Die wichtigste Anforderung ist:

> Eine kleine, vertrauenswürdige, nachvollziehbare und erweiterbare Grundlage schaffen.

Lieber eine kleinere Architektur mit hoher Qualität und langfristiger Wartbarkeit als ein großes, unübersichtliches System mit fachlichen und technischen Risiken.
