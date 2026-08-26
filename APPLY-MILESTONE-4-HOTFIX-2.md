# SASD Finance Control – Milestone 4 Hotfix 2

## Ausgangslage

Dieser Hotfix setzt **Milestone 4 + Hotfix 1** voraus.

Der Build nach Hotfix 1 war erfolgreich, zeigte aber zwei Warnungen. Drei
Infrastructure-Tests wurden anschließend ausschließlich während des xUnit-
Teardowns als fehlgeschlagen markiert, weil das Windows-Dateisystem die vom
Dokumentenarchiv absichtlich als `ReadOnly` markierten Testdateien nicht beim
rekursiven Löschen des temporären Testverzeichnisses entfernen konnte.

## Korrekturen

1. `CsvBankStatementFileImporterTests.cs`
   - xUnit2012 beseitigt.
   - Für die Prüfung eines Elements in einer Collection wird jetzt
     `Assert.Contains(..., predicate)` verwendet.

2. `BankStatementImportPreviewDialog.cs`
   - CS8604 beseitigt.
   - Das MessageBox-Systemfont erhält mit `Control.DefaultFont` einen sicheren
     Fallback, bevor daraus die Bold-Variante erzeugt wird.

3. `SqliteBankingPersistenceTests.cs`
   - Test-Teardown bereinigt vor `Directory.Delete(...)` das `ReadOnly`-Attribut
     aller Dateien im ausschließlich test-eigenen Temp-Verzeichnis.
   - Die Produktionslogik bleibt unverändert: archivierte Dokumente bleiben
     weiterhin absichtlich schreibgeschützt.

## Anwenden

ZIP im Root des vorhandenen Repositorys entpacken und die drei Dateien ersetzen.

Danach ausführen:

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Erwartetes Ziel:

- Build erfolgreich
- 0 Warning(s)
- 0 Error(s)
- alle Tests erfolgreich
