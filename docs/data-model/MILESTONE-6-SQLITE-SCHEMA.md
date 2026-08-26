# SASD Finance Control – Milestone 6 SQLite Schema

## Migration 5: Contracts and subscriptions

Milestone 6 ergänzt die Tabelle `contracts`.

```text
suppliers
    1
    |
    n
contracts
    |
    | logical target through document_links
    v
documents
```

## contracts

| Spalte | Bedeutung |
|---|---|
| `id` | stabile technische GUID |
| `contract_number` | sichtbare SASD-Nummer, z. B. `CON-000001` |
| `supplier_id` | Lieferant |
| `title` | fachlicher Vertragsname |
| `contract_type` | frei gepflegter Typ, z. B. Hosting, Versicherung |
| `external_contract_number` | Vertragsnummer des Lieferanten |
| `status` | `draft`, `active`, `notice_given`, `ended` |
| `start_date` | Vertragsbeginn |
| `end_date` | optionales Ende |
| `next_cancellation_deadline` | nächste bekannte Kündigungsfrist |
| `notice_period_days` | Kündigungsdauer in Tagen |
| `auto_renewal` | automatische Verlängerung |
| `renewal_period_months` | Verlängerungszeitraum |
| `expected_amount_decimal` | erwarteter Betrag als invariant dargestellter Dezimalstring |
| `currency_code` | ISO-artiger 3-Zeichen-Währungscode |
| `payment_frequency` | Zahlungsrhythmus |
| `first_expected_payment_date` | Anker der Zahlungsprojektion |
| `notes` | interne Notizen |
| `created_at_utc` | Erstellungszeitpunkt |
| `updated_at_utc` | letzter Änderungszeitpunkt |

## Zahlungsrhythmen

Persistiert werden:

```text
none
one_time
monthly
quarterly
semi_annual
annual
```

Einzelne erwartete Zahlungen werden in Milestone 6 **nicht** in einer Tabelle materialisiert. Sie werden aus den Vertragsdaten berechnet.

## Integritätsregeln

- `contract_number` ist eindeutig
- `supplier_id` besitzt einen echten Foreign Key
- Ende darf nicht vor Beginn liegen
- automatische Verlängerung benötigt 1–120 Monate
- ohne Zahlungsrhythmus sind Betrag und erstes Zahlungsdatum `NULL`
- mit Zahlungsrhythmus müssen Betrag und erstes Zahlungsdatum vorhanden sein
- Verträge können nicht physisch gelöscht werden
- `id`, `contract_number` und `created_at_utc` können nicht nachträglich verändert werden

## Dokumentlinks

Es wird keine zusätzliche Contract-Document-Junction-Tabelle benötigt.

Das bestehende Schema wird verwendet:

```text
document_links
  document_id
  linked_entity_type = 'Contract'
  linked_entity_id   = contracts.id
```

Der bereits vorhandene Unique-Constraint verhindert doppelte identische Links.

## Decimal-Speicherung

Wie bei Banking wird der erwartete Geldbetrag nicht als binäres SQLite-`REAL` behandelt. `decimal` wird invariant als Text serialisiert und beim Lesen wieder als .NET `decimal` geparst.

Das vermeidet unnötige binäre Rundungsartefakte für Finanzwerte.
