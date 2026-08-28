# SASD Finance Control – Milestone 13 Manifest

## Basis

- Vorgänger: Milestone 12 Asset Management inklusive Buildfix 1.
- Verbindlicher Benutzer-Referenzcommit: `d253f79`.
- Milestone 13 führt **keine neue SQLite-Migration** ein; höchste Schema-Version bleibt 9.

## Inhalt

- kontrollierter CSV-Import von Rechnungspositionen
- Vorschau vor jeder Übernahme
- deutsche und englische Spaltenaliasnamen
- Semikolon-, Komma- und Tabulator-Trennzeichen
- quoted CSV fields
- explizite Dezimalnormalisierung unabhängig von der Windows-Prozesskultur
- all-or-nothing-Regel bei fehlerhaften Datenzeilen
- Quellzeilen-Diagnostik
- Wiederverwendung der bestehenden `InvoiceLine`-Domainvalidierung und Geldrundung
- Archivierung bestätigter CSV-Quellen nach erfolgreichem Rechnungsspeichern
- Verknüpfung der CSV-Quelle mit Lieferant und Rechnung
- Lieferanten-Read-back nach dem Speichern
- automatisches Zurücksetzen eines Suchfilters, wenn er den gerade gespeicherten Lieferanten ausblendet
- sichtbare Bestätigung der gespeicherten Supplier-Nummer
- Beseitigung der M12-Nullable-Warnungen im `AssetEditDialog` durch saubere Typprüfung
- lesbar neu formatierter und kommentierter Asset-Editor

## Overlay-Diff

**19 Overlay-Dateien: 10 neu, 9 geändert, 0 gelöscht.**

### Neue Dateien

- `APPLY-MILESTONE-13.md`
- `MILESTONE-13-MANIFEST.md`
- `docs/architecture/MILESTONE-13-IMPLEMENTATION.md`
- `docs/data-model/MILESTONE-13-SQLITE-SCHEMA.md`
- `docs/samples/invoice-lines-example.csv`
- `src/Sasd.FinanceControl.App/Views/Invoices/InvoiceLineImportPreviewDialog.cs`
- `src/Sasd.FinanceControl.Application/Invoices/IInvoiceLineFileImporter.cs`
- `src/Sasd.FinanceControl.Application/Invoices/InvoiceImportModels.cs`
- `src/Sasd.FinanceControl.Import/Invoices/CsvInvoiceLineFileImporter.cs`
- `tests/Sasd.FinanceControl.Import.Tests/CsvInvoiceLineFileImporterTests.cs`

### Geänderte Dateien

- `README.md`
- `docs/roadmap/060_Roadmap.md`
- `src/Sasd.FinanceControl.App/Program.cs`
- `src/Sasd.FinanceControl.App/Views/Assets/AssetEditDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Invoices/InvoiceEditDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Invoices/InvoiceManagementView.cs`
- `src/Sasd.FinanceControl.App/Views/MasterData/SupplierMasterDataView.cs`
- `src/Sasd.FinanceControl.App/Views/PageViewFactory.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/SqliteMasterDataPersistenceTests.cs`

## Tests im Overlay

Neue Importtests prüfen:

1. deutsche Semikolon-CSV und Dezimalkomma
2. englische quoted Komma-CSV
3. Metadatenzeile vor der Kopfzeile
4. fehlerhafte Datenzeile blockiert den gesamten Import
5. fehlende Pflichtspalten erzeugen einen klaren Formatfehler

Zusätzlich dokumentiert ein SQLite-Regressionstest, dass ein nicht passender Suchfilter
einen korrekt persistierten Lieferanten aus der Trefferliste ausblenden kann, ohne den
Datensatz zu verlieren.

## Qualitätsprüfung vor Paketierung

- neue/geänderte C#-Dateien auf ausgeglichene Klammern, Strings und Kommentare geprüft
- keine neuen Projekt- oder Paketabhängigkeiten eingeführt
- keine neue Datenbankmigration erforderlich
- DI-Pfad `Program -> IInvoiceLineFileImporter -> PageViewFactory -> InvoiceManagementView`
  statisch kontrolliert
- alle `InvoiceEditDialog`-Aufrufstellen auf die neue Importer-Abhängigkeit angepasst
- M12-Warnstelle im `AssetEditDialog` durch Pattern-Matching beseitigt, nicht unterdrückt
- Overlay wird nach Erstellung per ZIP-CRC geprüft und gegen den Arbeitsstand byteweise verglichen

## Verbindliche Compilerprüfung

In der Paketierungsumgebung steht kein .NET SDK zur Verfügung. Daher bleibt der
Windows-Referenzlauf verbindlich:

```bat
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Ziel: **0 Warnungen, 0 Fehler, alle Tests grün.**
