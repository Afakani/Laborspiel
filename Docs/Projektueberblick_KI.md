# Plan erfüllt – Projektüberblick für KI-Assistenten

Kompakte Einstiegsdatei für einen KI-Assistenten (z. B. Antigravity), der neu ins Projekt kommt. Stand: 09.12.2026, Commit `c157eba` auf `main`.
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

**Pro Tier (Kernkreislauf):**
1. **Mischen** an der Mischstation. Man zieht drei Hebel für die Stoffe A-17 Wachstum (grün), B-08 Laktation (blau) und C-04 Stabilität (gelb), jeder Zug gibt +1 Dosis. Dann drückt man MISCHEN. Das Serum kommt ins Regal (max. 6).
2. **Klonen** am Pult: Kuh (Milch) oder Huhn (Eier). Das Tier fährt auf dem Band in die Glaskammer.
3. **Sprühen:** GAS-Hebel ziehen. Die Dosen addieren sich am Tier, das Tier wächst und mutiert sichtbar.
4. **Produzieren:** Das Tier liefert laufend Milch oder Eier in t/s.
5. **Risiken managen** oder per NOT-STOPP („Vernichtung“) abbrechen.
6. **Verarbeiten:** Das Tier fährt aufs Band zur Verarbeitung und wird einmalig zu Fleisch.

**Pro Schicht (Meta-Kreislauf):**
- Auftragskarte mit Tagessoll → Schicht (Zeit laut Balancing.json) → Schichtende → Staats-TV-Sendung → nächster Tag.
- Bestellt wird am Bestellterminal im Lager, die Lieferung kommt am nächsten Morgen.
- 5 Pläne mit steigendem Soll. Ein verfehlter Tag wird wiederholt.
- **Spielenden:**
  - Plan 5 erfüllt (drei Varianten je nach Volkswohl)
  - entlassen (Wut 100 %)
  - Skandal (Kommissar)
  - Infektion
  - Sibirien (drei verfehlte Pläne in Folge)

**Weitere Systeme:**
- Zentrifuge (Timing-Minispiel, konzentriert Seren)
- Kryokammer (+Stabilität)
- Grammophon (Musik stabilisiert)
- Verkostungsautomat (Siegel = +Qualität)
- Rohrpost, Sonderwünsche, Sonderaufträge
- Baumodus (B) mit Maschinen wie Melkpumpe und Autosprüher
- Nebenzimmer: Lager, Umkleide, Schlafraum, Kantine, Direktorbüro
- Forschungslogbuch (L), Einsatzbesprechung und Einführung, Ultimativ-Seren mit Zwischensequenz
- Speichern zu Schichtbeginn (JSON)

**Level-Modus (D167, neu):** 5 kurze Level à ca. 1 Minute ohne Schichtuhr. Jedes Level hat ein festes Ziel und einen festen Vorrat und läuft mit Stoppuhr und Bestzeit. Er soll das Spiel für Showcases verständlicher machen. Die Werte stehen unter `levels` in Balancing.json, die Logik in `LevelLogic`.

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
| **F halten** | Station benutzen (Haltebalken) |
| G | Gegenmittel spritzen |
| L | Logbuch |
| B | Baumodus |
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
| Tests | ca. 181 EditMode-Tests (NUnit) in `Assets/_Project/Tests` |
| Grafik | Eigene Modelle aus Grundformen und Drehkörpern, Texturen von Poly Haven (CC0) und selbst erzeugt, gebackenes Licht, SSAO, Bloom, Fog. Drei Grafikstufen: Hoch, Mittel, Niedrig (`PC_RPAsset*.asset` in `Assets/Settings`) |
| Ton | Alle Klänge selbst erzeugt (`Tools/gen_audio.py`) |

### Ordner `Assets/_Project/Scripts`
| Ordner | Inhalt |
|---|---|
| `Core/` | GameManager, GameState, EventBus, GameClock, GameSettings (PlayerPrefs), GraphicsQuality, Speichern |
| `Config/` | **generierte** Datenklassen zu Balancing.json (nicht von Hand ändern, siehe unten) und TextDatabase |
| `Lab/` | Chamber, Animal, AnimalVisuals (Mutation, Animation), Formula, Seren, Regal |
| `Stations/` | Mischstation, Pult, Zentrifuge, Kryo, Grammophon, Verkostung, Rohrpost, Laken, Bestellterminal, Lager … |
| `Build/` | Baumodus und Maschinen |
| `Day/` | DayCycle, DayLogic, Quote, Wünsche, Aufträge, Einführung, LevelLogic |
| `Inspection/` | Kommissar, InspectionLogic |
| `News/` | Staats-TV |
| `Player/` | FirstPersonController, InteractionSystem, `IInteractable` |
| `UI/` | HUD, Panels, Menüs, Einstellungen, Logbuch, Endbildschirm |
| `Audio/` | AudioService |
| `Debug/` | Debug-Menü, PerfProbe (FPS-Messung im Build mit `-perflog`) |
| `Editor/` | BalancingImporter und **Blockout-Builder**, die Halle, Stationen, Tiere, HUD und Systeme per Code aufbauen |

### Architekturprinzipien
- **Reine Logikklassen** ohne Unity-Abhängigkeit (z. B. `Formula`, `DayLogic`, `InspectionLogic`, `LevelLogic`) mit Unit-Tests, dazu dünne MonoBehaviours für die Darstellung.
- Kommunikation über den **`EventBus`** statt Querverweise.
- Interaktion einheitlich über `IInteractable.GetPrompt(out text, out canUse, out holdTime)` und `Execute()`.
- Alle Zeit läuft über `GameClock` (pausierbar, Zeitraffer im Debug-Menü).
- **Die Szene ist generiert:** Menü *Plan erfüllt > Labor-Blockout bauen* baut `Lab.unity` aus den Editor-Skripten in `Scripts/Editor/Blockout/` neu (`LabBlockoutBuilder`, `LabStationFactory`, `HudBuilder`, `AudioBuilder` …). Änderungen an Aufbau, Layout oder UI gehören in diese Builder, nicht nur in die Szene.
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
6. Eine Aufgabe bzw. Phase pro Auftrag. Am Ende gehört eine Zeile in `Docs/Fortschritt.md`. Eigene Entscheidungen kommen als **Dxxx** in `Docs/Entscheidungen.md`, die nächste freie Nummer ist **D169**.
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
  - den Ordner `.claude/`
- Balancing.json und andere JSON-Dateien haben **CRLF-Zeilenenden**, die beim Bearbeiten erhalten bleiben müssen.
- Nach jeder Änderung an Balancing.json den Importer laufen lassen, sonst sieht das Spiel die neuen Werte nicht.
- Prefab-Instanzen (HUD) **nicht in der Szene** umbauen, das erzeugt riesige Szenen-Diffs. Stattdessen das Prefab ändern oder über die Builder neu erzeugen.
- Ein vollständiger Blockout-Neubau verlangt danach ein neues Lichtbacken. Das dauert lange.
- Ein Build nach Shader-Änderungen kann sehr lange dauern (neue Shader-Varianten).
- Im Editor wirkt das Bild pixelig, wenn die Game-View-Skalierung nicht auf 1x steht. Das ist kein Fehler im Spiel.

## 7. Aktueller Stand und Git

- Repository: `https://github.com/Afakani/Laborspiel.git`, Arbeitsbranch `main`. Daneben gibt es `origin/level-modus`.
- Kernspiel und alle Phasen aus dem GDD sind fertig.
- Zuletzt gebaut:
  - Mischstation mit 3 Hebeln statt Panel, Juice-Effekte (D164–D166)
  - neues Mischpult mit Stahlkesseln und roten Pilztastern
  - Level-Modus (D167)
  - Grafikstufe Mittel (D168)
- **Offen:**
  - Level-Modus und neue Mischstation noch nicht ausgiebig von Hand gespielt
  - Grafikstufe Mittel noch nicht auf dem Laptop gemessen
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
| `Docs/Entscheidungen.md` | alle Entscheidungen D1–D168 |
| `Docs/06_Prototyp_Referenz.html` | ursprünglicher Three.js-Browserprototyp (Referenz) |
| `Docs/07_*.png`, `Docs/08_*.png`, `Docs/Screenshots/` | Stil-Referenzen und Aufnahmen |
| `Docs/Credits.md` | Lizenzen (Schriften OFL, Texturen CC0) |
