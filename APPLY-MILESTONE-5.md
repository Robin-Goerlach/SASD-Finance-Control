# SASD Finance Control – Milestone 5 anwenden

## Voraussetzung

Dieses Overlay ist für den erfolgreich gebauten und getesteten **Milestone-4-Stand** vorgesehen.

Vor dem Einspielen sollte der Arbeitsbaum sauber bzw. gesichert sein.

## Einspielen

Das ZIP im Root des bestehenden Repositorys entpacken und vorhandene Dateien überschreiben.

Es werden keine Milestone-4-Dateien gelöscht. Milestone 5 ergänzt bzw. ändert ausschließlich die im Manifest aufgeführten Dateien.

## Build und Tests

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Ziel:

```text
Build succeeded.
0 Warning(s)
0 Error(s)
```

und alle Tests grün.

## Manueller Smoke-Test

1. Anwendung starten.
2. Sicherstellen, dass mindestens ein Bankkonto und einige importierte Banktransaktionen vorhanden sind.
3. **Zahlungszuordnung** öffnen.
4. Standardfilter `Ungeklärt` prüfen.
5. Eine Zahlung doppelklicken oder **Zuordnung bearbeiten …** wählen.
6. Lieferant und/oder Kategorie auswählen.
7. Status auf **Geklärt** setzen und speichern.
8. Prüfen, dass die Zahlung aus dem Filter `Ungeklärt` verschwindet.
9. Filter `Geklärt` auswählen und die gespeicherte Zuordnung prüfen.
10. Eine weitere Zahlung als **Nicht relevant** markieren.
11. Anwendung schließen und erneut öffnen; Zuordnungen müssen erhalten bleiben.
12. Unter **Banking** prüfen, dass Betrag, Datum und Originaltext der Bankbewegung unverändert sind.

## Wichtige Semantik

- `Geklärt` benötigt mindestens Lieferant oder Kategorie.
- `Nicht relevant` enthält bewusst keine Lieferanten-/Kategoriezuordnung.
- Deaktivierte Stammdaten bleiben in alten Zuordnungen sichtbar.
- Neue Zuordnungen auf deaktivierte Stammdaten werden abgelehnt.
- Zuordnungen werden nicht physisch gelöscht.
- Rechnungs-, Vertrags- und Bestellbezüge folgen erst mit den echten Fachmodulen.
