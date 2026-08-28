# Milestone 12 – Asset Management

## Ziel
Milestone 12 ergänzt ein operatives Asset- und Betriebsmittelregister. Das Modul baut auf den Asset-Kandidaten aus Milestone 9 auf, ohne Beschaffung, Rechnung und Zahlung zu vermischen.

## Modell
Ein `Asset` besitzt eine stabile GUID und eine SASD-Nummer `AST-xxxxxx`. Die optionale Herkunft `source_purchase_order_line_id` wird bei der Anlage festgelegt und danach nicht mehr geändert. Mehrere Assets dürfen aus derselben Bestellposition entstehen, etwa bei einer Bestellung von mehreren Notebooks.

Erfasst werden Bezeichnung, Status, Hersteller, Modell, Seriennummer, Inventarkennzeichen, Standort, Verantwortlichkeit, Anschaffungsdatum, informativer Netto-Anschaffungswert, Garantieende und Notizen.

## Grenzen
Der Anschaffungswert ist operative Metadaten. Abschreibung, steuerlicher Buchwert, Anlagenbuchhaltung und DATEV-Logik sind ausdrücklich nicht Bestandteil dieses Milestones.

## Schutz
SQLite schützt Asset-Identität und Herkunft. Eine als Herkunft verwendete Bestellposition kann weiterhin umsortiert werden; ihre inhaltlichen Beschaffungsdaten dürfen aber nicht mehr verändert oder gelöscht werden. Ebenso werden Lieferant, Währung und Bestelldatum der Herkunftsbestellung geschützt.
