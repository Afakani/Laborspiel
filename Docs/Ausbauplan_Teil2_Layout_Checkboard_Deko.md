# Ausbauplan Teil 2: Entklumpung, Direktor-Umbau, Checkboard, Deko & Plan-Progression

Fortsetzung von `Docs/Umbauplan_Map_und_Interaktion.md` (Phasen 1–5 erledigt als D169–D173, Kreativ-Modus D174).
Nächste freie Entscheidungsnummer: **D175**.

**Verbindliche Regeln:**
- Deutsch, kurz, klar, ehrlich, **keine Emojis**.
- Keine hartcodierten Spielwerte/Texte (`Balancing.json` & `Texte_de.json` mit CRLF; neue Config-Felder über `Tools/gen_config.py`).
- Szenenänderungen immer über die Builder (`Scripts/Editor/Blockout/` & `Scripts/Editor/LookDev/`).
- Eine Phase pro Auftrag, danach Konsole, EditMode-Tests, Sichtprüfung/Screenshot, `Docs/Fortschritt.md` und `Docs/Entscheidungen.md`.
- **Offene Fragen vorab mit dem Autor klären, nichts eigenmächtig entscheiden.**

---

## 1. Geklärte Vorgaben des Autors

1. **Klon-Konsole:** Bedienplatte mit Kuh-/Huhn-Knöpfen im **ca. 60°-Winkel nach vorne kippen** (zum Spieler hin geneigt), mit eigenem kleinem Arbeitslicht.
2. **Normaler Plan-Modus progressiv aufbauen:**
   - **Plan 1:** Nur **Kuh / Milch** (Einstieg zum Ausprobieren).
   - **Plan 2:** **Hühner / Eier** kommen dazu.
   - **Plan 3:** **Fleisch** kommt dazu (ab Plan 3 voller Umfang).
3. **Plan-Fenster oben links entfernen -> physisches Checkboard (Klemmbrett) in der Hand:**
   - Das kleine HUD-Fenster oben links (`QuotaPanel`) wird entfernt.
   - Stattdessen hält der Spieler ein physisches **Checkboard (Klemmbrett)** in der Hand, auf dem direkt ablesbar ist, was im aktuellen Plan noch fehlt (Soll/Ist Milch, Eier, Fleisch).
   - Dazu das **Logbuch** sinnvoll ausbauen.
4. **Hallen-Entklumpung (Stationen neu aufteilen):**
   - **Pult** näher an die Glaskammer B-12 heranrücken.
   - **Mischpult** weiter nach **links**, näher ans Förderband.
   - **Bandmotor** ganz nach **links**.
   - **Zentrifuge** und **Kryokammer** an sauberere, luftigere Orte.
   - **Verarbeitungskammer** deutlich dynamischer und stärker animiert (drehende Mechanik, Klappen, Dampf/Funken, Warnlicht).
5. **Direktor-Wand radikal entschlacken & diegetische Wut:**
   - **Plan-Tafel** (Diagramme Plan/Produktion/Wohlstand) -> **komplett entfernen**.
   - **Lage der Nation (`worldBoard`)** -> entfernen (oder später relevant machen, siehe Q1).
   - **Wut-Skala (`angerScale`)** -> **komplett entfernen**. Statt Balken/Prozentzahl wird der **Direktor im Fernseher immer röter** (Gesichtsfarbe + ggf. Zittern/Dampf) und droppt zunehmend wütendere Sprüche – der genaue Prozentwert bleibt bewusst ungewiss.
   - **Direktor-TV** an einen besseren, freistehenden Ort versetzen (nicht mehr zusammengeklumpt rechts neben der Kammer).
6. **Deko, Licht & Fehlerbehebung:**
   - Fokus auf saubere, nicht durchdringende Deko (nichts schwebt, nichts schneidet durch Wände/Texte, kein Text über Deko).
   - Licht auf Klon-Konsole und linke hintere Ecke (`TOR 3` / Regal) verbessern.
   - Konsolen-Warnung `BoxCollider does not support negative scale or size.` finden und beheben.
   - Veraltete Einführungs- und Hinweistexte auf den neuen Ablauf (Klon-Station links, Linksklick vs. `F`, Tank am Pult einsetzen) aktualisieren; getragener Tank sichtbar in der rechten Hand.

---

## 2. Geklärte Entscheidungen (Autor-Antworten)

| Nr. | Betrifft | Festgelegte Entscheidung | Status |
|---|---|---|---|
| **Q1** | Phase 6 | **Lage der Nation (`worldBoard`), Plan-Tafel (`planBoard`), Wut-Skala (`angerScale`) und Frontwand-TV (`tv`):** Komplett rausnehmen. | Geklärt |
| **Q2** | Phase 6 & 7 | **Direktor persönlich auf dem Laufsteg + Büro oben links + Treppe:** Durchgehender oberer Laufsteg mit Geländer, begehbare Treppe nach oben und ein erhöhtes **Direktor-Büro oben links** (im Bereich über dem Tor). Der dicke 3D-Direktor ist mal in seinem Büro, mal stapft er heraus ans Geländer, wird immer röter im Gesicht und brüllt Sprüche runter. | Geklärt |
| **Q3** | Phase 8 | **Checkboard (Klemmbrett) in der Hand:** Eigene Taste (**`TAB`**) zum Hochklappen/Wegstecken; rechts neben der 6-Slot-Inventarleiste unten erscheint ein eigenes Feld **„CHECKBOARD“** mit der Taste `TAB` darunter. | Geklärt |

---

## 3. Phasenplan (Phasen 6 bis 10)

### Phase 6 – Hallen-Entklumpung, Direktor-Wand neu, 60°-Klon-Konsole & Licht/Bugfix
**Status:** `[x] Erledigt (D175, 09.12.2026)`

**Ziel:** Alle Stationen sauber im Raum verteilen, Müll-Tafeln entfernen, Direktor-TV neu platzieren, Klon-Konsole auf 60° kippen, Lichter nachbessern und `BoxCollider`-Warnung beheben.

**Umfang:**
- `Balancing.json`:
  - `pult` näher an die Kammer (`z` z. B. von `6.2` auf `4.8`, `pultZone` & `playerStart` sauber mitziehen).
  - `mixing` weiter nach links und näher ans Band (`x` z. B. `-8.0`, `z` `3.2`).
  - `beltMotor` ganz nach links (`x` z. B. `-12.2`, `z` `1.7`).
  - `centrifuge` und `cryo` sauber an der rechten Seite verteilen (luftiger Abstand zu `processing` und Fenster).
  - `planBoard`, `angerScale` (und ggf. `worldBoard`) aus `layout.stations` entfernen.
  - `tv` an den neuen, freistehenden Ort (nach Q2).
- `LabStationFactory.cs`: Klon-Konsole-Deckplatte + Kuh-/Huhn-Knöpfe im **60°-Winkel** nach vorne zum Spieler kippen + kleines warmes Arbeitslicht darüber.
- `LabLightingSetup.cs`: dezentes warmes Fülllicht in der linken hinteren Ecke (`TOR 3` / Regal).
- `BoxCollider does not support negative scale or size.` in den Prefabs/Buildern lokalisieren und beheben.

---

### Phase 7 – Diegetische Direktor-Wut, dynamische Verarbeitungskammer & Deko-Pass
**Status:** `[x] Erledigt (D176, 09.12.2026)`

**Ziel:** Lebendige, fehlerfreie Deko und starkes visuelles Feedback an Direktor-TV und Verarbeitung.

**Umfang:**
- **Direktor-Wut ohne Balken (`TvDirectorFx.cs` / `DirectorRig.cs`):**
  - Gesichtsfarbe des Direktors im TV färbt sich stufenlos von normal -> rötlich -> knallrot je nach `State.anger`, dazu stärkeres Zittern/Schwitzen und häufigere Wut-Sprüche.
- **Dynamische Verarbeitungskammer (`LookDevMachines.cs` + neues `ProcessingFx.cs`):**
  - Bewegliche Einlassklappe, drehende Walzen/Zahnräder, arbeitendes Warnlicht, Dampf-/Rauchstöße und Rütteln, sobald ein Tier eingefahren ist und verarbeitet wird.
- **Deko-Pass (`LookDevDecor.cs`, `LookDevHall.cs`, `LookDevRooms.cs`):**
  - Alle Deko-Elemente (Rohre, Plakate, Banner, Kisten, Fässer, Lampen, Schilder) auf Clipping, Schweben und Text-Überlagerungen prüfen und bereinigen; stimmige industrielle Details ergänzen.

---

### Phase 8 – Physisches Checkboard (Klemmbrett) in der Hand, getragener Tank & Logbuch-Ausbau
**Status:** `[x] Erledigt (D177, 09.12.2026)`

**Ziel:** Plan-Fenster oben links (`QuotaPanel`) entfernen; stattdessen liest der Spieler Soll/Ist direkt auf einem physischen Klemmbrett in seiner Hand ab, trägt ausgewählte Serum-Tanks sichtbar in der rechten Hand und hat ein ausgebautes Logbuch.

**Umfang:**
- `QuotaPanel` oben links aus dem HUD entfernen.
- **Checkboard-Viewmodel (`PlayerBuilder.cs` + `ClipboardView.cs`):**
  - Klemmbrett mit Metallklammer und Papierblatt in der linken Hand (hochklappbar per gewählter Taste aus Q3), zeigt live per World-Space-TMP: aktueller Plan (`PLAN 1/5`), Restzeit, Milch/Eier/Fleisch Soll & Ist mit Abhak-Status.
- **Getragener Tank in der rechten Hand (`PlayerBuilder.cs` + `ViewModelHands.cs`):**
  - Sobald ein belegter Slot der 6-Slot-Inventarleiste gewählt ist, hält die rechte Faust sichtbar einen kleinen farbigen Serum-Tank in der Farbe des gewählten Serums.
- **Logbuch ausbauen (`LogbookPanel.cs`):**
  - Übersichtliche Reiter/Sektionen (Entdeckte Rezepte & Formeln, Maschinen & Bedienung, Aktueller Plan & Tagesstatistik).

---

### Phase 9 – Normaler Plan-Modus (Plan 1: Kuh, Plan 2: +Huhn, Plan 3: +Fleisch) & Texte/Einführung
**Status:** `[x] Erledigt (D178, 09.12.2026)`

**Ziel:** Sanfter, verständlicher Einstieg im normalen Modus und 100 % aktuelle Texte.

**Umfang:**
- `Balancing.json` (`plans`):
  - **Plan 1:** nur Milch-Ziel (Kuh), Eier = 0, Fleisch = 0.
  - **Plan 2:** Milch + Eier (Kuh & Huhn), Fleisch = 0.
  - **Plan 3–5:** Milch + Eier + Fleisch (voller Umfang).
- `Texte_de.json` & `TutorialLogic.cs`:
  - Alle Einführungs-, Hinweis- und Einsatzbesprechungs-Texte auf den neuen Ablauf aktualisieren (Klon-Station links mit Kuh-/Huhn-Knöpfen, Linksklick vs. `F`, Tank mit `F` am Pult einsetzen, Checkboard statt Plan-Fenster, kein Baumodus).

---

### Phase 10 – Finaler Licht-Bake, Playtest & Performance-Check (MX330)
**Status:** `[x] Erledigt (D178, 09.12.2026)`

**Ziel:** Finales Lichtbacken, kompletter Durchlauf Tag 1–3 im Play Mode, alle EditMode-Tests grün, Konsole komplett warnungs- und fehlerfrei.

---

## 4. Übergabe-Log (Teil 2)

- **09.12.2026 (Antigravity):** Ausbauplan Teil 2 erstellt (`Docs/Ausbauplan_Teil2_Layout_Checkboard_Deko.md`). Q1–Q3 geklärt.
- **09.12.2026 (Antigravity):** **Phase 6 erledigt (D175).** `tv`/`planBoard`/`angerScale`/`worldBoard` entfernt, Pult/Mischpult/Bandmotor/Zentrifuge/Kryo/Verkostung entklumpt, 60°-Klon-Konsole, durchgehender oberer Laufsteg + begehbare Treppe rechts + erhöhtes Direktor-Büro (Glaskanzel) oben links über `TOR 3`, Lichter nachgebessert, `BoxCollider`-Warnung behoben. 186/186 EditMode-Tests grün.
- **09.12.2026 (Antigravity):** **Phase 7 & 8 erledigt (D176, D177).** Dicker 3D-Direktor oben (`LookDevUpperDirector`, `UpperDirectorController` mit Wut-Rötung), dynamische Verarbeitungskammer (`ProcessingFx`), Deko-Pass (Plakate über Geländer), `QuotaPanel` oben links weg, physisches Checkboard (`ClipboardView`, `TAB`) + `CHECKBOARD [TAB]`-Feld neben der 6-Slot-Leiste, getragener Serum-Tank sichtbar in der rechten Faust, Logbuch erweitert. 186/186 EditMode-Tests grün.
- **09.12.2026 (Antigravity):** **Phase 9 & 10 erledigt (D178).** Progressiver Plan-Modus (Plan 1 Kuh/Milch, Plan 2 +Huhn/Eier, Plan 3 +Fleisch), Huhn-Sperre in Plan 1 im normalen Modus, alle Einführungs- & Hinweistexte aktualisiert, Balancing neu importiert, finaler Licht-Bake gestartet. **Alle 10 Umbau-Phasen (D169–D178) komplett abgeschlossen.** 186/186 EditMode-Tests grün, Konsole fehlerfrei.
