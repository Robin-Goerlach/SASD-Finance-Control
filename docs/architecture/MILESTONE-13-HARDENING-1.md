# Milestone 13 Hardening 1 – Async UI State Protection

## Ausgangslage

WinForms-Ereignisse können mehrere asynchrone Datenbankabfragen überlappend
starten. Die Reihenfolge der gestarteten Requests ist dabei nicht zwangsläufig die
Reihenfolge ihrer Fertigstellung. Ein langsamer alter Request kann deshalb später
zurückkehren als ein schneller neuer Request.

Der ursprüngliche Stammdatenfehler zeigte, dass ein UI-Auswahlereignis niemals die
fachliche Entscheidung `Create` versus `Edit` dominieren darf. Milestone 7 führte
hierfür `EditorSession` ein. Dieses Hardening ergänzt die zweite notwendige Regel:
**veraltete asynchrone Requests dürfen auch keine UI-Ergebnisse mehr anwenden.**

## Zwei getrennte Verantwortlichkeiten

### `EditorSession`

`EditorSession` beantwortet ausschließlich:

- befindet sich der Editor in `None`, `Create` oder `Edit`?
- welche bestehende Entity wird im Edit-Modus bearbeitet?
- ist ein alter Selection-Load nach einem expliziten `Neu` noch gültig?

### `AsyncRequestGate`

`AsyncRequestGate` beantwortet ausschließlich:

- welcher asynchrone Request ist der aktuellste?
- welcher ältere Request muss gecancelt werden?
- darf das Ergebnis eines fertig gewordenen Requests noch Controls verändern?

Diese beiden Konzepte werden bewusst nicht vermischt.

## Verbindliches Muster

```text
UI Event
   │
   ├── Begin() am AsyncRequestGate
   │      ├── alte Generation invalidieren
   │      └── alten CancellationToken canceln
   │
   ├── await ApplicationService(..., request.Token)
   │
   └── IsCurrent(request.Generation)?
          ├── nein -> Ergebnis verwerfen
          └── ja   -> UI aktualisieren
```

Bei einem Master-/Detail-Editor kommt zusätzlich die `EditorSession` hinzu:

```text
SelectionChanged
   │
   ├── EditorSession.BeginSelectionLoad()
   ├── AsyncRequestGate.Begin()
   ├── await GetAsync(...)
   └── nur wenn beide Generationen aktuell sind:
          EditorSession -> Edit
          Controls       -> Details anzeigen

Neu
   │
   ├── AsyncRequestGate.CancelCurrent()
   └── EditorSession.BeginCreate()
```

## Asset-Ansicht

Die Asset-Ansicht besitzt absichtlich zwei Gates:

- `_listRequests` für Suche/Statusfilter/Listenneuladen,
- `_detailRequests` für die aktuell ausgewählte Assetzeile.

Ein List-Rebind invalidiert einen noch laufenden Detailrequest, weil dessen Zeile
möglicherweise gar nicht mehr Bestandteil des neuen Resultsets ist.

## Teststrategie

`AsyncRequestGateTests` prüfen Generation und Cancellation isoliert.

`EditorSessionRaceRegressionTests` reproduziert die fachlich kritische Reihenfolge
des ursprünglichen Fehlers und prüft ausdrücklich, dass der nächste Save-Vorgang
nach `Neu` weiterhin einem `INSERT` entspricht.

Die Tests ersetzen keinen manuellen WinForms-Smoke-Test, schließen aber die bisher
fehlende deterministische Regressionsebene zwischen Eventreihenfolge und
Persistenzentscheidung.
