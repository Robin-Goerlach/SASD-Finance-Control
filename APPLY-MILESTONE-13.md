# APPLY – SASD Finance Control Milestone 13

## Voraussetzung

Dieses Overlay setzt den von dir erfolgreich gebauten und gepushten Stand
`d253f79` (Milestone 12 Buildfix 1) voraus.

## Installation

ZIP direkt in den Repository-Root entpacken und vorhandene Dateien überschreiben.

```text
C:\Data\Users\Documents\Source\repositories\SASD\NT\_onProgress\SASD-Finance-Control\GitHub
```

## Build und Tests

```bat
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Ziel: **0 Warnungen, 0 Fehler, alle Tests grün.**

Der Windows-Lauf ist verbindlich, da in der Paketierungsumgebung kein .NET SDK
zur Verfügung steht.

## Start

```bat
dotnet run --project src\Sasd.FinanceControl.App\Sasd.FinanceControl.App.csproj -c Release
```

## Manueller Smoke-Test

### Lieferanten

1. Lieferanten öffnen.
2. Optional einen Suchfilter setzen, der auf den neu anzulegenden Lieferanten nicht passt.
3. `Neu` wählen und einen Lieferanten speichern.
4. Der Datensatz muss per Read-back als gespeichert bestätigt werden.
5. Falls der alte Filter ihn verborgen hätte, wird der Suchtext zurückgesetzt und der neue Lieferant sichtbar ausgewählt.
6. Anwendung neu starten und prüfen, dass der Lieferant weiterhin vorhanden ist.

### Rechnungspositions-CSV

1. Rechnungen öffnen und `Neu` wählen.
2. `CSV-Positionen importieren …` wählen.
3. Zum Test kann `docs\samples\invoice-lines-example.csv` verwendet werden.
4. Vorschau prüfen und Positionen übernehmen.
5. Rechnung vollständig speichern.
6. Rechnung erneut öffnen und Positionen kontrollieren.
7. Im Dokumentenarchiv prüfen, dass die bestätigte CSV-Quelle archiviert und mit der Rechnung verknüpft ist.
