# SASD Finance Control – Milestone 10 anwenden

## Zweck

Dieses Overlay erweitert einen vollständig installierten **Milestone-9-Stand** um **Milestone 10 – Berichte & Monatskontrolle**.

Milestone 10 ist bewusst eine **read-only Reporting-Schicht**. Es wird **keine neue SQLite-Migration** eingeführt; die Auswertungen werden aus den bereits vorhandenen fachlichen Daten der Migrationen 1–8 abgeleitet.

## Voraussetzungen

- Milestone 9 ist im Repository vollständig vorhanden.
- Das Repository befindet sich in einem sauberen oder bewusst gesicherten Zustand.
- .NET 8 SDK ist installiert.
- Unter Windows kann die WinForms-Anwendung ausgeführt werden.

Vor dem Einspielen empfiehlt sich:

```powershell
git status
```

Eigene, noch nicht committete Änderungen sollten vorher gesichert oder committed werden.

## Overlay einspielen

Den Inhalt von `SASD-Finance-Control-Milestone-10-Overlay.zip` **direkt in den Repository-Root** entpacken und vorhandene Dateien überschreiben.

Beispiel für den Zielordner:

```text
SASD-Finance-Control\GitHub\
```

Danach sollte `git status` neue bzw. geänderte Milestone-10-Dateien anzeigen, insbesondere unter:

```text
src/Sasd.FinanceControl.Application/Reports/
src/Sasd.FinanceControl.App/Views/Reports/
tests/Sasd.FinanceControl.Application.Tests/
tests/Sasd.FinanceControl.Infrastructure.Tests/
docs/architecture/
docs/data-model/
```

## Build und Tests

Bitte aus dem Repository-Root ausführen:

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Zielzustand:

- 0 Warnungen
- 0 Fehler
- alle Tests grün

> Im Erstellungsumfeld des Overlays steht kein .NET SDK zur Verfügung. Deshalb wurde kein echter `dotnet build`- oder `dotnet test`-Lauf ausgeführt. Die verbindliche Compiler- und Testprüfung erfolgt auf der Zielmaschine.

## Anwendung starten

```powershell
dotnet run --project .\src\Sasd.FinanceControl.App\Sasd.FinanceControl.App.csproj -c Release
```

## Empfohlener Smoke-Test

1. Anwendung starten und den Bereich **Berichte** öffnen.
2. Aktuellen Monat sowie vorherigen/nächsten Monat anwählen.
3. Prüfen, dass die **Monatskontrolle** ohne Ausnahme lädt.
4. Prüfen, dass Ein- und Auszahlungen je Währung getrennt angezeigt werden.
5. Eine offene bzw. teilweise bezahlte Rechnung prüfen: Zahlungen dürfen nur bis zum jeweiligen Monatsende berücksichtigt werden.
6. Eine nicht geklärte Banktransaktion prüfen: sie muss in **Ungeklärte Zahlungen** erscheinen.
7. Einen jährlichen Vertrag prüfen: der monatliche Fixkostenwert muss auf 1/12 des Jahresbetrags normalisiert werden.
8. Projekt- und Kostenstellen-Auswertungen prüfen: beide sind parallele Dimensionen und werden nicht miteinander addiert.
9. Lieferanten-/Kategorie-Kosten mit Bankbewegungen vergleichen: diese Auswertungen basieren auf tatsächlichen Bank-Abflüssen.
10. Prüfen, dass für mehrere Währungen **keine künstliche Gesamtsumme ohne Wechselkursquelle** angezeigt wird.

## Wichtige fachliche Semantik

- **Bankbewegungen / Lieferant / Kategorie:** Cash-Basis, aus unveränderlichen Banktransaktionen.
- **Projekt / Kostenstelle:** Nettokosten-Basis aus Rechnungspositions-Allokationen.
- **Offene Rechnungen:** Stichtagsbetrachtung zum Monatsende, inklusive Teilzahlungen bis zum Stichtag.
- **Fixkosten:** wiederkehrende Vertragskosten als Monats- und Jahresäquivalent.
- **Monatskontrolle:** operative Prüfliste, **kein buchhalterischer Periodenabschluss** und keine Sperre historischer Daten.
- Geldbeträge werden als .NET `decimal` ausgewertet; SQLite-Fließkomma-Aggregationen werden für Geld vermieden.

## Nach erfolgreichem Test committen

Erst nach grünem Build/Test und kurzem UI-Smoke-Test:

```powershell
git add .
git commit -m "feat: implement milestone 10"
git push
```

## Rollback

Da das Overlay keine Migration 9 und keine neuen persistierten Reportdaten anlegt, besteht der Quellcode-Rollback im Wesentlichen aus dem Zurücksetzen der Milestone-10-Dateiänderungen auf den vorherigen Git-Stand. Vor produktiven Änderungen gilt trotzdem: Datenbank und Dokumentarchiv wie üblich sichern.
