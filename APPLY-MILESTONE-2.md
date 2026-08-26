# SASD Finance Control – Milestone 2 anwenden

Dieses Paket ist als **Overlay auf den erfolgreich gebauten und getesteten Milestone 1** gedacht. Die Verzeichnisstruktur beginnt direkt am Root des Git-Repositorys.

## 1. Optional: Feature-Branch anlegen

```powershell
git switch -c feature/milestone-2-master-data
```

## 2. ZIP über das Repository entpacken

Vorhandene Dateien aus Milestone 1 dürfen ersetzt werden. Das Paket löscht keine Dateien aus dem Repository.

## 3. Restore, Build und Tests

```powershell
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Bitte bei einem Fehler oder einer Warnung die vollständige Konsolenausgabe spiegeln. Ziel bleibt **0 Warnings / 0 Errors** und ein vollständig grüner Testlauf.

## 4. Anwendung starten

```powershell
dotnet run --project .\src\Sasd.FinanceControl.App\Sasd.FinanceControl.App.csproj -c Release
```

Beim ersten Start wird die SQLite-Datenbank automatisch angelegt und auf die aktuell benötigte Schema-Version migriert.

Standardpfad:

```text
%LOCALAPPDATA%\SASD\FinanceControl\data\finance-control.db
```

Ist `FinanceControl:DataRoot` konfiguriert, liegt die Datei stattdessen unter `<DataRoot>\data\finance-control.db`.

## 5. Empfohlene manuelle Smoke-Tests

### Lieferanten

1. Einen Lieferanten anlegen.
2. Prüfen, dass automatisch eine Nummer wie `SUP-000001` vergeben wird.
3. Lieferant bearbeiten.
4. Nach Name, Nummer oder Ort suchen.
5. Lieferant deaktivieren.
6. Prüfen, dass er ohne „Inaktive anzeigen“ verschwindet.
7. „Inaktive anzeigen“ aktivieren und Lieferant wiederfinden.
8. Lieferant reaktivieren.
9. Anwendung schließen und erneut starten; Daten müssen erhalten bleiben.

### Kategorien

1. Hauptkategorie `IT` anlegen.
2. Unterkategorie `Hosting` mit `IT` als übergeordneter Kategorie anlegen.
3. Weitere Unterkategorie anlegen.
4. Versuchen, `IT` unter einen eigenen Nachfahren zu verschieben; der Zyklus muss abgewiesen werden.
5. Eine Kategorie deaktivieren und über den Filter wieder anzeigen.

### Bankkonten

1. Ein Bankkonto mit einer gültigen IBAN anlegen.
2. Die IBAN mit Leerzeichen eingeben; gespeichert wird die normalisierte Form ohne Leerzeichen.
3. `eur` als Währung eingeben; gespeichert wird `EUR`.
4. Eine ungültige IBAN ausprobieren; Speichern muss abgewiesen werden.
5. Dieselbe IBAN ein zweites Mal anlegen; die Dublette muss abgewiesen werden.
6. Konto deaktivieren und über „Inaktive anzeigen“ wiederfinden.

## 6. Datenbank nicht manuell verändern

Ab Milestone 2 ist das SQLite-Schema versioniert. Veröffentlichte Migrationen werden künftig **nicht rückwirkend geändert**, sondern nur durch neue Migrationen ergänzt. Dadurch bleibt ein Upgrade-Pfad für reale Entwicklungsdaten erhalten.

## 7. Nach erfolgreicher Prüfung

```powershell
git status
git add .
git commit -m "feat: implement milestone 2 master data"
git push
```

Optional danach:

```powershell
git tag v0.2.0-milestone2
git push origin v0.2.0-milestone2
```
