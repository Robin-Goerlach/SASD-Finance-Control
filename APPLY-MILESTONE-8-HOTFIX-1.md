# SASD Finance Control — Milestone 8 Hotfix 1

## Zweck

Dieser Hotfix behebt den Compilerfehler `CS1061` in `ContractService` und `InvoiceService`.

Die Services verwenden seit Milestone 6/7 die Repository-Methode
`IDocumentRepository.GetLinksByTargetAsync(...)`. Im ausgelieferten M8-Stand
war die dazugehörige Schnittstellendefinition nicht konsistent mit dem erwarteten
Vertrags-/Rechnungs-Code. Die beiden anschließenden `CS1503`-Meldungen sind
Kaskadenfehler derselben Ursache.

## Geänderte Dateien

- `src/Sasd.FinanceControl.Application/Documents/IDocumentRepository.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteDocumentRepository.cs`

Die Repository-Implementierung wird bewusst mit ausgeliefert, damit Interface und
Implementierung garantiert denselben Vertrag besitzen.

## Anwendung

ZIP im Repository-Root entpacken und vorhandene Dateien überschreiben.

Danach:

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

## Erwartung

Die vier gemeldeten Fehler aus `ContractService.cs` und `InvoiceService.cs`
sollten damit verschwinden. Falls der Compiler danach einen weiteren, bislang
verdeckten Fehler meldet, bitte wieder die vollständige Ausgabe weitergeben.
