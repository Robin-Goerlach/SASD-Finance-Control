# Milestone 4 Hotfix 2 – Manifest

## Geänderte Dateien

- `src/Sasd.FinanceControl.App/Views/Banking/BankStatementImportPreviewDialog.cs`
- `tests/Sasd.FinanceControl.Import.Tests/CsvBankStatementFileImporterTests.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/SqliteBankingPersistenceTests.cs`

## Ursache der Testfehler

Die drei gemeldeten Infrastructure-Tests scheiterten nicht in ihren fachlichen
Assertions. Der Stacktrace zeigt den Fehler im `Dispose()` der Testklasse. Das
Dokumentenarchiv hatte die importierte CSV – wie vorgesehen – als `ReadOnly`
markiert. Unter Windows verhinderte dieses Attribut das rekursive Löschen des
temporären Testverzeichnisses.

## Produktionscode

Die Immutability-/ReadOnly-Logik des Dokumentenarchivs wurde nicht abgeschwächt.
Die Änderung betrifft nur das Aufräumen test-eigener temporärer Dateien.
