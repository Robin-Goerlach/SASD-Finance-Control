# SASD Finance Control – Milestone 13 Implementation

## Ziel

Milestone 13 beginnt den Ausbau **erweiterter Rechnungsimporte**, ohne die bisherige
fachliche Integrität der Eingangsrechnungen zu umgehen. Der erste belastbare Schritt
ist ein kontrollierter CSV-Import von Rechnungspositionen in den vorhandenen
Rechnungseditor.

Gleichzeitig werden zwei im realen Windows-Lauf sichtbare Qualitätsprobleme behoben:

1. Die in Milestone 12 verbliebenen Nullable-Warnungen im `AssetEditDialog` werden
   durch saubere Typprüfung statt Analyzer-Unterdrückung beseitigt.
2. Die Lieferantenansicht unterscheidet nun sichtbar zwischen „nicht gespeichert“
   und „durch den aktuellen Suchfilter nicht sichtbar“.

## Architektur des Rechnungsimports

```text
WinForms InvoiceEditDialog
        |
        v
IInvoiceLineFileImporter              Application-Port
        |
        v
CsvInvoiceLineFileImporter            Import-Adapter
        |
        v
InvoiceLineImportPreview              normalisierte Vorschau
        |
        +--> InvoiceLine Domain-Validierung / Rundung
        |
        v
InvoiceLineImportPreviewDialog
        |
        v
bestehender InvoiceService.Create/Update
        |
        +--> Dokumentenarchiv: bestätigte CSV-Quelle
```

### Warum nur Positionen und nicht „blind eine komplette Rechnung“?

Lieferant, Rechnungsnummer, Rechnungsdatum, Fälligkeit, Status und Währung bleiben
bewusste, sichtbare Angaben im vorhandenen Rechnungseditor. Dadurch kann eine CSV
nicht unbemerkt falsche Stammdaten oder einen falschen Lieferanten erzeugen.

Die importierten Positionswerte verwenden anschließend dieselbe `InvoiceLine`-
Domainlogik wie manuell erfasste Positionen. Netto-, Steuer- und Bruttowerte werden
also nicht im Importadapter mit einer zweiten Rechenlogik berechnet.

## CSV-Format

Erkannte Trennzeichen:

- Semikolon (`;`)
- Komma (`,`)
- Tabulator

Unterstützte Dateikodierungen:

- UTF-8 / UTF-8 mit BOM
- UTF-16 LE/BE mit BOM
- ISO-8859-1 als konservativer Fallback

Pflichtspalten werden über deutsche und englische Aliasnamen erkannt:

- Beschreibung
- Menge
- Netto-Einzelpreis
- Steuersatz

Optional:

- Einheit

Beispiel:

```csv
Beschreibung;Menge;Einheit;Einzelpreis Netto;USt. %
Hosting August;1;Monat;49,90;19
Domain example.de;1;Jahr;12,00;19
```

## Sicherheits- und Integritätsregeln

- Parsing ist zunächst ausschließlich eine Vorschau; es wird nichts persistiert.
- Fehler werden mit CSV-Zeilennummer gemeldet.
- Sobald eine fehlerhafte Datenzeile existiert, ist die gesamte Vorschau nicht
  übernehmbar. Es gibt keinen stillen Teilimport.
- Quotes und eingebettete Trennzeichen werden unterstützt.
- Zahlen werden explizit normalisiert; der Import hängt nicht von der Windows-
  Prozesskultur ab.
- Importierte Positionen erhalten neue stabile Rechnungspositions-IDs.
- Bestätigte CSV-Quelldateien werden erst **nach erfolgreichem Speichern der
  Rechnung** in das vorhandene inhaltsadressierte Dokumentenarchiv übernommen
  und mit Rechnung sowie Lieferant verknüpft.
- Ein Archivierungsfehler nach erfolgreichem Rechnungsspeichern wird ausdrücklich
  als solcher gemeldet; die UI behauptet in diesem Fall nicht fälschlich, die
  Rechnung selbst sei nicht gespeichert worden.

## Lieferantenanzeige nach dem Speichern

`SqliteSupplierRepository` hat bereits mehrere Lieferanten korrekt persistiert. Die
Listenabfrage berücksichtigt jedoch bewusst den aktuellen Suchtext. Ein neuer
Lieferant kann deshalb gespeichert sein und unmittelbar nach dem Speichern durch
einen alten Suchfilter ausgeblendet werden.

Milestone 13 führt daher einen Read-back ein:

1. Lieferant speichern.
2. Den gespeicherten Datensatz unmittelbar wieder per ID laden.
3. Liste mit aktuellem Filter aktualisieren.
4. Ist die gerade gespeicherte ID nicht sichtbar, den versteckenden Suchfilter
   zurücksetzen und erneut laden.
5. Statuszeile zeigt Supplier-Nummer und erfolgreiche Datenbankprüfung.

Damit wird ein UI-Anzeigeproblem nicht länger mit einem Persistenzproblem verwechselt.

## Asset-Editor-Qualität

Die M12-Warnungen `CS8600` und `CS8602` entstanden durch einen ungeprüften Cast eines
`ComboBox.Items`-Eintrags. Der Dialog wurde lesbar formatiert und verwendet nun ein
Pattern-Matching auf `StatusOption`. Keine Warnung wird unterdrückt.

## Datenbank

Milestone 13 benötigt **keine neue SQLite-Migration**. Das höchste Schema bleibt
Migration 9 aus Milestone 12.

## Tests

Neu/erweitert:

- deutsche Semikolon-CSV mit Dezimalkomma
- englische Komma-CSV mit quoted field
- Metadatenzeile vor der eigentlichen Kopfzeile
- fehlerhafte CSV-Zeile blockiert den Gesamtimport
- fehlende Pflichtspalten erzeugen einen klaren Formatfehler
- Regression: ein Suchfilter kann einen gespeicherten Lieferanten ausblenden,
  ohne dass der Datensatz verloren ist

Die verbindliche Compiler- und Testprüfung bleibt der Windows-Referenzlauf.
