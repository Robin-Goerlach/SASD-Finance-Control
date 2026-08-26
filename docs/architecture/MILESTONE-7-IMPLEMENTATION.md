# Milestone 7 – Implementierungsnotizen

## Ziel

Milestone 7 erweitert SASD Finance Control um drei zusammenhängende Bereiche:

1. robuste Create/Edit-Zustände in bestehenden Master/Detail-Views,
2. manuelle Erfassung und Finalisierung von Kontoauszügen,
3. Eingangsrechnungen mit stabilen Rechnungspositionen und Dokumentverknüpfungen.

Der zentrale fachliche Grundsatz bleibt unverändert:

> Eine Rechnung oder ein Vertrag erklärt eine Verpflichtung. Eine `BankTransaction` beweist den tatsächlichen Geldfluss.

## 1. Expliziter Editorzustand

### Problem

Bei mehreren WinForms-Master/Detail-Seiten wurde bislang implizit aus der aktuellen `DataGridView`-Auswahl abgeleitet, ob `Speichern` ein `INSERT` oder ein `UPDATE` bedeutet. DataBinding und `SelectionChanged` können jedoch nach `Neu` erneut feuern; `ClearSelection()` beseitigt zudem nicht in jedem Zustand die `CurrentRow`.

Das konnte zu folgendem Fehlerbild führen:

```text
Datensatz A auswählen
→ Neu
→ Formular leeren
→ verspätetes SelectionChanged / Reload
→ alte ID wird wieder aktiv
→ Speichern
→ UPDATE A statt INSERT B
```

### Lösung

`EditorSession` führt den Modus explizit:

- `None`
- `Create`
- `Edit`

Die Save-Logik entscheidet ausschließlich über diesen Zustand. Zusätzlich invalidiert eine Generation ältere asynchrone Auswahl-Ladevorgänge.

Betroffene Views:

- `SupplierMasterDataView`
- `CategoryMasterDataView`
- `BankAccountMasterDataView`
- `ContractManagementView`

Beim Start eines neuen Datensatzes werden `CurrentCell` und Grid-Auswahl programmgesteuert geleert, während Auswahlereignisse unterdrückt werden.

## 2. Manuell erfasste Kontoauszüge

### Modell

Milestone 7 führt **keine zweite Bankdatenwelt** ein. Ein manuell erfasster Kontoauszug wird bis zum Abschluss nur im Dialog gehalten. Beim Abschluss:

1. validiert `BankingService` Zeitraum, Buchungen, Richtung und optionale Salden,
2. erzeugt `ManualBankStatementCsvWriter` eine kanonische CSV-Nachweisdatei,
3. der normale `CsvBankStatementFileImporter` liest diese Datei erneut ein,
4. das Dokumentenarchiv archiviert die Nachweisdatei,
5. bestehende Banking-Fingerprints/Dublettenerkennung werden verwendet,
6. `BankStatement` und `BankTransaction` werden über die vorhandenen unveränderlichen Tabellen persistiert.

`BankStatement.ImportSource = "Manual"` macht die Provenienz sichtbar.

### Saldenkontrolle

Wenn Anfangs- und Endsaldo vorhanden sind, gilt vor dem Abschluss:

```text
Endsaldo = Anfangssaldo + Summe(positive/negative Buchungsbeträge)
```

Die Prüfung erfolgt auf zwei Dezimalstellen mit `MidpointRounding.AwayFromZero`.

### Audit-/Provenienzentscheidung

Die generierte CSV ist ausdrücklich **kein Bankoriginal**. Sie ist der unveränderliche Nachweis dessen, was der Anwender in SASD Finance Control finalisiert hat. Quelle und Notiz im Dokumentenarchiv kennzeichnen dies entsprechend.

## 3. Eingangsrechnungen

### Aggregate

`Invoice` enthält:

- stabile technische GUID,
- SASD-Rechnungsnummer `INV-xxxxxx`,
- Lieferant,
- externe Lieferanten-Rechnungsnummer,
- Rechnungsdatum,
- Fälligkeit,
- optionalen Leistungszeitraum,
- fachlichen Status,
- Währung,
- Notizen,
- geordnete `InvoiceLine`-Positionen.

`InvoiceLine` enthält:

- stabile GUID,
- Position,
- Beschreibung,
- Menge,
- optionale Einheit,
- Netto-Einzelpreis,
- USt.-Satz,
- deterministisch berechnete Netto-/Steuer-/Bruttobeträge.

### Rundung

Positionsergebnisse werden auf Cent gerundet. Die Summen einer Rechnung entstehen aus den gerundeten Positionswerten. Damit ist der Rechenweg deterministisch und nachvollziehbar.

### Stable line IDs

Rechnungspositionen erhalten schon jetzt stabile IDs, obwohl Projekt/Kostenstelle erst in Milestone 8 kommt. Dadurch kann später eine Allokation direkt auf eine unveränderliche Positionsidentität zeigen, ohne den Datenbestand nachträglich neu adressieren zu müssen.

Beim Bearbeiten bleiben IDs vorhandener Positionen erhalten; neue Positionen erhalten neue IDs.

### Positions-Reindexing in SQLite

Die Tabelle besitzt `UNIQUE(invoice_id, position)`. Beim Entfernen bzw. späteren Umordnen von Positionen werden daher innerhalb derselben Transaktion:

1. entfernte Zeilen gelöscht,
2. verbleibende Zeilen temporär in einen hohen Positionsbereich verschoben,
3. anschließend auf die endgültigen Positionen geschrieben.

So entstehen keine transienten Unique-Konflikte, wenn z. B. Position 3 zu Position 2 wird.

## 4. Rechnungsstatus vs. Zahlungsstatus

Milestone 7 kennt die fachlichen Rechnungszustände:

- `Draft`
- `Open`
- `Disputed`
- `Cancelled`

Es gibt bewusst kein `Paid`-Flag. `Bezahlt`, `teilbezahlt` und `offen` werden in Milestone 8 aus echten Beziehungen zwischen Rechnungen und unveränderlichen Banktransaktionen abgeleitet.

## 5. Dokumente

Archivdokumente werden über den bereits vorhandenen `DocumentLinkTargetType.Invoice` append-only mit einer Rechnung verbunden. Das Originaldokument wird weder kopiert noch verändert.

## 6. Schichten

### Domain

- `Invoice`
- `InvoiceLine`
- `InvoiceStatus`

### Application

- `IInvoiceRepository`
- `InvoiceModels`
- `InvoiceService`
- `IManualBankStatementSourceWriter`
- erweiterter `BankingService`

### Infrastructure

- `SqliteInvoiceRepository`
- Migration 6

### Import

- `ManualBankStatementCsvWriter`
- CSV-Importer erweitert um die für manuelle Nachweisdateien relevanten Metadaten

### App / WinForms

- `EditorSession`
- `ManualBankStatementDialog`
- `InvoiceManagementView`
- `InvoiceEditDialog`
- `InvoiceLineDialog`
- `InvoiceDocumentSelectionDialog`

## 7. Bewusste Abgrenzungen

Noch nicht Bestandteil von Milestone 7:

- Rechnung ↔ Banktransaktion,
- Teilzahlungen,
- eine Zahlung auf mehrere Rechnungen,
- Projekt-/Kostenstellen-Allokation,
- Bestellung ↔ Rechnung,
- Berichte,
- Einstellungsoberfläche,
- vollständiges Audit-Journal jeder Rechnungsänderung.

Diese Grenzen verhindern, dass Milestone 7 schwach typisierte Platzhalterbeziehungen einführt.
