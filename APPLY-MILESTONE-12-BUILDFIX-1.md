# APPLY – SASD Finance Control Milestone 12 Buildfix 1

## Zweck
Dieser Buildfix korrigiert einen Compilerfehler in der mit Milestone 11 eingeführten Datei
`src/Sasd.FinanceControl.Infrastructure/Operations/ZipOperationalBackupService.cs`, der erst beim verbindlichen Windows-Build des Milestone-12-Gesamtstands sichtbar wurde.

## Änderung
In `IsSafeArchivePath` wird `string.StartsWith` mit `StringComparison.Ordinal` nun mit einem Stringargument (`"/"`) statt einem `char` (`'/'`) aufgerufen.

## Installation
Das ZIP direkt im Repository-Root des bereits eingespielten Milestone-12-Stands entpacken und die vorhandene Datei überschreiben.

## Verbindlicher Prüflauf
```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Noch nicht committen, bevor Build und Tests vollständig grün sind.
