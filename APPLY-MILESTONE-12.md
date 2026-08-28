# APPLY – SASD Finance Control Milestone 12

## Voraussetzung
Dieses Overlay setzt Milestone 11 vollständig voraus.

## Installation
ZIP direkt in den Repository-Root entpacken und vorhandene Dateien überschreiben.

## Build und Tests
```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```
Ziel: 0 Warnungen, 0 Fehler, alle Tests grün.

## Smoke-Test
1. Eine Bestellposition als Asset-Kandidat markieren.
2. `Assets` öffnen und ein Asset neu anlegen.
3. Optional die Bestellposition als Herkunft auswählen.
4. Inventarkennzeichen, Standort und Verantwortlichkeit pflegen.
5. Speichern, Anwendung neu starten und Persistenz prüfen.
6. Asset bearbeiten; die Bestellherkunft muss unveränderlich bleiben.
