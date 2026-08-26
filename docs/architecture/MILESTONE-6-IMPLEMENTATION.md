# SASD Finance Control – Milestone 6 Implementation

## Ziel

Milestone 6 ergänzt eine eigenständige Fachdomäne für **Verträge und Abonnements**.

Der zentrale Finanzgrundsatz bleibt unverändert:

> Der Kontoauszug ist der Single Point of Truth für tatsächlich geflossene Zahlungen.

Verträge beschreiben Verpflichtungen, Fristen und erwartete Geldflüsse. Eine erwartete Vertragszahlung ist daher eine **Projektion**, keine tatsächliche Zahlung und keine Buchung.

## Implementierte Funktionen

- Vertrag/Abonnement anlegen und bearbeiten
- automatisch vergebene SASD-Vertragsnummern `CON-000001`, `CON-000002`, ...
- Lieferantenbezug mit referenzieller Integrität
- Vertragstitel und frei pflegbarer Vertragstyp
- externe Vertrags-/Kundennummer
- Lebenszyklusstatus:
  - `Draft`
  - `Active`
  - `NoticeGiven`
  - `Ended`
- Vertragsbeginn und optionales Vertragsende
- nächste konkrete Kündigungsfrist
- Kündigungsfrist in Kalendertagen
- automatische Verlängerung und Verlängerungsdauer in Monaten
- erwarteter Einzelbetrag und Währung
- Zahlungsrhythmen:
  - keine feste Zahlung
  - einmalig
  - monatlich
  - vierteljährlich
  - halbjährlich
  - jährlich
- erwartete Zahlungen als berechnete 24-Monats-Vorschau in der UI
- vorhandene Archivdokumente append-only mit Verträgen verknüpfen
- Suche und Statusfilter
- beendete Verträge standardmäßig ausblendbar

## Warum erwartete Zahlungen noch nicht persistiert werden

Eine Vertragsregel ist eine Prognose. Sie kann sich durch Preisänderungen, Nachträge, Gutschriften, Sonderzahlungen oder eine Kündigung ändern. Würden wir für Jahre im Voraus einzelne pseudo-buchhalterische Zahlungssätze persistieren, müssten diese später korrigiert oder gelöscht werden und könnten fälschlich wie Tatsachen wirken.

Milestone 6 speichert daher **die Regel** am Vertrag und berechnet daraus deterministisch `ExpectedContractPayment`-Projektionen. Tatsächliche Zahlung bleibt ausschließlich die importierte `BankTransaction`.

Ein späterer Abgleich kann echte Rechnungen, Vertragsverpflichtungen und Banktransaktionen explizit verknüpfen.

## Monatsanker ohne Datumsdrift

Wiederkehrende Termine werden immer vom ersten Zahlungsdatum aus berechnet, nicht vom zuletzt berechneten Termin.

Beispiel mit Monatsanker 31. Januar 2028:

- 31.01.2028
- 29.02.2028
- 31.03.2028

Damit entsteht nicht versehentlich `29.03.` durch fortlaufendes Addieren ab Februar.

## Vertragsfristen

Milestone 6 speichert bewusst eine optionale **nächste konkrete Kündigungsfrist** zusätzlich zur Kündigungsdauer.

Das ist absichtlich kein rein mathematisch abgeleitetes Feld: reale Vertragsklauseln enthalten Mindestlaufzeiten, Stichtage, Verlängerungen, Sonderkündigungen oder Formulierungen, die nicht zuverlässig mit einer einzigen Formel beschrieben werden können.

## Dokumente

Die bestehende `document_links`-Struktur aus Milestone 3 wird jetzt erstmals für `DocumentLinkTargetType.Contract` aktiv verwendet.

- Archivbytes werden nicht kopiert.
- SHA-256 und Archivpfad ändern sich nicht.
- Ein Link ist append-only und durch den bestehenden Unique-Constraint gegen Dubletten geschützt.
- `IDocumentRepository.GetLinksByTargetAsync(...)` ermöglicht das Auflösen aller Dokumente eines Vertrages.

## Lieferantenregeln

- neue Verträge benötigen einen aktiven Lieferanten
- Umhängen eines bestehenden Vertrages auf einen anderen Lieferanten erfordert ebenfalls einen aktiven Lieferanten
- wurde ein Lieferant später deaktiviert, darf ein historischer Vertrag weiterhin bearbeitet werden, solange der Lieferantenbezug nicht verändert wird

Damit bleiben Historie und Stammdaten-Lebenszyklus kompatibel.

## Persistenz

Migration 5 erzeugt `contracts`.

Wichtige Schutzmaßnahmen:

- Fremdschlüssel zu `suppliers`
- eindeutige `contract_number`
- CHECK-Constraints für Status, Zahlungsrhythmus, Verlängerung und Datumslogik
- `trg_contracts_no_delete`: Verträge werden nicht physisch gelöscht
- `trg_contracts_identity`: technische ID, Vertragsnummer und Erstellungszeitpunkt bleiben unveränderlich

Ein Vertrag wird beendet, nicht gelöscht.

## UI

Der bisherige Platzhalter **Verträge & Abos** ist jetzt eine echte Arbeitsoberfläche.

Enthalten sind:

- Vertragssuche
- Statusfilter
- Ein-/Ausblenden beendeter Verträge
- Vertragsliste mit Lieferant, Status und Kündigungsfrist
- vollständiger Editor
- Tab für erwartete Zahlungen
- Tab für verknüpfte Dokumente
- Archivdokument-Auswahldialog

## Laufzeitstabilisierung der bestehenden Oberfläche

Zusätzlich wurde ein WinForms-Konstruktionsproblem in den Stammdatenansichten korrigiert.

`SplitContainer` validiert `SplitterDistance`, `Panel1MinSize` und `Panel2MinSize` bereits während der Konstruktion. Die bisherigen Views setzten große Splitterwerte, während der Control noch seine sehr kleine Standardgröße hatte. Je nach WinForms-/DPI-/Laufzeitkonstellation kann dadurch beim Öffnen der Seite `ArgumentOutOfRangeException` entstehen und der globale Fehlerdialog erscheinen.

Die SplitContainer für:

- Lieferanten
- Kategorien
- Bankkonten (und damit Banking)

bekommen jetzt vor der Splitterkonfiguration eine realistische Konstruktionsgröße. Die eigentliche Darstellung bleibt danach weiterhin `DockStyle.Fill`.

Diese Änderung adressiert den vom Anwender gemeldeten Laufzeitfehler beim Öffnen dieser Seiten. Der echte Anwendertest bleibt maßgeblich, da in der Erzeugungsumgebung kein Windows/.NET-Runtime-Test möglich ist.

## Noch bewusst nicht enthalten

- Rechnungen und Rechnungspositionen
- Projekt-/Kostenstellen-Allokationen
- persistierter Zahlung ↔ Vertrag-Abgleich
- automatische Zuordnung von Bankbewegungen zu Verträgen
- Preisversionshistorie/Nachträge als eigene Entitäten
- OCR/Vertragsanalyse

Diese Punkte werden nicht durch generische Placeholder-IDs vorweggenommen.
