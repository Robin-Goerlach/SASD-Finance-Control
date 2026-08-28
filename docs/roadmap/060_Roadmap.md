# Roadmap – SASD Finance Control

## Phase 0 – Dokumentation und Grundplanung

- Lastenheft
- Pflichtenheft
- Datenmodell
- Architekturübersicht
- Sicherheitskonzept

## Phase 1 – Anwendungsschale

- Solution-Struktur
- Logging
- Konfiguration
- Datenverzeichnis
- Startfenster

## Phase 2 – Lieferantenverwaltung

- Lieferanten anlegen
- bearbeiten
- deaktivieren
- suchen

## Phase 3 – Dokumentenarchiv

- Dokumente importieren
- Hash bilden
- Dokument öffnen
- Dokument verknüpfen

## Phase 4 – Bankkonten und Kontoauszüge

- Bankkonto anlegen
- Kontoauszug per CSV importieren
- Kontoauszug alternativ manuell erfassen
- manuelle Erfassung bis zum Abschluss editierbar halten
- nach Abschluss auch manuell erfasste Daten unveränderlich behandeln
- Transaktionen speichern
- Dubletten erkennen

## Phase 5 – Zahlungszuordnung

- Lieferanten zuordnen
- Kategorien zuordnen
- Klärungsstatus pflegen (ungeklärt / geklärt / nicht relevant)
- ungeklärte Zahlungen anzeigen
- stabile Zuordnungsschicht für spätere Rechnungs-, Vertrags- und Bestellbezüge schaffen

> Konkrete Rechnungs-, Vertrags- und Bestellreferenzen werden erst ergänzt, sobald die jeweiligen Fachobjekte existieren. So entstehen keine schwach typisierten Platzhalter-IDs.

## Phase 6 – Verträge und Abos

- Verträge und Abonnements anlegen und bearbeiten
- SASD-Vertragsnummern und Lieferantenbezug pflegen
- Laufzeit, Status, Kündigungsfrist und automatische Verlängerung verwalten
- erwartete Zahlungen als nicht-buchhalterische Projektion berechnen
- archivierte Vertragsdokumente append-only verknüpfen

> Erwartete Vertragszahlungen sind Prognosen und keine tatsächlichen Geldbewegungen. Der Kontoauszug bleibt der Single Point of Truth.

## Phase 7 – Eingangsrechnungen

- Eingangsrechnungen anlegen und bearbeiten
- SASD-interne sowie Lieferanten-Rechnungsnummern pflegen
- Rechnungsdatum, Fälligkeit und Leistungszeitraum erfassen
- stabile Rechnungspositionen erfassen
- Netto-, Steuer- und Bruttobeträge deterministisch aus Positionen berechnen
- archivierte Rechnungsdokumente verknüpfen
- Positionen bereits technisch für spätere Projekt-/Kostenstellen-Allokationen stabil identifizieren

> Der Zahlungsstatus wird in Phase 7 bewusst nicht manuell gepflegt. Er wird in Phase 8 aus den Beziehungen zu unveränderlichen Banktransaktionen abgeleitet.

## Phase 8 – Zahlungsabgleich und Kostenallokation

**Stand: in Milestone 8 implementiert.**

- Rechnungen mit konkreten Banktransaktionen verknüpfen
- Teilzahlungen und Mehrfachzuordnungen unterstützen
- Verträge und tatsächliche Zahlungen gegenüberstellen
- Rechnungspositionen Projekten und Kostenstellen zuordnen
- offene, teilbezahlte und bezahlte Beträge aus belastbaren Beziehungen ableiten
- Projekte und Kostenstellen als getrennte Stammdimensionen verwalten
- fehlerhafte Zuordnungen nachvollziehbar stornieren statt löschen

## Phase 9 – Bestellungen

**Stand: in Milestone 9 implementiert.**

- Bestellungen mit stabiler SASD-Bestellnummer erfassen
- Bestellpositionen mit stabilen IDs verwalten
- Lieferanten-, Kategorie- und Geschäftszweckbezug herstellen
- Asset-/Inventar-Kandidaten an Positionen markieren
- archivierte Bestelldokumente verknüpfen
- Bestellung und Lieferantenrechnung typisiert verknüpfen
- Bestellung → Rechnung → Zahlung nachvollziehen, ohne Geldbewegungen doppelt zu verbuchen
- Korrekturen von Rechnungslinks nachvollziehbar stornieren statt löschen

## Phase 10 – Berichte und Monatskontrolle

**Stand: in Milestone 10 implementiert.**

- Fixkosten
- offene Rechnungen
- ungeklärte Zahlungen
- Vertragsfristen
- Kosten nach Lieferant, Kategorie, Projekt und Kostenstelle
- Währungen strikt getrennt ausweisen, solange keine belastbare Wechselkursquelle vorhanden ist
- Monatskontrolle als operatives Review bereitstellen, ohne einen buchhalterischen Periodenabschluss vorzutäuschen

## Phase 11 – Einstellungen und Backup

**Stand: in Milestone 11 implementiert.**

- per-user Betriebseinstellungen über eine echte WinForms-Seite pflegen
- sichere Konfigurationspräzedenz bis zu `appsettings.User.json`
- konsistenten SQLite-Snapshot über die Online Backup API erzeugen
- Dokumentenarchiv und Konfiguration in ZIP-Sicherungen aufnehmen
- Logs optional sichern
- alle Nutzdateien per SHA-256-Manifest verifizieren
- Backup-Retention erst nach erfolgreicher Veröffentlichung anwenden
- Restore bewusst auf einen späteren Offline-/Restart-Workflow verschieben

## Spätere Ausbaustufen

- erweiterte Bankimporte und konfigurierbare Importprofile
- Audit- und Compliance-Ausbau
- ERP-nahe Erweiterungen


## Milestone 12 – Asset Management

**Stand: implementiert.**

- operatives Assetregister
- Herkunft aus Asset-Kandidaten der Bestellungen
- Inventarkennzeichen, Seriennummer, Standort, Verantwortlichkeit und Lebenszyklusstatus
- keine steuerliche Anlagenbuchhaltung

## Milestone 13 – Erweiterte Rechnungsimporte I

**Stand: in Milestone 13 implementiert.**

- Rechnungspositionen aus CSV importieren
- deutsche und englische Spaltenaliasnamen erkennen
- Semikolon-, Komma- und Tabulator-Dateien verarbeiten
- Quote-Regeln und explizite Dezimalnormalisierung unterstützen
- Import vor Persistenz vollständig als Vorschau anzeigen
- fehlerhafte Zeilen mit Quellzeilennummer melden und Teilimporte verhindern
- bestätigte CSV-Quellen nach erfolgreichem Rechnungsspeichern archivieren und verknüpfen
- Lieferantenliste nach dem Speichern per Read-back gegen versteckende Filter absichern
- verbleibende Nullable-Warnungen des M12-Asset-Editors beseitigen

> Die automatische Erkennung kompletter Lieferantenrechnungen (z. B. OCR/PDF,
> E-Rechnung oder DATEV) ist bewusst noch nicht Teil dieses Milestones.

## Milestone 13 Hardening 1 – UI-Zustand und Async-Races

**Stand: technischer Konsolidierungsschritt vor dem nächsten fachlichen Milestone.**

- ursprüngliche `SelectionChanged -> Neu -> verspäteter Load`-Fehlerfolge als Regressionstest festhalten
- `EditorSession` als autoritative Create/Edit-Zustandsquelle beibehalten
- wiederverwendbares `AsyncRequestGate` für ersetzbare UI-Abfragen einführen
- Asset-Detail- und Listenabfragen gegen veraltete asynchrone Ergebnisse absichern
- Lieferanten- und Vertragsauswahl zusätzlich per Cancellation härten
- CI in Release-Konfiguration mit `-warnaserror` ausführen

### Nächster technischer Hardening-Block vor größeren Integrationen

- Pending/Recovery-Zustand für Dokumentarchiv und Datenbankeintrag
- Checksums für veröffentlichte SQLite-Migrationen
- präziseres Mapping von SQLite-Constraint-Fehlern
- Search/Pagination/N+1-Optimierung dort, wo reale Datenmengen es erforderlich machen
- Nummernreservierung fachlich hinsichtlich erlaubter Nummernlücken dokumentieren
