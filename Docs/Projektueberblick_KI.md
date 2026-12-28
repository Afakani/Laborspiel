# Plan erfüllt – Projektüberblick für KI-Assistenten

Kompakte Einstiegsdatei für einen KI-Assistenten (z. B. Antigravity), der neu ins Projekt kommt. Stand: 13.12.2026, Commit `4f18f27` auf `main` (nach Umbau-Phasen 1–10 und D169–D193).
Die Details stehen in den verlinkten Dokumenten. Bei Widersprüchen gilt: **GDD > Balancing.json > Prototyp-Code**, danach die Entscheidungen in `Docs/Entscheidungen.md`.

---

## 1. Worum es geht

**„Plan erfüllt“** ist eine satirische Labor- und Management-Simulation in Ego-Perspektive. Sie ist ein Einzelspieler-Spiel für den PC und läuft unter Windows mit Maus und Tastatur. Sie ist ein Studienprojekt (FH Aachen, Experimental Game Design), der Autor des GDD ist Atakan.

- **Setting:** Ein sowjetisch angehauchter Volkseigener Betrieb („VEB Bovine Biotech“), Labor bzw. Kammer B-12. Die Halle ist düster und industriell, mit warmem Glühlampenlicht und giftgrünem Leuchten aus der Glaskammer. Die Propaganda ist komisch, die Umgebung ernst.
- **Spielerrolle:** Genosse Biochemiker. Er klont Kühe und Hühner und pumpt sie mit selbst gemischten Seren auf, um den täglichen Plan an Milch, Eiern und Fleisch zu erfüllen.
- **Designsäule:** *Risiko gegen Ertrag unter Beobachtung.* Mehr Serum bringt mehr Ertrag, aber auch instabilere Tiere, Krisen (Hitze, Säure, Schweben, Explosion, Infektion) und Verdacht.
- **Gegenspieler:**
  - der **Direktor** im Fernseher: Er wird wütend, wenn der Plan wackelt. Bei Wut 100 % ist man entlassen.
  - der **Kommissar**: Er kontrolliert das Labor und darf keine Mutation sehen. Sieht er eine, gibt es einen Skandal. Mit dem Laken lassen sich Tiere verdecken.
- **Ton:** Comichaft, kein Blut. „Verarbeitung“ wird nur angedeutet: Das Tier fährt auf dem Band in eine Maschine. Direktor und Kommissar sind erfundene Figuren, keine echten Personen und keine echten Staatssymbole.
- **Geld:** Stalinmünzen (SM).

## 2. Spielablauf

**Pro Tier (Kernkreislauf, Fließband links → Mitte → rechts):**
1. **Klonen** an der Klon-Konsole links am Band: Knopf Kuh (Milch) oder Huhn (Eier, im normalen Modus ab Plan 2). Das Tier materialisiert sich und fährt auf dem Band in die Glaskammer B-12.
2. **Mischen** an der Mischstation: drei Hebel A-17 Wachstum (grün), B-08 Laktation (blau), C-04 Stabilität (gelb), jeder Zug +1 Dosis, dann MISCHEN. Ein gläsernes Vor-Mischgefäß zeigt die Mischung live. Das Serum füllt einen **physischen Tank**.
3. **Tank tragen:** Tank mit `F` aufnehmen. Er landet in der **Inventarleiste** (6 Plätze, Auswahl mit 1–6 oder Mausrad) und ist in der Faust sichtbar.
4. **Sprühen** am Pult: Tank mit `F` in den Steckplatz SERUM-TANK setzen, dann per Linksklick GAS. Drei Sprühstrahlen treffen das Tier, die Dosen addieren sich, das Tier wächst und mutiert sichtbar.
5. **Produzieren:** Das Tier liefert laufend Milch oder Eier in t/s.
6. **Risiken managen** oder per VERNICHTUNG (roter Pilzknopf) abbrechen.
7. **Weiter:** Mit dem WEITER-Hebel fährt das Tier um die 90°-Kurve rechts durch die Wand zur Verarbeitung und wird einmalig zu Fleisch.

**Pro Schicht (Meta-Kreislauf):**
- Auftragskarte mit Tagessoll → Schicht (Zeit laut Balancing.json) → Schichtende → Staats-TV-Sendung → nächster Tag.
- Bestellt wird am Bestellterminal im Lager, die Lieferung kommt am nächsten Morgen.
- 5 Pläne, **progressiv** (D178): Plan 1 nur Kuh/Milch, Plan 2 zusätzlich Huhn/Eier, ab Plan 3 zusätzlich Fleisch. Ein verfehlter Tag wird wiederholt.
- Der Plan steht auf einem **Klemmbrett**, das man mit `TAB` hochklappt (kein Plan-Fenster mehr).
- Der **Direktor** läuft als dicke 3D-Figur oben auf dem Laufsteg zwischen seiner Glaskanzel (Büro über TOR 3) und dem Geländer, schaut herunter, schimpft und wird im Gesicht rot nach Wut. Kaviar bringt man an seinen Schreibtisch oben.
- **Spielenden:**
  - Plan 5 erfüllt (drei Varianten je nach Volkswohl)
  - entlassen (Wut 100 %)
  - Skandal (Kommissar)
  - Infektion
  - Sibirien (drei verfehlte Pläne in Folge)

**Weitere Systeme:**
- Zentrifuge (Timing-Minispiel, konzentriert Seren), Kryokammer (+Stabilität), Grammophon (Musik stabilisiert), Verkostungsautomat (Siegel = +Qualität). Tanks bringt man mit `F` hin, bedient wird per Linksklick.
- Sonderwünsche, Sonderaufträge, Forschungslogbuch (L, zeigt auch Steuerung und Plan), Eröffnungsszene mit dem Direktor und Einführung (5 Schritte), Ultimativ-Seren mit Zwischensequenz.
- Nebenzimmer an der Rückwand: Lager (mit Bestellterminal), Umkleide, Schlafraum, Kantine. Laufsteg mit Treppe rechts.
- Speichern zu Schichtbeginn (JSON).
- **Entfernt** im Umbau: Baumodus und Maschinen (D169), Rohrpost (D190), Pult- und Misch-Panels (D164, D171), Fernseher, Plantafel und Wutwaage (D175).

**Modi im Hauptmenü:** Kampagne, Level-Modus und **Kreativ-Modus** (D174: unendlich Geld und Stoffe, überschreibt keinen Spielstand).

**Level-Modus (D167):** 5 kurze Level à ca. 1 Minute ohne Schichtuhr. Jedes Level hat ein festes Ziel und einen festen Vorrat und läuft mit Stoppuhr und Bestzeit. Er soll das Spiel für Showcases verständlicher machen. Die Werte stehen unter `levels` in Balancing.json, die Logik in `LevelLogic`.

**Formeln** (Summe der Dosen A, B, C am Tier, Details in GDD 4.3):
```
e       = 1 / (1 + 0.15·C)
Stab    = clamp(100 − 14A − 18B − 6·A·B + 20C − 10·max(0, A+B+C−5), 0, 100)
Qual    = clamp(80 − 8A − 12B + 8C, 0, 100)
Rate    = basis · (1 + 0.8·B·e + 0.15·A·e)     // Kuh 2.0 t/s Milch, Huhn 0.8 t/s Eier
Fleisch = basis · (1 + 0.7·A·e + 0.1·B·e)      // Kuh 6 t, Huhn 2 t
```

## 3. Steuerung

| Taste | Aktion |
|---|---|
| WASD, Shift | laufen, sprinten |
| Leertaste | springen (abschaltbar) |
| Maus oder Q/E | umsehen |
| **Linksklick** | Hebel, Knöpfe und Maschinen bedienen (D170) |
| **F** | Tanks aufnehmen, einsetzen und entnehmen |
| 1–6 oder Mausrad | Platz in der Inventarleiste wählen |
| TAB | Klemmbrett mit dem Plan |
| G | Gegenmittel spritzen |
| L | Logbuch |
| M | Ton |
| P oder Esc | Pause |
| F1 | Debug-Menü (nur Editor oder Development-Build) |

Alle Tasten lassen sich in den Einstellungen neu belegen.

## 4. Technik

| Bereich | Stand |
|---|---|
| Engine | **Unity 6000.6.6f1**, URP 17.6, Input System 1.20, TextMeshPro |
| Code | ca. 330 C#-Dateien, Namespace `PlanErfuellt`, Assembly `PlanErfuellt.asmdef` (Laufzeit) und `PlanErfuellt.Editor.asmdef` (Editor) |
| Szenen | `Boot`, **`Lab`** (Hauptszene), `NewsStudio` (wird additiv geladen, liegt 200 m unter der Halle), `TestRange` |
| Daten | `Assets/_Project/Data/Json/Balancing.json` (alle Spielwerte) und `Texte_de.json` (alle Texte). Der Importer erzeugt daraus `Assets/_Project/Data/Config/GameConfig.asset` |
| Tests | ca. 186 EditMode-Tests (NUnit) in `Assets/_Project/Tests` |
| Grafik | Eigene Modelle aus Grundformen und Drehkörpern, Texturen von Poly Haven (CC0) und selbst erzeugt, gebackenes Licht, SSAO, Bloom, Fog. Drei Grafikstufen: Hoch, Mittel, Niedrig (`PC_RPAsset*.asset` in `Assets/Settings`, angelegt von `AudioBuilder`) |
| Ton | Alle Klänge selbst erzeugt (`Tools/gen_audio.py`) |

### Ordner `Assets/_Project/Scripts`
| Ordner | Inhalt |
|---|---|
| `Core/` | GameManager, GameState, EventBus, GameClock, GameSettings (PlayerPrefs), GraphicsQuality, Speichern |
| `Config/` | **generierte** Datenklassen zu Balancing.json (nicht von Hand ändern, siehe unten) und TextDatabase |
| `Lab/` | Chamber, Animal, AnimalVisuals (Mutation, Animation), Formula, Seren, Regal |
| `Stations/` | Mischstation (+ MixingJuice, MixingOutput), Pult (PultControl, PultTankSlot), CloneButton, Zentrifuge, Kryo, Grammophon, Verkostung, Laken, Bestellterminal, Lager … |
| `Day/` | DayCycle, DayLogic, Quote, Wünsche, Aufträge, Einführung, LevelLogic |
| `Inspection/` | Kommissar, InspectionLogic |
| `News/` | Staats-TV |
| `Player/` | FirstPersonController, InteractionSystem, `IInteractable` (mit `InteractAction` Use = Linksklick, Carry = F), Fäuste, Klemmbrett |
| `UI/` | HUD, Panels, Menüs, Einstellungen, Logbuch, Endbildschirm |
| `Audio/` | AudioService |
| `Debug/` | Debug-Menü, PerfProbe (FPS-Messung im Build mit `-perflog`) |
| `Editor/` | BalancingImporter, **Blockout-Builder** (`Blockout/`) und **LookDev-Builder** (`LookDev/`: `LookDevHall`, `LookDevDecor`, `LookDevPult`, `LookDevMachines`, `LookDevUpperDirector` …), die Halle, Stationen, Tiere, HUD und Systeme per Code aufbauen |

### Architekturprinzipien
- **Reine Logikklassen** ohne Unity-Abhängigkeit (z. B. `Formula`, `DayLogic`, `InspectionLogic`, `LevelLogic`) mit Unit-Tests, dazu dünne MonoBehaviours für die Darstellung.
- Kommunikation über den **`EventBus`** statt Querverweise.
- Interaktion einheitlich über `IInteractable.GetPrompt(out text, out canUse, out holdTime)` und `Execute()`.
- Alle Zeit läuft über `GameClock` (pausierbar, Zeitraffer im Debug-Menü).
- **Die Szene ist generiert:** Menü *Plan erfüllt > Labor-Blockout bauen* baut `Lab.unity` aus den Editor-Skripten in `Scripts/Editor/Blockout/` neu (`LabBlockoutBuilder`, `LabStationFactory`, `HudBuilder`, `AudioBuilder` …). Änderungen an Aufbau, Layout oder UI gehören in diese Builder, nicht nur in die Szene. Positionen der Stationen stehen unter `layout` in Balancing.json.
- Das HUD ist ein Prefab: `Assets/_Project/Prefabs/UI/HUD.prefab`.

### Menü „Plan erfüllt“ im Unity-Editor
- *Labor-Blockout bauen*: Szene neu aufbauen, danach Licht neu backen
- *Balancing importieren*: Balancing.json → GameConfig.asset
- *EditMode-Tests ausführen*: Ergebnis in `Temp/editmode_result.txt`
- *Windows-Build erstellen*: Ausgabe nach `Builds/Windows/` (nicht im Git)

### Werkzeuge in `Tools/` (Python)
- `gen_config.py`: erzeugt die Datenklassen in `Scripts/Config` aus einer Feldliste. Neue Felder in Balancing.json **immer hier eintragen** und den Generator laufen lassen:
  ```
  python Tools/gen_config.py Assets/_Project/Scripts/Config
  ```
  Von Hand in `Config/*.cs` eingefügte Felder überschreibt der Generator.
- `gen_audio.py`, `gen_announce.py`, `gen_director.py`, `gen_lookdev_textures.py`, `fetch_polyhaven.py`: erzeugen Ton, Durchsagen, Direktor-Bilder und Texturen.

## 5. Arbeitsregeln (vom Autor festgelegt)

1. **Sprache:** Deutsch, kurz, klar, ehrlich, keine Emojis. Code-Bezeichner englisch, Kommentare kurz auf Deutsch.
2. **Nichts hart codieren:** keine Spielwerte und keine UI-Texte im Code. Werte gehören in Balancing.json, Texte in Texte_de.json.
3. Ein Script pro Klasse, Namespace `PlanErfuellt`. Wer ein Script anlegt oder komplett überarbeitet, schreibt die ganze Datei, keine Fragmente.
4. **Balancing nur nach Rückfrage:** keine dauerhaften Nerfs oder Buffs ohne Zustimmung des Autors.
5. **Optische Änderungen nur nach Rückfrage.** Eine frühere „FPS-Optimierung“ mit gröberen Meshes wurde als unspielbar empfunden und zurückgenommen.
6. Eine Aufgabe bzw. Phase pro Auftrag. Am Ende gehört eine Zeile in `Docs/Fortschritt.md`. Eigene Entscheidungen kommen als **Dxxx** in `Docs/Entscheidungen.md`, die nächste freie Nummer ist **D199**.
7. **Nach jeder Änderung:**
   - kompilieren und die Konsole auf Fehler prüfen
   - EditMode-Tests laufen lassen
   - im Play Mode testen, möglichst mit Screenshot
8. Fremd-Assets nur mit freier Lizenz und nach Rücksprache, eingetragen in `Docs/Credits.md`.
9. Committen und pushen nur auf ausdrücklichen Wunsch.
10. **Performance-Ziel:** 60 FPS auf einem Mittelklasse-Laptop (Testgerät: i7 mit GeForce MX330, darum gibt es die Stufe „Mittel“).

## 6. Fallstricke (aus Erfahrung)

- **Nicht mitcommitten:**
  - Rauschänderungen an `Assets/TextMesh Pro/.../*SDF*.asset`, `ProjectSettings/Packages/com.unity.ai.assistant/Settings.json` und `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset` (Unity ändert sie beim Bauen und Öffnen)
  - den Ordner `.claude/` und `Builds.zip` (Spielversion als Archiv, zu groß für GitHub)
- Balancing.json und andere JSON-Dateien haben **CRLF-Zeilenenden**, die beim Bearbeiten erhalten bleiben müssen.
- Nach jeder Änderung an Balancing.json den Importer laufen lassen, sonst sieht das Spiel die neuen Werte nicht.
- Prefab-Instanzen (HUD) **nicht in der Szene** umbauen, das erzeugt riesige Szenen-Diffs. Stattdessen das Prefab ändern oder über die Builder neu erzeugen.
- Ein vollständiger Blockout-Neubau verlangt danach ein neues Lichtbacken. Das dauert lange.
- Ein Build nach Shader-Änderungen kann sehr lange dauern (neue Shader-Varianten).
- Im Editor wirkt das Bild pixelig, wenn die Game-View-Skalierung nicht auf 1x steht. Das ist kein Fehler im Spiel.

## 7. Aktueller Stand und Git

- Repository: `https://github.com/Afakani/Laborspiel.git`, Arbeitsbranch `main`. Daneben gibt es `origin/level-modus` (alt, in `main` enthalten).
- Kernspiel und alle Phasen aus dem GDD sind fertig. Danach kam der große **Umbau** (`Docs/Umbauplan_Map_und_Interaktion.md`, D169–D178) und viele Spieltest-Korrekturen (D179–D193): kompaktere Halle (28 m), durchgehendes Förderband, Linksklick/F, Tanks und Inventar, Klemmbrett, Laufsteg mit Direktor oben, Kreativ-Modus, Leistung für Laptops (D191), Deko-Zusammenfassung beim Bauen (D195), Nächster-Schritt-Hinweis in Plan 1–2 (D196), Lochkarte am Mischprüfer (D197), Autopilot über die echten Bedienelemente und Test-Build mit Messung (D198, Ergebnisse in `Docs/Leistungsmessungen.md`).
- **Nächste Schritte:** `Docs/Verbesserungsplan.md` (Phasen 0–4: sichern, Leistung messen, Gameplay-Verständlichkeit und Juice, Atmosphäre, Stabilität).
- **Offen:**
  - Vieles ist nur per Autopilot geprüft, ein vollständiger Spieltest von Hand fehlt.
  - Leistung auf dem MX330-Laptop noch nicht gemessen.
- Zurückgestellte Ideen: `Docs/Ideen.md` (Schaf für Wolle, Zufallsereignisse, Zimmer-Upgrades, Zwischensequenzen). Sie werden nur nach Absprache umgesetzt.

## 8. Wo steht was

| Datei | Inhalt |
|---|---|
| `Docs/01_GDD_Plan_erfuellt.md` | vollständiges Game Design Document (Regeln, Formeln, Layout, Stationen) |
| `Docs/04_Art_Direction.md` | Grafikstil, Farbpalette, Licht, UI, Tiere |
| `Docs/05_Unity_Architektur.md` | ursprüngliche Architekturvorgabe |
| `Docs/README.md` | Starten, Steuerung, Editor-Menü |
| `Docs/Projektdoku.md` | Kurzdokumentation für die Abgabe |
| `Docs/Fortschritt.md` | Stand jeder Phase |
| `Docs/Entscheidungen.md` | alle Entscheidungen D1–D198 |
| `Docs/Umbauplan_Map_und_Interaktion.md` | Plan des großen Umbaus (umgesetzt in D169–D178) |
| `Docs/Verbesserungsplan.md` | nächste Schritte |
| `Docs/06_Prototyp_Referenz.html` | ursprünglicher Three.js-Browserprototyp (Referenz) |
| `Docs/07_*.png`, `Docs/08_*.png`, `Docs/Screenshots/` | Stil-Referenzen und Aufnahmen |
| `Docs/Credits.md` | Lizenzen (Schriften OFL, Texturen CC0) |
