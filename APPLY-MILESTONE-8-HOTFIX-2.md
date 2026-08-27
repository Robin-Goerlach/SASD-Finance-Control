# SASD Finance Control – Milestone 8 Hotfix 2

## Ursache

Nach Hotfix 1 war die neue Methode `IDocumentRepository.GetLinksByTargetAsync(...)` Teil des Interfaces.
Ein älterer In-Memory-Testdouble in `DocumentArchiveServiceTests` implementiert diese neue Methode jedoch nicht.
Dadurch scheitert der Build mit `CS0535`.

## Korrektur

Das Interface stellt für diese reine Query-Methode jetzt eine konservative Default-Implementierung bereit,
die eine leere Link-Liste zurückgibt. Der produktive `SqliteDocumentRepository` besitzt weiterhin seine echte
Implementierung und wird dadurch nicht verändert.

Das hält ältere Testdoubles quellkompatibel, ohne die Produktionsfunktionalität zu schwächen.

## Einspielen

ZIP im Repository-Root entpacken und vorhandene Datei überschreiben.

Danach ausführen:

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Ziel: 0 Warnungen, 0 Fehler, alle Tests grün.
