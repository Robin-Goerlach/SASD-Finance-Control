# Milestone 8 – Implementierungsnotizen

## Ziel

Milestone 8 verbindet die bislang bewusst getrennten Fachwelten **Rechnung**, **Vertrag** und **Bankbewegung** über typisierte Beziehungen. Zusätzlich werden **Projekte** und **Kostenstellen** als getrennte Kostendimensionen eingeführt.

Der zentrale Grundsatz bleibt unverändert:

> BankTransaction bleibt unveränderlich. Zahlungsabgleich und Kostenallokation erklären die Bankbewegung, verändern sie aber nicht.

## 1. Rechnungszahlungen

Eine Rechnung kann mehrere aktive Zahlungsallokationen besitzen und eine Banktransaktion kann anteilig mehrere Rechnungen begleichen.

```text
Invoice 1 --- n InvoicePaymentAllocation n --- 1 BankTransaction
```

`InvoicePaymentAllocation.Amount` ist ein positiver Zuordnungsbetrag. Die zugrunde liegende Banktransaktion bleibt bei Eingangsrechnungen eine negative Soll-Buchung.

Die Anwendung prüft:

- Soll-Buchung, keine Stornobuchung,
- identische Währung,
- Zuordnung <= offener Rechnungsbetrag,
- Summe der Rechnungsallokationen <= Betrag der Banktransaktion.

Der Zahlungsstatus wird abgeleitet:

- **Open**: keine aktive Zahlung,
- **PartiallyPaid**: Zahlung vorhanden, Restbetrag > 0,
- **Paid**: offener Betrag = 0.

Es gibt weiterhin kein manuelles `Paid`-Flag an der Rechnung.

## 2. Append/Void statt Löschen

Zahlungsallokationen werden nicht physisch gelöscht. Eine Korrektur setzt die Allokation auf `is_voided = 1` und speichert Zeitpunkt sowie Pflichtbegründung.

Dasselbe Muster gilt für:

- Vertrags-Zahlungsverknüpfungen,
- Rechnungspositions-Kostenallokationen.

So bleibt auch vor einem späteren vollständigen Audit-Journal bereits nachvollziehbar, dass eine fachliche Zuordnung existierte und korrigiert wurde.

## 3. Verträge und reale Zahlungen

`ContractPaymentMatch` ist bewusst **keine zweite Geldallokation**. Ein Zahlungsvorgang kann eine Rechnung begleichen und gleichzeitig dem Vertrag zugeordnet sein, der die Rechnung verursacht hat.

```text
Contract 1 --- n ContractPaymentMatch n --- 1 BankTransaction
```

Damit werden Geldbeträge beim Vertragsabgleich nicht doppelt „verbraucht“.

## 4. Projekte und Kostenstellen

Milestone 8 führt zwei eigenständige Stammdatentypen ein:

- `FinanceProject` (`PRJ-000001`, ...)
- `CostCenter` (fachlich vergebene Kennung, z. B. `IT`, `ADMIN`, `R&D`)

Beide können deaktiviert, aber nicht gelöscht werden. Historische Allokationen bleiben dadurch gültig.

## 5. Rechnungspositions-Allokation

Die bereits in Milestone 7 stabil identifizierten `InvoiceLine`-Datensätze werden jetzt genutzt:

```text
InvoiceLine 1 --- n InvoiceLineCostAllocation
                        |             |
                        v             v
                     Project      CostCenter
```

Eine Allokation darf ein Projekt, eine Kostenstelle oder beide Dimensionen enthalten. Der zugeordnete Betrag ist **netto**. Vorsteuer wird damit nicht als Projekt-/Kostenstellenaufwand behandelt.

Teilallokationen sind möglich, z. B.:

```text
Position netto 1.000 EUR
  600 EUR -> Projekt A / Kostenstelle IT
  400 EUR -> Projekt B / Kostenstelle IT
```

Die Summe aktiver Allokationen darf den Nettobetrag der Position nicht überschreiten.

## 6. Schutz bereits zugeordneter Rechnungen

SQLite-Trigger verhindern Änderungen oder Löschungen von Rechnungspositionen, solange aktive Zahlungs- oder Kostenallokationen davon abhängen. Vor einer fachlichen Korrektur müssen die betreffenden Allokationen zunächst nachvollziehbar storniert werden.

Bei einer bezahlten Rechnung werden außerdem Lieferant/Währung bzw. direkte Stornierung geschützt, solange aktive Zahlungsallokationen vorhanden sind.

## 7. Benutzeroberfläche

Der neue Navigationspunkt **Zahlungsabgleich** enthält vier Arbeitsbereiche:

1. Rechnungszahlungen
2. Vertragszahlungen
3. Kostenallokation
4. Projekte & Kostenstellen

Die Rechnungsübersicht zeigt zusätzlich den tatsächlich abgeleiteten Zahlungsstatus.

## 8. Bewusste Abgrenzung

Noch nicht Bestandteil von Milestone 8:

- Bestellungen,
- Bestellung ↔ Rechnung ↔ Zahlung,
- automatische Matching-Vorschläge,
- vollständiges Änderungsjournal,
- Berichte / Monatsabschluss,
- Benutzeroberfläche für Einstellungen.
