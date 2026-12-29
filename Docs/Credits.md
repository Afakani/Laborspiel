# Credits

Alle Fremdquellen mit Lizenz. Neue Einträge bei jeder eingebundenen Datei ergänzen.

## Schriften

| Schrift | Schnitte | Quelle | Lizenz | Ablage |
|---|---|---|---|---|
| Archivo | Regular, Bold (Breite 112, aus der variablen Schrift erzeugt) | Google Fonts (The Archivo Project Authors, github.com/Omnibus-Type/Archivo) | SIL Open Font License 1.1 | `Assets/_Project/Art/UI/Fonts/Archivo/` (+ `OFL.txt`) |
| Oswald | Regular, Medium, Bold | Google Fonts (The Oswald Project Authors, github.com/googlefonts/OswaldFont) | SIL Open Font License 1.1 | `Assets/_Project/Art/UI/Fonts/Oswald/` (+ `OFL.txt`) |
| JetBrains Mono | Regular, Bold | Google Fonts (The JetBrains Mono Project Authors, github.com/JetBrains/JetBrainsMono) | SIL Open Font License 1.1 | `Assets/_Project/Art/UI/Fonts/JetBrainsMono/` (+ `OFL.txt`) |
| Caveat | Regular, Bold | Google Fonts (The Caveat Project Authors, github.com/googlefonts/caveat) | SIL Open Font License 1.1 | `Assets/_Project/Art/UI/Fonts/Caveat/` (+ `OFL.txt`) |

## Unity-Pakete (Unity Companion License)

Newtonsoft JSON (`com.unity.nuget.newtonsoft-json`), ProBuilder, Test Framework, Input System, URP – Bestandteil von Unity.

## Texturen

Poly Haven (polyhaven.com), Lizenz CC0 1.0 (gemeinfrei, Nennung freiwillig). Ablage `Assets/_Project/Art/Textures/PolyHaven/`, geladen mit `Tools/fetch_polyhaven.py`.

| Poly-Haven-Id | Verwendung |
|---|---|
| rusty_painted_metal | Roter Lack, Banner |
| blue_metal_plate | Reserve |
| green_metal_rust | Grüner Lack |
| metal_plate | Bodenplatten, Kammersockel |
| metal_grate_rusty | Gitterrost der Laufstege |
| rusty_metal_02 | Rahmenstahl, weißer Lack |
| rusty_metal_03 | Messing |
| rusty_metal_sheet | Stahlbleche |
| concrete_floor_worn_001 | Hallenboden |
| concrete_wall_006 | Wände |
| painted_metal_shutter | Wandsockel, Schilder, schwarzer Lack |
| dark_wood | Grammophon-Tisch und -Gehäuse |
| old_planks_02 | Kisten und Palette im Lager |

Eigene Texturen (Emblem, Direktor, Plantafel, Papier, Checkliste, Icons, Warnstreifen, Rauch, Verläufe): selbst erzeugt mit `Tools/gen_lookdev_textures.py`, Ablage `Assets/_Project/Art/Textures/LookDev/`.

## 3D-Modelle, Ton

Keine Fremdquellen.
- 3D-Modelle (Halle, Stationen, Deko, Kuh und Huhn mit Skelett): selbst per Editor-Skript erzeugt (`Assets/_Project/Scripts/Editor/`).
- Klänge: selbst erzeugt mit `Tools/gen_audio.py` (Nachbau der WebAudio-Synthese des Prototyps), Ablage `Assets/_Project/Audio/Generated/`.
- Hallen-Durchsagen (`announce_*.wav`): erzeugt mit `Tools/gen_announce.py` aus Sprachausgabe, siehe unten.

## Stimme

| Werk | Quelle | Lizenz | Verwendung |
|---|---|---|---|
| Piper (Sprachausgabe), Version 2023.11.14-2 | github.com/rhasspy/piper (Michael Hansen) | MIT | Nur Werkzeug zum Erzeugen der WAVs, nicht im Projekt |
| Stimme „Thorsten“ (de_DE-thorsten-medium) | huggingface.co/rhasspy/piper-voices; Datensatz Thorsten-Voice (Thorsten Müller) | Datensatz CC0, Modell MIT | Gesprochene Durchsagen und Stasi-Sätze, verarbeitet (tiefer, Lautsprecher-Klang bzw. Nachhall, Gong) |
| Stimme „Thorsten emotional“ (de_DE-thorsten_emotional-medium) | huggingface.co/rhasspy/piper-voices; Datensatz Thorsten-Voice (Thorsten Müller) | Datensatz CC0 | Sätze des Direktors, verarbeitet (tiefer, rauer, Raumhall) |
| piper-tts 1.9.3 (Sprachausgabe) | github.com/OHF-voice/piper1-gpl | GPL-3.0-or-later | Nur Werkzeug zum Erzeugen der WAVs, nicht im Projekt |

## Bibliotheken

| Bibliothek | Version | Quelle | Lizenz | Ablage |
|---|---|---|---|---|
| DOTween (kostenlose Version) | 1.3.045 | dotween.demigiant.com (Daniele Giardini, Demigiant) | DOTween-Lizenz (kostenlos, auch kommerziell; dotween.demigiant.com/license.php) | `Assets/Plugins/Demigiant/DOTween/`, Einstellungen `Assets/Resources/DOTweenSettings.asset` |

