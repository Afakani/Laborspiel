# Umbauplan: Map-Layout, Fließband-Ablauf und Interaktion

Verbindlicher Phasenplan für den Umbau von „Plan erfüllt“ (Stand: 09.12.2026, ab Entscheidungsnummer **D169**).
So geschrieben, dass jeder KI-Assistent (Antigravity, Claude o. ä.) nahtlos an jeder Phase anknüpfen kann.

**Verbindliche Regeln aus `Docs/Projektueberblick_KI.md`:**
- Sprache: Deutsch, kurz, klar, ehrlich, **keine Emojis**. Code-Bezeichner englisch, Kommentare kurz auf Deutsch.
- Keine hartcodierten Spielwerte oder UI-Texte: Werte in `Assets/_Project/Data/Json/Balancing.json` (CRLF erhalten!), Texte in `Assets/_Project/Data/Json/Texte_de.json` (CRLF erhalten!).
- Neue Felder in `Balancing.json` immer zuerst in `Tools/gen_config.py` eintragen und Generator ausführen:
  `python Tools/gen_config.py Assets/_Project/Scripts/Config`
- Nach jeder JSON-Änderung im Unity-Editor `Plan erfüllt > Balancing importieren` ausführen.
- Szenenänderungen gehören immer in die Builder unter `Assets/_Project/Scripts/Editor/Blockout/` bzw. `LookDev*.cs`, nicht nur direkt in `Lab.unity`.
- Eine Phase pro Auftrag. Nach jeder Phase: Kompilieren + Konsole prüfen, EditMode-Tests ausführen, Play-Mode-Prüfung (möglichst mit Screenshot), Eintrag in `Docs/Fortschritt.md` und Entscheidung `Dxxx` in `Docs/Entscheidungen.md`.
- **Bei offenen Fragen immer vorab beim Autor nachfragen, nichts eigenmächtig entscheiden.**
- Committen/Pushen nur auf ausdrücklichen Wunsch.

---

## 1. Festgelegte Zielrichtung (Autor-Vorgaben)

1. **Baumodus komplett entfernen:** Kein `BuildGrid`, keine Taste `B`, kein Baumodus-HUD. Option 2 (feste Upgrades am Bestellterminal) bleibt für später offen.
2. **Kompaktere Halle ohne große Leerflächen:** Durch Wegfall des Bau-Rasters die Halle seitlich/räumlich sinnvoller schneiden, damit keine ungenutzten Flächen entstehen.
3. **Durchgehendes Förderband (Fließbandarbeit Links -> Mitte -> Rechts):**
   - Förderband läuft komplett von der linken Wand bis zur rechten Wand durch (inkl. Glaskammer B-12 in der Mitte).
   - **Links:** Interaktive Klon-Station (Kuh/Huhn direkt per Button oder Hebel) + Mischstation direkt im Arbeitsfluss.
   - **Mitte (Pult & Glaskammer):** Gemixtes Serum als physischer Tank am Pult einsetzen -> Serum starten (erst nach Einsetzen möglich) -> dazu **Weiter**-Knopf (Tier fährt nach rechts ab) und **Vernichten**-Knopf (Not-Stopp).
   - **Rechts:** Band läuft bis an die rechte Wand durch. Was am Ende statt der aktuellen Box-Verarbeitung passiert, bleibt bewusst erstmal offen.
4. **Sibirien-Rolltor (Stasi-Nische, D162) umplatzieren:** Muss weg von hinten rechts (dort stört das durchgehende Band/Maschinen). Ziel ist eine Position mit komplett freier Sichtachse und Platz für Kamera und Inszenierung (Vorschlag: **linke Seitenwand** zwischen Mischstation und Rückwand).
5. **Physischer Serum-Tank-Kreislauf + Inventarleiste unten:**
   - Mischstation füllt gemischtes Serum in einen tragbaren Tank.
   - Spieler hebt Tank mit `F` auf -> landet in Inventarleiste unten am Bildschirm (mehrere Seren tragbar).
   - Spieler setzt ausgewählten Tank mit `F` in einen Tank-Steckplatz am Pult ein.
   - Sprühen am Pult ist erst möglich, wenn ein gefüllter Tank eingesetzt ist.
6. **Steuerung trennen (`Linksklick` vs. `F`):**
   - **`F`:** Aufheben, Tragen, Einsetzen, Ablegen (Tanks aufnehmen/einsetzen, ggf. Lager/Kisten).
   - **Linksklick (LMB):** Direkte Bedienung (Hebel umlegen, Knöpfe drücken, Klonen, Gas starten, Weiter, Vernichten, Laken, Maschinen schalten).
7. **Ego-Hand:** Einfache, normale Faust (schlichte Low-Poly-Blockout-Form, keine Spritze, kein High-Poly-Anspruch).
8. **Optisches Aufräumen:**
   - Kabel hinter dem Pult/Mischpult sauber und logisch verlegen (keine komischen Luftbögen).
   - Schilder ausdünnen und Überlappungen beheben (`VERKOSTUNG`/`VERARBEITUNG`, `WUT`-Skala/Banner, Rohrpost-Rohr/Rückwand-Banner).
   - Warnstreifen über den Nebenzimmer-Türen entfernen (höchstens am Lager belassen).
   - Verlorenen Schreibtisch rechts unter dem Fenster entfernen.
   - Laken-Rolle auf dem Pult von der `KAMMER`-Checkliste wegrücken.

---

## 2. Geklärte Entscheidungen (Autor-Antworten)

| Nr. | Betrifft | Festgelegte Entscheidung | Status |
|---|---|---|---|
| **Q1** | Phase 1 | **Sibirien-Rolltor / Liefergate:** Kommt an die **linke Seitenwand** hinten (zwischen Rückwand/Kiste und Deko-Regalen, weit hinter dem Förderband bei `z = 0`). Dient optisch als Liefergate und für das Sibirien-Ende. Plakate/Regale dort entsprechend anpassen. | Geklärt |
| **Q2** | Phase 1 | **Hallenbreite & Nebenzimmer:** Haupthalle schmaler machen (`sideWallX` reduzieren), Förderband trotzdem komplett von linker Wand bis rechter Wand ziehen. **Nebenzimmer nicht kleiner machen**, nur besser aufteilen (z. B. tiefer in den Anbau / sauber aufgeteilt). | Geklärt |
| **Q3** | Phase 3 | **Klon-Station links:** **Zwei größere Knöpfe nebeneinander** – einer mit einfachem, nicht detailliertem Kuh-Symbol, einer mit einfachem Huhn-Symbol. | Geklärt |
| **Q4** | Phase 4 | **Pult-Tank-Steckplätze:** Erstmal **1 Steckplatz** (1 Gemisch gleichzeitig ladbar). | Geklärt |
| **Q5** | Phase 4 | **Inventarleiste & Maschinen:** **6 Slots** in der Inventarleiste unten. Zentrifuge, Kryokammer und Verkostung ebenfalls auf Tank-Einsetzen (`F`) umstellen. | Geklärt |

**Stil-Vorgabe:** Propaganda, Direktor-Tafel und Schilder dürfen verschoben und aufgeräumt werden – der **bedrückende industrielle Eindruck mit dem satirisch-dummen Propaganda-Flair und dem dicken Direktor** muss aber zwingend erhalten bleiben.

---

## 3. Phasenplan

### Phase 1 – Baumodus entfernen, Map-Layout neu & optisches Aufräumen
**Status:** `[x] Erledigt (D169, 09.12.2026)`

**Ziel:** Baumodus vollständig deaktivieren/entfernen, Halle auf den neuen Fließband-Grundriss umbauen, Förderband von Wand zu Wand ziehen, Sibirien-Rolltor umplatzieren, Kabel am Pult korrigieren, Schilder/Warnstreifen/Fenster-Ecke aufräumen.

**Betroffene Dateien:**
- Daten & Config:
  - `Assets/_Project/Data/Json/Balancing.json` (`layout.room`, `layout.playerArea`, `layout.belt`, `layout.stations`, `layout.rooms`, `siberia`, `inspector.startX/endX`)
  - `Assets/_Project/Data/Json/Texte_de.json` (ggf. Menü-/Tasten-Hinweise ohne Baumodus)
  - `Tools/gen_config.py` (falls neue Felder nötig, z. B. `siberia.gateYaw` für gedrehtes Rolltor an der Seitenwand)
- Baumodus deaktivieren / entfernen:
  - `Assets/_Project/Scripts/Editor/Blockout/LabBlockoutBuilder.cs` (`BuildGrid` / `BuildModeBuilder` entfernen)
  - `Assets/_Project/Scripts/Build/BuildMode.cs`, `BuildSystem.cs` (sauber deaktivieren oder aus Scene/Systems entfernen; EditMode-Tests in `Assets/_Project/Tests/` prüfen, welche `BuildLogic`-Tests ggf. angepasst/entfernt werden müssen)
  - `Assets/_Project/Scripts/UI/` (Baumodus-Leiste / Hinweis Taste `B` aus HUD/Einstellungen/Tastenbelegung ausblenden)
- Layout, Band & Sibirien:
  - `Assets/_Project/Scripts/Editor/Blockout/LabEnvironmentBuilder.cs` (Hallenbreite, linke Wand-Öffnung/Nische, Fenster-Ecke aufräumen)
  - `Assets/_Project/Scripts/Editor/Blockout/LabWingBuilder.cs` (Warnstreifen über Nebenzimmer-Türen entfernen außer ggf. Lager; Zimmerbreiten bei schmalerer Halle anpassen)
  - `Assets/_Project/Scripts/Editor/Blockout/LabChamberBuilder.cs` (Förderband komplett von `-sideWallX` bis `+sideWallX` mit Wand-Durchlässen links und rechts)
  - `Assets/_Project/Scripts/Editor/Blockout/SiberiaBuilder.cs` & `Assets/_Project/Scripts/Stations/SiberiaCinematic.cs` (Rolltor + Stasi-Männer + Kamera drehbar/auf neue Position an linker Wand ausrichten)
- Optik, Kabel & Schilder:
  - `Assets/_Project/Scripts/Editor/LookDevPult.cs` (Kabel hinter dem Pult sauber verlegen; Laken-Rolle von der `KAMMER`-Checkliste wegrücken)
  - `Assets/_Project/Scripts/Editor/LookDevDecor.cs` & `LookDevHall.cs` (verlorenen Schreibtisch unter dem Fenster entfernen; Deko-Regale an der neuen Rolltor-Stelle entfernen; Banner hinter `WUT`-Skala und hinter Rohrpost-Rohr bereinigen)
  - `Assets/_Project/Scripts/Editor/Blockout/LabStationFactory.cs` (Schilder ausdünnen: große Schilder nur für Kernstationen, `VERKOSTUNG` tiefer/kleiner ans Gerät, Nebenstationen dezenter)

**Abnahmekriterien Phase 1:**
- [ ] `BuildGrid` und Baumodus sind in Spiel, HUD und Szene vollständig weg.
- [ ] Förderband läuft nahtlos von der linken Wand durch die Kammer bis zur rechten Wand; Tier fährt sauber bis zum neuen Ein-/Auslass.
- [ ] Sibirien-Rolltor steht an der vereinbarten Position mit freier Sichtachse; Sibirien-Cinematic im Debug/Play Mode getestet.
- [ ] Kabel hinter dem Pult wirken sauber und geerdet; `KAMMER`-Checkliste am Pult ist komplett lesbar.
- [ ] Keine Schilder-Überlappungen (`VERKOSTUNG`/`VERARBEITUNG`, `WUT`/Banner, Rohrpost/Banner), keine Warnstreifen an den 4 Nebenräumen, kein verlorener Schreibtisch unter dem Fenster.
- [ ] Konsole ohne Fehler, alle EditMode-Tests grün, Play-Mode-Screenshots aus Spawn-, Links-, Rechts- und Rückwand-Sicht geprüft.
- [ ] Eintrag in `Docs/Fortschritt.md` und `Docs/Entscheidungen.md` (`D169`).

---

### Phase 2 – Steuerung trennen (`Linksklick` vs. `F`) & einfache Faust
**Status:** `[x] Erledigt (D170, 09.12.2026)`

**Ziel:** Klare Zweiteilung der Interaktion zwischen Bedienen (**Linksklick**) und Aufheben/Einsetzen (**`F`**), dazu schlichte Blockout-Faust im Viewmodel.

**Betroffene Dateien:**
- Eingabe & Interaktion:
  - `Assets/_Project/Scripts/Player/InputReader.cs` (neben `InteractHeld` (`F`) ein `UseHeld` / `UsePressed` für Linksklick; Maus-Klick nur aktiv, wenn kein Menü/Pause offen und Cursor gelockt)
  - `Assets/_Project/Scripts/Player/KeyBindings.cs` (beide Aktionen sauber benannt und rebindbar)
  - `Assets/_Project/Scripts/Player/IInteractable.cs` & `Interactable.cs` (neues Feld/Property `InteractAction Action { get; }` mit `Use` (LMB) vs. `Carry` (`F`))
  - `Assets/_Project/Scripts/Player/InteractionSystem.cs` (prüft je nach `current.Action` die passende Taste; hält bestehende Haltebalken-Logik stabil)
  - Alle Stationen unter `Assets/_Project/Scripts/Stations/` (Zuweisung: Hebel/Knöpfe/Laken/Maschinen = `Use` (LMB); Aufnehmen/Einsetzen = `Carry` (`F`))
  - `Assets/_Project/Scripts/UI/` (Prompt zeigt eindeutig `[LMB]` oder `[F]` statt immer dieselbe Taste)
  - `Assets/_Project/Data/Json/Texte_de.json` (Prompt-Vorlagen und Einführungstexte anpassen)
- Ego-Hände:
  - `Assets/_Project/Scripts/Editor/Blockout/PlayerBuilder.cs` (einfache, klar lesbare Blockout-Faust für rechte/linke Hand ohne High-Poly-Ballast)
  - `Assets/_Project/Scripts/Player/ViewModelHands.cs` (Bewegung beim Laufen, Drücken/Ziehen bei LMB, Greifen bei `F`)

**Abnahmekriterien Phase 2:**
- [ ] Linksklick bedient Hebel/Knöpfe/Stationen, `F` bedient Aufheben/Einsetzen-Ziele.
- [ ] UI-Menus, Pause, Logbuch und Einstellungen werden durch Linksklick-Interaktion nicht gestört.
- [ ] Prompt zeigt immer die korrekte Taste (inkl. Rebind-Unterstützung).
- [ ] Einfache Faust ist im Play Mode sauber sichtbar und animiert.
- [ ] Konsole ohne Fehler, alle EditMode-Tests grün, Play-Mode-Test + Eintrag in `Docs/Fortschritt.md` / `Docs/Entscheidungen.md`.

---

### Phase 3 – Interaktives Klonen & direkte Pult-Bedienung (ohne Panel)
**Status:** `[x] Erledigt (D171, 09.12.2026)`

**Ziel:** Der Kernkreislauf läuft komplett physisch im Raum ab – wie Fließbandarbeit ohne abstrakte Menüs.

**Betroffene Dateien:**
- Klon-Station links am Band:
  - `Assets/_Project/Scripts/Editor/LookDevMachines.cs` / `LabStationFactory.cs` (physische Knöpfe oder Hebel für **KUH** und **HUHN** direkt an `Station_clone`, gut erreichbar vom Laufweg)
  - Neues Skript `Assets/_Project/Scripts/Stations/CloneTrigger.cs` (o. ä.): `Interactable` mit `Use` (LMB), startet Klonen direkt über bestehende `Chamber`-/`GameManager`-Logik, inkl. Animation & Sound
- Pult in der Mitte:
  - `Assets/_Project/Scripts/Stations/ControlPanel.cs` & `PultLevers.cs` (aufteilen in einzelne physische `Interactable`-Ziele direkt am Pult, analog zu `MixingLever` aus D164):
    - **GAS / SERUM STARTEN** (LMB) – löst Sprühen aus (wird in Phase 4 an eingesetzten Tank gekoppelt)
    - **WEITER** (LMB) – schickt Tier über das Band nach rechts zur Verarbeitung
    - **VERNICHTEN** (LMB, roter Pilztaster) – Not-Stopp / Vernichtung
  - `Assets/_Project/Scripts/Editor/LookDevPult.cs` (klare Beschriftung und Animation der 3 Bedienelemente; altes Pult-Panel entfällt im normalen Spielfluss)
- Einführung & Autopilot:
  - `Assets/_Project/Scripts/Day/TutorialLogic.cs` & `Assets/_Project/Scripts/Debug/DebugAutoPlay.cs` (auf neue Klon-/Pult-Bedienung abstimmen)

**Abnahmekriterien Phase 3:**
- [ ] Kuh und Huhn lassen sich direkt an der Klon-Station links per Linksklick klonen und fahren auf dem Band in die Kammer.
- [ ] Am Pult funktionieren **Serum starten**, **Weiter** und **Vernichten** direkt per Linksklick mit klarer Animation und Ton – ohne Pult-Popup-Panel.
- [ ] Konsole ohne Fehler, EditMode-Tests grün, kompletter Durchlauf Kuh + Huhn im Play Mode geprüft, Doku aktualisiert.

---

### Phase 4 – Physische Serum-Tanks, Inventarleiste unten & Pult-Steckplätze
**Status:** `[x] Erledigt (D172, 09.12.2026)`

**Ziel:** Mischen erzeugt einen physischen Serum-Tank -> mit `F` aufheben -> Inventarleiste unten -> mit `F` am Pult einsetzen -> erst dann am Pult sprühen.

**Betroffene Dateien:**
- Reine Logik (mit neuen EditMode-Tests):
  - `Assets/_Project/Scripts/Lab/SerumInventory.cs` (o. ä., reine C#-Klasse ohne Unity-Abhängigkeit: feste Slot-Anzahl aus `Balancing.json`, aktiver Slot, Hinzufügen/Entnehmen/Wechseln)
  - `Assets/_Project/Scripts/Lab/PultTankSlots.cs` (reine Logik für 1 oder 3 Steckplätze am Pult, Prüfen ob sprühbar, Verbrauch beim Sprühen)
  - Anpassung `Assets/_Project/Scripts/Core/GameState.cs` & Speichern/Laden (Inventar + eingesetzte Pult-Tanks sauber serialisieren)
- Mischstation (Ausgabe):
  - `Assets/_Project/Scripts/Stations/MixingOutput.cs` & `MixingOutputFx.cs`: nach `MISCHEN` steht ein sichtbarer, farblich passender Tank in der Ausgabe; Interaktion mit **`F`** (`Carry`) nimmt ihn ins Inventar auf.
- Inventarleiste im HUD:
  - `Assets/_Project/Scripts/Editor/Blockout/HudBuilder.cs` (bzw. neuer `HudInventoryBuilder.cs`): kompakte Hotbar unten mittig im `HUD.prefab` (Slots mit Tank-Farbe, `A/B/C`-Label, aktiver Rahmen, Slot-Nummer `1..N`).
  - `Assets/_Project/Scripts/UI/InventoryBarView.cs`: reagiert auf Mausrad / Tasten `1..N` und EventBus.
  - Optional: `ViewModelHands.cs` zeigt den aktuell ausgewählten Tank in der Hand (wenn Slot belegt) bzw. die leere Faust (wenn Slot leer).
- Pult-Steckplatz:
  - Neues Skript `Assets/_Project/Scripts/Stations/PultTankSlot.cs` (`Carry` / `F`): setzt ausgewählten Tank aus dem Inventar in den Pult-Steckplatz ein (oder nimmt ihn wieder raus).
  - `LookDevPult.cs`: die Tanks auf dem Pult sind echte visuelle Steckplätze (leer = offene Halterung/leeres Glas, eingesetzt = farbiger Tank mit Füllstand).
  - `GAS / SERUM STARTEN` am Pult ist nur nutzbar, wenn ein gefüllter Tank eingesetzt ist; sonst klarer Hinweis (`Texte_de.json`).

**Abnahmekriterien Phase 4:**
- [ ] Mischen füllt einen physischen Tank an der Mischstation; Aufheben mit `F` legt ihn in die Inventarleiste unten.
- [ ] Mehrere Seren lassen sich im Inventar sammeln und per Mausrad / Zahlentasten durchschalten.
- [ ] Einsetzen am Pult mit `F` macht den Tank sichtbar am Pult; ohne eingesetzten Tank ist Sprühen gesperrt.
- [ ] Speichern/Laden, Level-Modus (D167) und Einführung funktionieren mit dem neuen Tank-Kreislauf.
- [ ] Neue EditMode-Tests für Inventar & Pult-Steckplätze sind grün, Play-Mode-Durchlauf getestet, Doku aktualisiert.

---

### Phase 5 – Licht-Hierarchie, Bodenführung & Feinschliff
**Status:** `[x] Erledigt (D173, 09.12.2026)`

**Ziel:** Räumliche Lesbarkeit und Atmosphäre final schärfen, Performance-Ziel (60 FPS auf MX330, Stufe Mittel) halten.

**Betroffene Dateien:**
- `Assets/_Project/Scripts/Editor/Blockout/LabLightingSetup.cs` (Lichtfokus auf Kammer, Pult, Mischstation; Rückwand und 4 Nebenzimmer dunkler)
- `Assets/_Project/Scripts/Editor/LookDevHall.cs` (dezente Boden-Leitlinien / Kabelkanäle zwischen Klonen -> Mischen -> Pult -> Lager)
- Inaktive Stationen im Level-Modus / Tag 1 visuell sichtbar ausgeschaltet (dunkle Lampen, Schild aus)
- Abschließend Licht neu backen (`Plan erfüllt > Labor: Licht backen`)

**Abnahmekriterien Phase 5:**
- [ ] Blickführung beim Spawn zieht sofort auf Kammer, Pult und Mischstation.
- [ ] Keine Performance-Regression auf Grafikstufe Mittel.
- [ ] Konsole sauber, EditMode-Tests grün, Play-Mode-Screenshots dokumentiert, Doku aktualisiert.

---

## 4. Übergabe-Log (für Folge-Sessions / Claude / Antigravity)

> Nach jeder abgeschlossenen Phase hier 2–3 Zeilen ergänzen.

- **09.12.2026 (Antigravity):** Plan erstellt (`Docs/Umbauplan_Map_und_Interaktion.md`). Q1–Q5 mit Autor geklärt.
- **09.12.2026 (Antigravity):** **Phase 1 erledigt (D169).** Baumodus/BuildGrid entfernt, Halle `sideWallX = 14`, Anbau `wing.depth = 8.5`, Band Wand-zu-Wand (`-14..+14`), Sibirien-/Liefertor an linker Wand (`gateYaw = -90`), Pult-Schläuche in Verteiler + Bodenkanal, Schilder/Banner/Warnstreifen/Fenster-Ecke aufgeräumt. 181/181 EditMode-Tests grün, Konsole sauber.
- **09.12.2026 (Antigravity):** **Phase 2 erledigt (D170).** Steuerung getrennt (`InteractAction.Use` = Linksklick, `InteractAction.Carry` = `F`), `PromptUI` zeigt `[LMB]` bzw. `[F]`, `MixingOutput` auf `F`, schlichte Blockout-Fäuste in `PlayerBuilder.BuildFist`. 181/181 EditMode-Tests grün, Konsole sauber.
- **09.12.2026 (Antigravity):** **Phase 3 erledigt (D171).** Physische Klon-Konsole links am Band mit zwei großen Knöpfen (`CloneButton`: Kuh & Huhn mit schlichter Silhouette), Pult auf direkte physische Bedienung ohne Panel umgestellt (`PultControl`: `VERNICHTUNG`, `GAS`, `WEITER`). 181/181 EditMode-Tests grün, Konsole sauber.
- **09.12.2026 (Antigravity):** **Phase 4 erledigt (D172).** Physischer 1-Tank-Steckplatz `SERUM-TANK` am Pult (`PultTankSlot`, `PultTankLogic`, `Chamber.SprayPultTank`), 6-Slot-Inventarleiste unten im HUD (`InventoryBarView`, `1–6` / Mausrad), `GAS`-Hebel erst nach Tank-Einsetzen aktiv, Zentrifuge/Kryo/Verkostung auf `F` umgestellt. 184/184 EditMode-Tests grün, Konsole sauber.
- **09.12.2026 (Antigravity):** **Phase 5 erledigt (D173).** 3-Stufen-Lichthierarchie (`LabLightingSetup`, `LabWingBuilder`), `LightProbes` auf neue Hallenbreite angepasst, dezente Boden-Leitlinien (`LookDevHall.BuildFloorGuides`), Licht-Bake angestoßen. 184/184 EditMode-Tests grün, Konsole sauber. **Alle 5 Phasen des Umbauplans sind abgeschlossen.** Offen für später: besseres Verarbeitungs-Ende rechts (statt Box) sowie ggf. feste Upgrades am Bestellterminal (Option 2).
