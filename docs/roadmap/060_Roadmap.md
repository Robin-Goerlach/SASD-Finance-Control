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
- Kontoauszug erfassen/importieren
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

## Phase 7 – Bestellungen und Rechnungen

- Bestellungen erfassen
- Rechnungen erfassen
- Zahlung zuordnen

## Phase 8 – Berichte und Monatskontrolle

- Fixkosten
- offene Rechnungen
- ungeklärte Zahlungen
- Vertragsfristen
