# ADR-0002 – Kontoauszug als Single Point of Truth

## Status

Akzeptiert

## Entscheidung

Der Kontoauszug ist die Primärquelle für tatsächlich geflossene Zahlungen.

## Begründung

Die SASD-GmbH besitzt keine Barkasse. Tatsächliche Geldbewegungen werden daher über Bankkonten nachgewiesen.

## Konsequenzen

- importierte Bankdaten werden nicht überschrieben
- fachliche Anreicherungen werden separat gespeichert
- Dublettenprüfung über Hashwerte
- Kontoauszug-Originale werden archiviert
