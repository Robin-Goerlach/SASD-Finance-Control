# Milestone 8 Hotfix 1 — Manifest

## Ursache

`ContractService` und `InvoiceService` rufen `GetLinksByTargetAsync(...)` auf.
Der beim Build verwendete `IDocumentRepository`-Vertrag enthielt diese Methode
nicht, obwohl die Services sie voraussetzen.

## Korrektur

Die Schnittstelle enthält wieder:

```csharp
Task<IReadOnlyList<DocumentLink>> GetLinksByTargetAsync(
    DocumentLinkTargetType targetType,
    Guid targetId,
    CancellationToken cancellationToken = default);
```

`SqliteDocumentRepository` implementiert dieselbe Methode parameterisiert gegen
`document_links`.

## Dateien

1. `src/Sasd.FinanceControl.Application/Documents/IDocumentRepository.cs`
2. `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteDocumentRepository.cs`
3. `APPLY-MILESTONE-8-HOTFIX-1.md`
4. `MILESTONE-8-HOTFIX-1-MANIFEST.md`
