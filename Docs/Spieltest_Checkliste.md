# Spieltest-Checkliste (Phase 0.4 im Verbesserungsplan)

Zum Abhaken beim Spielen **von Hand** (Build oder Editor mit Game-View-Skalierung 1x). Fehler und Hänger direkt unten in die Tabelle eintragen: Was passiert? Wo? Was hätte passieren sollen? Am besten mit Screenshot (Win + Umschalt + S).

## A. Start und Menü
- [ ] Hauptmenü: Kampagne, Level-Modus, Kreativ-Modus, Weiterspielen, Einstellungen, Beenden sichtbar und lesbar
- [ ] Einstellungen: Grafik Hoch/Mittel/Niedrig umschalten, Unterschied und Ruckeln notieren
- [ ] Einsatzbesprechung durchklicken: Stimmen die Texte mit dem neuen Ablauf überein (Klon-Station links, Linksklick/F, Tank, Pult, TAB)?

## B. Einführung (Kampagne, Plan 1)
- [ ] Klon-Konsole links finden und eine Kuh klonen (Linksklick)
- [ ] Kuh fährt auf dem Band in die Kammer, Tür schließt
- [ ] Mischstation: 3 Hebel ziehen, MISCHEN, Vor-Mischgefäß zeigt die Mischung
- [ ] Tank mit `F` aufnehmen: erscheint in der Inventarleiste und in der Faust
- [ ] Am Pult Tank mit `F` einsetzen, GAS per Linksklick: Sprühstrahlen, Tier wächst
- [ ] WEITER-Hebel: Tier fährt um die Kurve durch die Wand, Fleisch wird gutgeschrieben
- [ ] VERNICHTUNG (roter Pilzknopf) funktioniert
- [ ] TAB: Klemmbrett zeigt Plan und Ist-Werte
- [ ] An welcher Stelle wusstest du nicht weiter? (Zeit notieren)

## C. Kampagne Plan 1–3
- [ ] Schicht bis Ende spielen, Schichtende und Staats-TV-Sendung erscheinen
- [ ] Bestellterminal im Lager: bestellen, Lieferung kommt am nächsten Morgen
- [ ] Plan 2: Huhn-Knopf freigeschaltet, Eier werden sichtbar gelegt
- [ ] Plan 3: Fleisch-Soll erscheint
- [ ] Risiken: Hitze, Säure, Schweben, Bandriss, Explosion mindestens einmal ausgelöst (starke Mischung)
- [ ] Kommissar: Ankündigung, Laken über das Tier, Kontrolle bestanden bzw. Skandal
- [ ] Direktor oben: läuft, schimpft, wird rot; Kaviar am Schreibtisch oben abgeben
- [ ] Zentrifuge, Kryo, Verkostung, Grammophon je einmal benutzen (Tank mit F hinbringen)
- [ ] Nebenzimmer: Umkleide, Schlafraum, Kantine
- [ ] Spielstand: Spiel beenden, „Weiterspielen“ setzt richtig fort
- [ ] Laufsteg und Treppe hoch und runter, nirgends hängen bleiben

## D. Level-Modus 1–5
- [ ] Jedes Level: Karte verständlich, Ziel klar, Stoppuhr läuft, „PLAN ERFÜLLT“ mit Zeit
- [ ] Zeit pro Level notieren (Autopilot braucht ca. 21–45 s, Ziel für Menschen ca. 1 Minute)
- [ ] Level 5: Zentrifuge und Kryo verfügbar

## E. Kreativ-Modus
- [ ] Unendlich Geld und Stoffe, alles frei, überschreibt den normalen Spielstand nicht

## F. Allgemein
- [ ] Ruckler oder FPS-Einbrüche (wo, bei welcher Grafikstufe)
- [ ] Texte, die abgeschnitten sind oder sich überlappen
- [ ] Ton zu laut oder zu leise oder fehlt
- [ ] Was hat am meisten Spaß gemacht, was genervt?

## Gefundene Probleme

| # | Wo | Was passiert | Erwartet | Schwere (hoch/mittel/klein) |
|---|---|---|---|---|
| 1 | Schichtende Plan 1 (Autopilot, 13.12.) | Meldung „Freigeschaltet: Legebatterie (Baumodus, B)“ und „Auto-Sprüher (Baumodus, B)“ | Keine Meldung, der Baumodus ist entfernt (D169) | mittel |
| 2 | Level-Modus (Autopilot, 13.12.) | Level 2–4 dauern jetzt 104 / 73 / 90 s statt 36 / 29 / 45 s (vor dem Umbau). Wahrscheinlich längere Wege in der neuen Halle | Ziel ca. 1 Minute für Menschen, also noch länger als gemessen | zu prüfen |
| 3 | | | | |
