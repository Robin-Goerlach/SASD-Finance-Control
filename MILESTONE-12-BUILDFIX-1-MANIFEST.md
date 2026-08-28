# SASD Finance Control – Milestone 12 Buildfix 1 Manifest

## Ursache
Der Milestone-12-Stand baut auf Milestone 11 auf. Milestone 11 führte `ZipOperationalBackupService.cs` ein. In `IsSafeArchivePath` stand:

```csharp
path.StartsWith('/', StringComparison.Ordinal)
```

Für die Überladung mit `StringComparison` erwartet `string.StartsWith` als erstes Argument einen `string`. Der Compiler meldet deshalb CS1503 (`char` kann nicht in `string` konvertiert werden).

## Korrektur
```csharp
path.StartsWith("/", StringComparison.Ordinal)
```

Die Semantik bleibt unverändert: absolute ZIP-Pfade, die mit `/` beginnen, werden weiterhin abgelehnt.

## Dateien
- geändert: `src/Sasd.FinanceControl.Infrastructure/Operations/ZipOperationalBackupService.cs`
- neu: `APPLY-MILESTONE-12-BUILDFIX-1.md`
- neu: `MILESTONE-12-BUILDFIX-1-MANIFEST.md`

## Prüfung in der Erzeugungsumgebung
- Zielstelle exakt einmal gepatcht.
- Keine weiteren Vorkommen des Musters `StartsWith/EndsWith/Contains(char, StringComparison...)` in den M11- und M12-Overlay-C#-Dateien gefunden.
- ZIP-CRC erfolgreich geprüft.
- Inhalt nach erneutem Entpacken byteweise mit dem Buildfix-Arbeitsstand verglichen.
- Ein .NET SDK steht in der Erzeugungsumgebung nicht zur Verfügung; der Windows-Build bleibt verbindlich.
