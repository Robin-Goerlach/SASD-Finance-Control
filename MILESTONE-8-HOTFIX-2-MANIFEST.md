# Milestone 8 Hotfix 2 Manifest

Geänderte Produktionsdatei:

- `src/Sasd.FinanceControl.Application/Documents/IDocumentRepository.cs`

Begleitdokumente:

- `APPLY-MILESTONE-8-HOTFIX-2.md`
- `MILESTONE-8-HOTFIX-2-MANIFEST.md`

Der Hotfix behebt `CS0535` bei älteren In-Memory-Implementierungen des `IDocumentRepository`.
Der produktive SQLite-Repository-Code bleibt unverändert und verwendet weiterhin seine konkrete
`GetLinksByTargetAsync`-Implementierung.
