# Verbesserungsplan – Grafik, Gameplay, Technik

Stand: 13.12.2026, nach Umbau-Phasen 1–10 und Entscheidungen D169–D193.
Das sind **Vorschläge**. Optische Änderungen und Balancing werden erst nach Zustimmung des Autors umgesetzt. Danach gilt: eine Phase pro Auftrag, Tests, Play-Test, Fortschritt.md und Entscheidungen.md wie gewohnt.

Reihenfolge nach Nutzen: erst sichern und messen, dann das, was Spieler am stärksten merken.

---

## Phase 0 – Sichern und Klarheit schaffen (zuerst, ca. 1 Sitzung)

| # | Punkt | Warum |
|---|---|---|
| 0.1 | **Git sichern:** Das lokale `main` ist 3 Commits vor GitHub, dazu gibt es 65 ungespeicherte Dateien (D191–D193, Lightmaps, Prefabs). Committen und pushen. | Bei einem Absturz oder Fehlgriff gehen sonst mehrere Tage Arbeit verloren. Ein Teamkollege sieht den Stand nicht. |
| 0.2 | **Widerspruch Grafik Mittel klären:** D168 sagt „SSAO halb“, D191 hat SSAO auf Mittel ganz abgeschaltet. Eine Variante festlegen und in Entscheidungen.md eintragen. | Die Doku soll stimmen. Ohne SSAO wirkt die Halle flacher. |
| 0.3 | **`Docs/Projektueberblick_KI.md` aktualisieren:** Baumodus, Rohrpost und Panels sind weg, dafür gibt es Tanks, Inventar, Klemmbrett (TAB), Linksklick/F, Kreativ-Modus und progressiven Plan. | Antigravity arbeitet sonst mit veraltetem Wissen. |
| 0.4 | **Kompletter Spieltest von Hand:** Kampagne Plan 1–3, Level-Modus 1–5, Einführung, Kreativ-Modus. Jeden Fehler und jede Stelle notieren, an der man nicht weiterweiß. | Viele Änderungen sind nur über den Autopiloten geprüft („noch nicht von Hand gespielt“). Diese Liste bestimmt die Prioritäten unten. |

## Phase 1 – Leistung auf dem Laptop messen und beheben

| # | Punkt | Details |
|---|---|---|
| 1.1 | **Messen auf dem MX330-Laptop** | Build mit `-perflog -perfstart` starten, je 1 Minute auf Hoch und Mittel spielen. Die `[Perf]`-Zeilen aus `Player.log` auswerten. Ziel sind 60 FPS auf Mittel. |
| 1.2 | **Draw Calls senken** | Zuletzt gemessen (vor D191): ca. 4 400 Draw Calls, 4 800 Schattenwerfer, ca. 4 Mio. Dreiecke pro Bild. Prüfen, ob der *GPU Resident Drawer* bzw. der SRP Batcher besser greift als das statische Batching, und kleine Deko pro Raum zu einem Mesh zusammenfassen. Das ändert nichts am Aussehen. |
| 1.3 | **LOD für Tiere und große Deko** | Die Kuh hat ca. 170 000 Dreiecke. Nur **in der Ferne** (z. B. Tier auf dem Band hinten) würde eine gröbere Stufe greifen, aus der Nähe bleibt alles wie jetzt. Die frühere globale Vergröberung war schlecht, das hier ist bewusst anders. Erst nach Freigabe. |
| 1.4 | **Schatten des Hauptlichts** | Schattenweite an die neue, kompaktere Halle anpassen (die Halle ist jetzt 28 m breit, die Weite steht auf 50 m). Das bringt mehr Schärfe bei gleicher Leistung. |

## Phase 2 – Gameplay: Verständlichkeit und Gefühl

| # | Punkt | Details |
|---|---|---|
| 2.1 | **Erste 2 Minuten mit Fremden testen** | 2–3 Leute ohne Erklärung spielen lassen und notieren, wo sie hängen bleiben (Klonen → Mischen → Tank → Pult → Sprühen). Danach Hinweise und Bodenführung gezielt nachschärfen. |
| 2.2 | **Vorschau vor dem Sprühen** | Am Pult anzeigen, was das eingesetzte Serum mit *diesem* Tier macht: Stabilität und Qualität vorher → nachher, dazu eine Risikofarbe. Das stärkt die Designsäule „Risiko gegen Ertrag“, weil die Entscheidung bewusst wird. |
| 2.3 | **Juice auf den ganzen Kreislauf ausdehnen** | Die Mischstation hat schon Juice (D166). Dasselbe für Klonen (Materialisierung, Ton), Produktion (Milch fließt sichtbar, kleine +t-Anzeigen), Verarbeitung (Fleisch-Stempel, Münzklang), „Plan erfüllt“ (Fanfare, Konfetti aus Propagandazetteln) und die Explosion (Vorwarnung, Bildschirmwackeln, Zeitlupe). |
| 2.4 | **Kommissar spannender machen** | Die Ankündigung gibt es schon. Ergänzen: hörbare Schritte, Rotlicht-Countdown, eventuell ein kurzes „Laken ziehen“ unter Zeitdruck. Damit wird der Kommissar zu einem Moment, nicht nur zu einem Zustand. |
| 2.5 | **Showcase-Modus festlegen** | Klären, ob auf der Ausstellung der Level-Modus oder Plan 1 der Kampagne gezeigt wird. Den gewählten Modus nach dem Spieltest feinjustieren. Mengen und Zeiten nur nach Rückfrage. |
| 2.6 | **Backlog (später)** | Zwischensequenz „Lage der Nation“, Zufallsereignisse pro Schicht, Schaf/Wolle (siehe `Ideen.md`). Erst wenn 2.1–2.4 sitzen. |

## Phase 3 – Grafik: Atmosphäre und Charme

| # | Punkt | Details |
|---|---|---|
| 3.1 | **Dunst und Lichtkegel** | Volumetrischer Dunst fehlt seit Phase 1 (URP hat keinen eingebauten). Günstige Lösung: weiche Lichtkegel-Meshes unter den Deckenlampen und in der Kammer, dazu langsam schwebende Staubpartikel. Das passt genau zur Art Direction („Dunst in der Luft“). |
| 3.2 | **Tiere lebendiger** | Blinzeln, Ohrenzucken, Schwanzwedeln, Kopf zum Spieler drehen, kurzes Muhen beim Klonen. Die Tiere tragen den Humor, deshalb lohnt sich hier die meiste Zeit. Die Meshes bleiben unverändert. |
| 3.3 | **Oberflächen brechen** | Decals für Rost, Ölflecken, Pfützen unter dem Band, Kratzer am Pult und Fußspuren. Große glatte Flächen wirken sonst nach Blockout. |
| 3.4 | **Licht nach Zustand** | Die Halle reagiert sichtbar: Wut des Direktors färbt das Licht rötlich, beim Kommissar kommt Rotlicht, bei Infektion ein grüner Schleier, beim Stromausfall Flackern. Teilweise ist das schon da, es soll vereinheitlicht werden. |
| 3.5 | **HUD-Prüfung** | Nach den vielen Umbauten alle Anzeigen bei 1600 × 900 und 1920 × 1080 abfotografieren: Überlappungen, Schriftgrößen, gleicher Stil (Industrieschild, Creme/Gelb/Rot). |

## Phase 4 – Technik: Stabilität für die Abgabe

| # | Punkt | Details |
|---|---|---|
| 4.1 | **Automatischer Rauchtest** | Der Autopilot spielt nach jedem Build eine Schicht und einen Level durch und schreibt Fehler und FPS in eine Datei. So fällt ein kaputter Build sofort auf. |
| 4.2 | **Spielstände nach dem Umbau** | Alte `spielstand.json` (mit Baumodus und Rohrpost) laden, prüfen, dass nichts abstürzt, und zur Not sauber neu starten. |
| 4.3 | **Versionsnummer und Absturzlog** | Version im Hauptmenü anzeigen, `Player.log` bei Fehlern leicht auffindbar machen. Das hilft bei Rückmeldungen von Testern. |
| 4.4 | **Rauschdateien ausschließen** | Prüfen, ob TMP-SDF-Assets und `UniversalRenderPipelineGlobalSettings.asset` sauber ignoriert oder festgeschrieben werden können, damit Commits nicht jedes Mal Rauschen enthalten. |

---

## Empfohlene Reihenfolge

1. Phase 0 komplett (vor allem **0.1 Git sichern** und **0.4 Spieltest**)
2. 1.1 Laptop messen, danach je nach Ergebnis 1.2–1.4
3. 2.1 Fremdtest, dann 2.2 Vorschau und 2.3 Juice
4. 3.1 Dunst und 3.2 Tiere, also das, was auf Screenshots und auf der Ausstellung am meisten auffällt
5. Rest nach Zeit
