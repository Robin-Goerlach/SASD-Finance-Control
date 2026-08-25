# Architekturübersicht – SASD Finance Control

## 1. Zielarchitektur

Die Anwendung soll modular und schichtenbasiert aufgebaut werden.

## 2. Schichten

```text
App
  UI, Navigation, Dialoge

Application
  Use Cases, Services, fachliche Abläufe

Domain
  Entities, Value Objects, Regeln

Infrastructure
  SQLite, Dateisystem, Logging, Konfiguration

Import
  CSV, später MT940/CAMT/PDF

Export
  CSV, Markdown, später DATEV-nahe Exporte
```

## 3. Grundsatz

Keine Geschäftslogik direkt im UI-Code.

## 4. Erweiterbare Module

- Finance
- Suppliers
- Contracts
- Procurement
- Documents
- Reporting
- Audit
