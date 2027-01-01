# Leistungsmessungen

Automatisch von *Plan erfüllt > Test-Build: bauen und messen* (Grafik wie eingestellt, 1920×1080 im Fenster, Schicht ohne Einführung mit Kuh, Mittelwerte ohne die ersten 10 s).

| Datum | Commit | Rechner | FPS | Mittel ms | schlechtestes Bild ms | Hauptthread ms | Draw Calls | Schattenwerfer | Dreiecke |
|---|---|---|---|---|---|---|---|---|---|
| 2026-12-14 02:15 | 3ca1a1d (+ lokale Änderungen) | NVIDIA GeForce RTX 2060 / AMD Ryzen 5 3600 6-Core Processor | 94 | 10,6 | 39,0 | 10,5 | 2029 | 1549 | 4,74 Mio. |
| 2026-12-31 16:30 | 909574d (+ lokale Änderungen, Licht neu gebacken) | NVIDIA GeForce RTX 2060 / AMD Ryzen 5 3600 6-Core Processor | 242 | 4,1 | 8,7 | 4,1 | 877 | 276 | 1,18 Mio. |
| 2027-01-01 | 4d6fe6b (+ Wanddetails und Lichtstrahlen, D254/D255) | NVIDIA GeForce RTX 2060 / AMD Ryzen 5 3600 6-Core Processor | 233 | 4,3 | 9,4 | 4,1 | 909 | 257 | 1,20 Mio. |
| 2027-01-01 | 4d6fe6b (+ Schlachtungskammer, D254–D256; Mittel aus 8 Abschnitten ohne Laden, 223 bis 293 FPS) | NVIDIA GeForce RTX 2060 / AMD Ryzen 5 3600 6-Core Processor | 255 | 3,9 | 18,5 | 3,5 | 671 | 226 | 1,04 Mio. |
