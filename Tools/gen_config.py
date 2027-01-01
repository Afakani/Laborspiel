# Erzeugt die serialisierbaren Config-Datenklassen (eine Datei pro Klasse).
import os, sys

OUT = sys.argv[1]

# (Klasse, Kommentar, [(Typ, Feld, Kommentar, Default, JsonName)])
F = lambda t, n, c="", d=None, j=None: (t, n, c, d, j)

CLASSES = [
    ("GoodsValues", "Werte je Ware: m = Milch, e = Eier, f = Fleisch.", [
        F("float", "m", "Milch"), F("float", "e", "Eier"), F("float", "f", "Fleisch")]),
    ("SubstanceAmounts", "Menge je Grundstoff A/B/C.", [
        F("int", "A", "Wachstum A-17"), F("int", "B", "Laktation B-08"), F("int", "C", "Stabilität C-04")]),
    ("PayStreakStep", "Stufe der Lohn-Serie (D223).", [
        F("int", "animals", "ab so vielen Tieren in Folge ohne Zwischenfall"), F("float", "factor", "Lohnfaktor (1.1 = +10 %)")]),
    ("DayConfig", "Tagesablauf, Quoten und Bezahlung (GDD 7.1).", [
        F("int", "plans", "Anzahl Pläne bis Spielende"),
        F("float", "dayLengthSec", "Schichtlänge in Sekunden"),
        F("GoodsValues[]", "targets", "Tagesziel je Plan"),
        F("float[]", "prizes", "Prämie je Plan"),
        F("GoodsValues", "payPerTon", "SM pro Tonne"),
        F("float", "overfulfilPayBonus", "Aufschlag über Soll (0.5 = +50 %)"),
        F("PayStreakStep[]", "payStreak", "Lohn-Serie: Stufen für fehlerfreie Tiere in Folge"),
        F("float", "lateWarningSec", "Restzeit, ab der der Bildschirmrand pulsiert"),
        F("float", "lateNoticeSec", "Restzeit, ab der eine Warnmeldung kommt (Plan noch offen)"),
        F("int[]", "standardOrder", "Lieferung ohne Bestellung (A, B, C, Gegenmittel, Wodka, Kaviar, Laken)")]),
    ("StartConfig", "Startwerte eines neuen Spiels (GDD 4.1).", [
        F("float", "money", "Start-Kasse"),
        F("SubstanceAmounts", "inventory", "Startlager A/B/C"),
        F("int", "antidote", "Gegenmittel"), F("int", "vodka", "Wodka"), F("int", "caviar", "Kaviar"),
        F("int", "cloths", "Laken")]),
    ("PricesConfig", "Einkaufspreise am Bestellterminal und Kosten fürs Klonen.", [
        F("float", "A"), F("float", "B"), F("float", "C"),
        F("float", "antidote"), F("float", "vodka"), F("float", "caviar"),
        F("float", "cloth", "Laken (wird bei jedem Einsatz verbraucht)"),
        F("float", "cloneCow", "Klonen einer Kuh"), F("float", "cloneHen", "Klonen eines Huhns")]),
    ("TutorialStepConfig", "Schritt der Einführung: Bedingung (id) und Ziel, auf das der Pfeil zeigt.", [
        F("string", "id", "walkMixing, mix, clone, spray, watch, process, order, cloth, finish"),
        F("string", "target", "Station-Id (mixing, pult, terminal …), chamber oder leer")]),
    ("TutorialHintConfig", "Hinweis beim ersten Auftreten einer Lage (Texte ui.tutorial.hints.<id>).", [
        F("string", "id", "inspection, unstable, belt, contaminated, infected, noCloth, anger, centrifuge, cryo, ultimate, rooms, checkboard, logbook, order, tasting, inspectionSoon"),
        F("string", "target", "Station-Id, chamber oder leer"),
        F("bool", "info", "Reiner Info-Hinweis: verschwindet nach hintInfoSec")]),
    ("TutorialNextConfig", "Hinweis auf den nächsten Schritt im Arbeitsablauf (Texte ui.tutorial.next.<id>).", [
        F("string", "id", "clean, belt, takeSerum, clone, advance, gas, insert, waitMix, mix, order"),
        F("string", "target", "Station-Id, chamber oder leer")]),
    ("TutorialConfig", "Geführte Einführung an Tag 1 und Hinweise bei erstem Auftreten.", [
        F("float", "readSec", "Lese-Schritte gehen nach dieser Zeit weiter"),
        F("TutorialStepConfig[]", "steps", "Reihenfolge der Schritte (Texte in ui.tutorial.steps)"),
        F("TutorialHintConfig[]", "hints", "Hinweise, Reihenfolge = Vorrang"),
        F("float", "hintInfoSec", "Anzeigedauer von Info-Hinweisen"),
        F("float", "hintMaxSec", "Höchstdauer eines Hinweises, auch wenn die Lage bleibt"),
        F("float", "orderHintLeftSec", "Hinweis aufs Bestellen ab dieser Restzeit der Schicht (oder bei erfülltem Plan)"),
        F("int[]", "mixDose", "Pflicht-Mischung der Einführung (A, B, C)"),
        F("int", "nextStepPlans", "So viele Pläne lang (ab Plan 1) zeigt der Kasten nach der Einführung den nächsten Schritt"),
        F("TutorialNextConfig[]", "nextSteps", "Ziele der Nächster-Schritt-Hinweise")]),
    ("OrderPlanConfig", "Empfohlene Bestellung für einen Plan.", [
        F("int[]", "amounts", "A, B, C, Gegenmittel, Wodka, Kaviar, Laken")]),
    ("OrderHelpConfig", "Empfohlene Bestellung am Terminal (und Pflicht in der Einführung).", [
        F("OrderPlanConfig[]", "plans", "Empfehlung je Plan (für den Plan von morgen)"),
        F("int[]", "trim", "Reihenfolge beim Kürzen, wenn die Kasse nicht reicht (Artikel-Index)")]),
    ("SubstanceConfig", "Ein Grundstoff (A/B/C) mit Anzeige-Daten.", [
        F("string", "id", "A, B oder C"), F("string", "code", "z. B. A-17"),
        F("string", "displayName", "Anzeigename", None, "name"), F("string", "color", "Farbe als Hex")]),
    ("MixingConfig", "Mischstation (GDD 4.2).", [
        F("int", "sliderMax", "Maximale Dosis pro Regler (auch: voller Tank in der Anzeige)"),
        F("float", "mixTimeSec", "Mischdauer"), F("int", "rackSize", "Plätze im Serum-Regal"),
        F("float", "stirSpeedDeg", "Rührer-Drehung pro s beim Mischen"), F("string", "centrifugedColor", "Farbe zentrifugierter Rohseren")]),
    ("AnimalBaseConfig", "Grundwerte einer Tierart.", [
        F("float", "baseRate", "Grundertrag Milch/Eier in t/s"),
        F("float", "baseMeat", "Grundfleisch in t bei Verarbeitung"),
        F("string", "produces", "Ware: m oder e")]),
    ("AnimalsConfig", "Kuh und Huhn.", [
        F("AnimalBaseConfig", "cow"), F("AnimalBaseConfig", "hen")]),
    ("StabilityCoeffs", "Koeffizienten der Stabilitätsformel (GDD 4.3).", [
        F("float", "base"), F("float", "perA"), F("float", "perB"), F("float", "perAB"), F("float", "perC"),
        F("int", "overloadFrom", "Ab dieser Gesamtdosis gibt es Überlast-Abzug"),
        F("float", "overloadPer", "Abzug pro Dosis über overloadFrom")]),
    ("QualityCoeffs", "Koeffizienten der Qualitätsformel (GDD 4.3).", [
        F("float", "base"), F("float", "perA"), F("float", "perB"), F("float", "perC")]),
    ("YieldCoeffs", "Koeffizienten für Ertrag bzw. Fleisch (pro gedämpfter Dosis).", [
        F("float", "perA"), F("float", "perB")]),
    ("AcidConfig", "Faktoren bei Säure-Milch.", [
        F("float", "quality"), F("float", "rate"), F("float", "meat")]),
    ("FormulaConfig", "Alle Zahlen der Serum-Formeln (GDD 4.3).", [
        F("float", "dampPerC", "Dämpfung e = 1/(1+dampPerC*C)"),
        F("StabilityCoeffs", "stability"), F("QualityCoeffs", "quality"),
        F("YieldCoeffs", "rate", "Milch/Eier"), F("YieldCoeffs", "meat", "Fleisch"),
        F("float", "ratePerBHen", "Eier: Wirkung von B beim Huhn (statt rate.perB)"),
        F("float", "statMax", "Obergrenze für Stabilität und Qualität"),
        F("float", "frozenStabBonus", "+Stabilität pro tiefgekühltem Serum"),
        F("float", "stampQualityBonus", "+Qualität durch Siegel"),
        F("AcidConfig", "acid")]),
    ("ComboConfig", "Schwellen für Kombinationsnamen und Vor-/Nachteile (GDD 4.4).", [
        F("int", "extremeFromAB", "Zusatz (extrem) ab A+B"),
        F("int", "stabilizedMinC", "Zusatz (stabilisiert) braucht mindestens so viel C"),
        F("float", "stabilizedRatio", "... und C >= ratio*(A+B)"),
        F("float", "showEffectAboveFactor", "Vorteil wird ab diesem Faktor angezeigt"),
        F("int", "heatWarnMinA"), F("int", "acidWarnMinB"), F("int", "floatWarnMinB"), F("int", "beltWarnMinA")]),
    ("RisksConfig", "Risiken am Tier (GDD 5.2).", [
        F("float", "activeBelowStab", "Risiken nur unter dieser Basis-Stabilität"),
        F("int", "heatMinA"), F("float", "heatPerA"), F("float", "heatDecay"), F("float", "heatCrisis"),
        F("float", "heatUnstable"), F("float", "heatStabPenalty"),
        F("int", "acidMinB"), F("float", "acidThreshold"),
        F("int", "floatMinB"), F("float", "floatPerB"), F("int", "floatFromB"), F("float", "floatDecay"),
        F("float", "floatCrisis"), F("float", "floatEscape"), F("float", "escapeCost"), F("float", "leashTo"),
        F("int", "beltBreakMinA"), F("float", "beltBreakChancePerAPerSec"),
        F("float", "cableTearBelowStab"), F("float", "cableTearChancePerSec"),
        F("float", "blackoutSec"), F("float", "blackoutProductionFactor"),
        F("float", "blackoutLightFactor", "Helligkeit während des Stromausfalls (0.2 = 20 %)"),
        F("float", "unstableCountdownSec"),
        F("float", "infectionDistance"), F("float", "infectionChance"), F("int", "infectionFromDay"), F("int", "infectionDays")]),
    ("WarningsConfig", "Warnzeichen vor Krisen (GDD 5.3).", [
        F("float[]", "heat", "Hitze-Bereich [von, bis]"), F("float", "acidT", "Säure-Warnung ab"),
        F("float[]", "float", "Schwebe-Bereich [von, bis]", None, None), F("float", "stab", "Zittern unter")]),
    ("ProcessingConfig", "Verarbeitung und Mut-Bonus (GDD 5.6).", [
        F("float", "braveMinStab"), F("float", "braveBonus"), F("float", "braveExplodeChance"), F("float", "kolossBeltBreakChance")]),
    ("AngerConfig", "Direktor-Wut (GDD 7.2).", [
        F("float", "max"), F("float", "idleAfterSec"), F("float", "idlePerSec"), F("float", "explode"), F("float", "collapse"),
        F("float", "planFailed"), F("float", "planMet"), F("float", "inspectionPassed"), F("float", "caviar"),
        F("float[]", "tiers", "Grenzen der Wut-Stufen"),
        F("float[]", "shoutIntervalSec", "Abstand zufälliger Rufe [min, max]"),
        F("float", "shoutJitterSec", "Zufälliger Zuschlag auf den Rufabstand"),
        F("float", "stopShoutChance", "Wahrscheinlichkeit eines Spruchs beim NOT-STOPP"),
        F("float", "startShoutDelaySec", "Erster zufälliger Ruf nach Spielstart"),
        F("float", "punchFirst", "Wut nach dem ersten Schlag"), F("float", "punchSecond", "Wut nach jedem weiteren Schlag"),
        F("int", "punchArrestAt", "Bei diesem Schlag ruft er die Stasi"), F("float", "punchFurySec", "So lange tobt er sichtbar nach einem Schlag")]),
    ("AuthorityConfig", "Parteikontrolle (GDD 9).", [
        F("float", "max"), F("float", "base"), F("float", "lowStab"), F("float", "floating"), F("float", "glowFactor"),
        F("float", "omega"), F("float", "koloss"), F("float", "clothFactor"), F("float", "singingCow"), F("float", "contaminated"), F("float", "decay"), F("float", "explodeAdd"), F("float", "afterInspection"),
        F("float", "floatingFrom", "Schwebehöhe, ab der „schwebend“ zählt")]),
    ("SuspicionConfig", "Verdacht pro Sekunde während der Kontrolle (GDD 9).", [
        F("float", "uncovered"), F("float", "uncoveredKoloss"), F("float", "coveredBase"), F("float", "coveredPerDose"),
        F("float", "coveredMaxDose"), F("float", "coveredUnstable"), F("float", "coveredOmega"), F("float", "coveredKoloss"),
        F("float", "contaminated"), F("float", "rack"), F("float", "rackRange"), F("int", "rackSuspiciousAB"),
        F("float", "ultLevel", "Mutationsgrad eines Ultimativs (Laken-Verdacht und Wackeln)")]),
    ("InspectionMultConfig", "Multiplikatoren für den Verdacht.", [
        F("float", "boss"), F("float", "singingCow")]),
    ("VodkaConfig", "Wirkung von Wodka am Kommissar.", [
        F("float", "pauseSec"), F("float", "suspReduce")]),
    ("InspectionConfig", "Kontrolle durch den Kommissar (GDD 9).", [
        F("int", "fromDay"), F("float", "triggerAuthority"), F("float", "firstAfterDay2StartSec"), F("float", "gapSec"),
        F("float", "minGapSec"), F("float", "speed"), F("float", "range"), F("float", "suspMax"),
        F("SuspicionConfig", "susp"), F("InspectionMultConfig", "mult"), F("VodkaConfig", "vodka"),
        F("float", "prize"), F("float", "bossPrizeMult"), F("float", "bossAfterUltSec"),
        F("float", "announceSec", "So lange vorher wird der Kommissar angekündigt"),
        F("float", "arriveSec", "Rotlicht und Durchsage: so lange steht er vor der Tür, bevor er eintritt")]),
    ("InspectorConfig", "Weg und Darstellung des Kommissars (Prototyp inspG, Prototyp-Koordinaten).", [
        F("float", "startX", "Start rechts"), F("float", "endX", "Ende links (Kontrolle bestanden)"),
        F("float", "pathZ", "Weg vor der Kammer"), F("float", "vodkaReach", "Abstand für Wodka anbieten"),
        F("float", "vodkaScoreOffset", "Vorrang vor anderen Zielen (Wertung = Abstand − Wert)"),
        F("float", "bossScale", "Größe des Oberkommissars"), F("float", "swayDeg", "Schwanken beim Trinken"),
        F("float", "swayFreq"), F("float", "stepFreq", "Schritte pro s beim Gehen"), F("float", "legSwingDeg"),
        F("float", "startShake", "Kamerawackeln beim Eintreffen")]),
    ("AnnounceConfig", "Hallen-Durchsagen der Partei und Rotlicht vor der Kontrolle (D157).", [
        F("float", "volume", "Lautstärke relativ zu den Effekten"),
        F("float", "watchAt", "Parteikontrolle: erste Durchsage ab"), F("float", "alarmAt", "Parteikontrolle: zweite Durchsage ab"),
        F("float", "hysteresis", "Erneut erst, wenn die Parteikontrolle so weit unter die Schwelle gefallen ist"),
        F("float", "gapSec", "Pause zwischen zwei Durchsagen"),
        F("string", "lightColor", "Rotlicht (Hex)"), F("float", "lightIntensity"), F("float", "lightRange", "Reichweite in m"),
        F("float", "lightPulseHz", "Blinken pro s"), F("float", "lightHeight", "Höhe der Lampen in m"),
        F("float", "tintAlpha", "Roter Schein über dem Bild: höchste Deckkraft")]),
    ("EggsConfig", "Sichtbare Eier in der Kammer (D161): Ablage, Flug, Liegenbleiben bis Schichtende.", [
        F("int", "maxOnFloor", "Höchstzahl Eier auf dem Boden (darüber verschwindet das älteste)"),
        F("float", "length", "Eilänge in m"), F("float", "width", "Eibreite in m"), F("string", "color", "Eierschale (Hex)"),
        F("float", "dropHeight", "Austritt über dem Boden (× Tiergröße)"), F("float", "backOffset", "Austritt hinter der Mitte (× Tiergröße)"),
        F("float", "scatterSpeed", "Wurf nach hinten in m/s"), F("float", "sideScatter", "Streuung zur Seite 0..1"), F("float", "upSpeed", "Wurf nach oben in m/s"),
        F("float", "gravity"), F("float", "bounce", "Aufprall: Anteil der Geschwindigkeit nach oben"), F("float", "bounceKeep", "Aufprall: Anteil waagerecht"),
        F("float", "settleSpeed", "Darunter springt es nicht mehr"), F("float", "rollFriction", "Bremsen beim Rollen pro s"),
        F("float", "stopSpeed", "Darunter liegt es still"), F("float", "restTurnSpeed", "Umfallen auf die Seite pro s"),
        F("float", "spinDegMin", "Drehung im Flug Grad/s"), F("float", "spinDegMax"), F("float", "wallMargin", "Abstand zur Glaswand in m"),
        F("float", "squatStrength", "Huhn geht beim Legen in die Hocke (Anteil)"), F("float", "squatSec")]),
    ("MachineFxConfig", "Darstellung von Zentrifuge und Kryokammer (Prototyp updatePlay/kryWin).", [
        F("float", "centrifugeRotorRadPerSec", "Rotordrehung bei voller Drehzahl"), F("float", "centrifugeShakeAmp", "Wackeln des Gehäuses in m bei voller Drehzahl"),
        F("float", "centrifugeBreakShake", "Kamerawackeln beim Zerspringen"),
        F("float", "cryoGlowIdle"), F("float", "cryoGlowFreezing"), F("float", "cryoGlowPulse"),
        F("float", "iceBlockShowSec", "Eisblock im Fenster sichtbar"),
        F("float", "recordRadPerSec", "Grammophon-Platte"), F("float", "crankRadPerSec"), F("float", "notesPerSec", "Noten am Grammophon"),
        F("float", "singNotesPerSec", "Noten über der Singenden Kuh"), F("float", "milkDropsPerRate", "Milchtropfen beim Milchhuhn"),
        F("float", "stampSec", "Stempelbewegung des Verkostungsautomaten")]),
    ("CinematicConfig", "Ultimativ-Höhepunkt (GDD 10, Prototyp ultCinematic).", [
        F("float", "durationSec", "Licht gedimmt, Tier leuchtet"), F("float", "lightFactor", "Bildhelligkeit während der Sequenz"),
        F("float", "directorLineDelaySec", "„… … …“, dann der Spruch"), F("float", "animalGlowBoost", "Tier leuchtet heller, damit es im Dunkeln strahlt"),
        F("float", "fadeSpeed", "Abdunkeln/Aufhellen pro s")]),
    ("ClothFxConfig", "Laken über der Kammer: Animation und verräterische Bewegung (GDD 6.8, Prototyp clothK).", [
        F("float", "speed", "Annäherung pro s beim Werfen/Abnehmen"),
        F("float", "wobbleDegPerLevel", "Wackeln je Mutationsgrad"), F("float", "wobbleBaseFreq", "Frequenz = Basis + Grad"),
        F("float", "unstableDeg", "Zittern bei INSTABIL"), F("float", "unstableFreq"),
        F("string", "omegaColor", "Goldenes Leuchten bei Ω"), F("float", "omegaGlow"), F("float", "omegaPulse"), F("float", "omegaFreq")]),
    ("CentrifugeZones", "Zonen des Drehzahlbalkens (0..1).", [
        F("float", "tooEarly"), F("float[]", "yellow"), F("float[]", "green"), F("float[]", "red")]),
    ("CentrifugeConfig", "Zentrifuge (GDD 6.3).", [
        F("int", "unlockPlanIdx"), F("float", "rpmAccelBase"), F("float", "rpmAccelPerRpm"),
        F("CentrifugeZones", "zones"), F("float", "concYellow"), F("float", "concGreen"),
        F("float", "spinDown"), F("float", "shakeAbove")]),
    ("CryoConfig", "Kryokammer (GDD 6.4).", [
        F("int", "unlockPlanIdx"), F("float", "freezeSec"), F("float", "takeWindowSec")]),
    ("UnlockConfig", "Nur eine Freischaltung.", [F("int", "unlockPlanIdx")]),
    ("TastingConfig", "Verkostungsautomat (GDD 6.6).", [
        F("int", "unlockPlanIdx"), F("float", "cost"), F("float", "qualityBonus"),
        F("float", "hiFrom", "Qualität ab der ein Lob kommt"), F("float", "midFrom", "Qualität für den mittleren Spruch")]),
    ("GramophoneConfig", "Grammophon (GDD 6.5).", [
        F("float", "crankSec"), F("float", "musicSec"), F("float", "directorCommentChance"),
        F("float", "lineEverySec", "Abstand der Propaganda-Durchsagen")]),
    ("RohrpostConfig", "Rohrpost (GDD 6.7).", [F("float", "angerReduce"), F("float", "capsuleSec", "Flugzeit der Kapsel im Rohr")]),
    ("MachinesFixedConfig", "Feste Stationen im Labor.", [
        F("CentrifugeConfig", "centrifuge"), F("CryoConfig", "cryo"), F("UnlockConfig", "ultimate"),
        F("TastingConfig", "tasting"), F("GramophoneConfig", "gramophone"), F("RohrpostConfig", "rohrpost")]),
    ("BuildGridConfig", "Raster des Baumodus (GDD 3).", [
        F("int", "cols"), F("int", "rows"), F("float", "cell"), F("float", "x0"), F("float", "z0"),
        F("int", "blockedRow"), F("int", "blockedFrom"), F("int", "blockedTo")]),
    ("AlbumConfig", "Mutationsalbum im Logbuch (D248).", [
        F("float", "foundBonus", "Prämie je erstmals entdeckter Mutation")]),
    ("FameConfig", "Ehrentafel mit den schrägsten Tieren (D251).", [
        F("int", "slots", "Plätze"), F("float", "x", "Lage (Prototyp-Koordinaten)"), F("float", "z"), F("float", "facing", "Drehung in Unity-Grad"),
        F("float", "perMutation", "Punkte je Mutation"), F("float", "ultimateScore", "Punkte für ein ultimatives Tier"),
        F("int", "minMutations", "so viele Mutationen braucht ein Kandidat"),
        F("float", "scaleCow", "Größe der Figur"), F("float", "scaleHen"), F("float", "showDistance", "Figuren nur in dieser Nähe zeigen (m)")]),
    ("BuildMachinesConfig", "Baumodus allgemein (GDD 6.10). Maschinentypen liegen als eigene Assets vor.", [
        F("float", "priceFactor", "Preisfaktor pro gleichem Typ"), F("BuildGridConfig", "grid"),
        F("float", "sellRefund", "Anteil des Kaufpreises beim Abriss"),
        F("float", "autoSprayRetrySec", "Auto-Sprüher: neuer Versuch nach, wenn nichts passt"),
        F("float", "autoSprayWarnGapSec", "Auto-Sprüher: Meldung „kein Serum“ höchstens so oft"),
        F("float", "pipeStep", "Höhenabstand der Rohre untereinander"), F("float", "pipeZ", "Rohrstrecke an der Vorderwand (Prototyp-z)"), F("float", "pipeY", "Höhe der Rohre zur Kammer"), F("float", "pipeGap", "Rohrende vor dem Kammerrand")]),
    ("BuildViewConfig", "Draufsicht im Baumodus (Prototyp camTop, Prototyp-Koordinaten).", [
        F("float", "camX"), F("float", "camY"), F("float", "camZ"), F("float", "lookX"), F("float", "lookY"), F("float", "lookZ"),
        F("float", "fov"),
        F("float", "hideBehindZ", "Umgebung hinter dieser z-Linie (Rückwand) wird ausgeblendet"),
        F("float", "hideLeftX", "Umgebung links dieser x-Linie (linke Wand) wird ausgeblendet"),
        F("float", "hideAboveY", "Umgebung über dieser Höhe (Decke) wird ausgeblendet")]),
    ("InfectionConfig", "Infektion des Spielers (GDD 8).", [
        F("float[]", "symptomIntervalSec"), F("float[]", "symptomDurationSec"),
        F("float", "fast"), F("float", "slow"), F("string[]", "symptoms"),
        F("float", "levelStart", "Infektionswert bei Ansteckung"), F("float", "levelMore", "Zuwachs bei erneuter Ansteckung"),
        F("float", "levelPerSec", "Langsamer Anstieg pro s"), F("float", "firstSymptomSec", "Erstes Symptom nach"),
        F("float", "veilBase", "Grüner Schleier: Grunddeckkraft"), F("float", "veilPerLevel", "Schleier pro Infektionswert"),
        F("float", "veilPulse", "Anteil des Pulsierens"), F("float", "greenVeil", "Deckkraft beim Symptom grün"),
        F("float", "wobbleDeg", "Schwanken der Kamera beim Symptom wobble"), F("float", "wobbleFreq"),
        F("float", "blurRadius", "Unschärfe beim Symptom blur")]),
    ("WindowHungerConfig", "Fenster zeigt Warteschlange, wenn Volk oder Nahrung darunter.", [
        F("float", "popBelow"), F("float", "foodBelow")]),
    ("WindowParadeConfig", "Fenster zeigt Festumzug, wenn beide Werte erreicht sind.", [
        F("float", "popMin"), F("float", "foodMin")]),
    ("WorldConfig", "Spielwerte der Welt (GDD 7.7).", [
        F("float", "avgQStart"), F("float", "famineQ"), F("float", "famineRange"), F("float", "popMax"),
        F("GoodsValues", "supplyWeights"), F("float", "supplyPerDay"),
        F("float", "foodBase"), F("float", "foodPerSupply"), F("float", "foodMax"), F("float", "foodFamineFactor"),
        F("float", "envMax"), F("float", "envPerDose"), F("float", "envPerExplosion"),
        F("WindowHungerConfig", "windowHunger"), F("WindowParadeConfig", "windowParade")]),
    ("NewsConfig", "Staats-TV (GDD 11).", [
        F("float", "durationSec"), F("float", "levelDead"), F("float", "levelCrisis"), F("float", "levelWarn"),
        F("float", "anchorGoneFrom", "Ab diesem Hunger ist der Sprecher verschwunden (Automatikbetrieb)"),
        F("float", "skipAfterSec", "Überspringen erst nach"), F("int", "factsMax", "Höchstens so viele Taten im Lauftext"),
        F("float", "prognosisYearsPerPlan", "„PROGNOSE JAHR +n“ = Plan-Index × Wert"),
        F("float", "meatBarBase"), F("float", "meatBarPerPct"), F("float", "meatBarMin"), F("float", "meatBarMax"),
        F("float", "qualityBarBase"), F("float", "qualityBarPerPct"), F("float", "qualityBarMax"),
        F("float", "tickerSpeed", "Lauftext in Pixeln pro Sekunde")]),
    ("RecordsConfig", "Rekorde (GDD 12).", [
        F("float", "epsilon", "Neuer Rekord erst ab altem Wert + epsilon"), F("float", "directorChance", "Direktor meldet den Rekord")]),
    ("NewsStudioConfig", "Kamerafahrt und Sprecher im Studio (Prototyp studio, Studio-Koordinaten).", [
        F("float[]", "widePos"), F("float[]", "wideTarget"), F("float[]", "closePos"), F("float[]", "closeTarget"),
        F("float[]", "closeDeadPos"), F("float[]", "closeDeadTarget"), F("float", "fov"),
        F("float", "slumpDelaySec", "Sprecher sackt nach dieser Zeit zusammen"), F("float", "slumpSpeed")]),
    ("ToastSound", "Klang zu einer Meldung (Prototyp: SFX-Aufruf neben toast()).", [
        F("string", "key", "Textpfad der Meldung, z. B. ui.toasts.planMet"), F("string", "sound", "Klang-Id (Dateiname ohne Endung)")]),
    ("AudioConfig", "Ton (GDD 14, Prototyp SFX/updateAudio): Pegel, Tierlaute, Musik, Schleifen, Zuordnung zu Meldungen.", [
        F("float", "master", "Gesamtpegel (Prototyp master 0.45)"), F("float", "music", "Standard Musik 0..1"), F("float", "sfx", "Standard Effekte 0..1"),
        F("int", "voices", "Gleichzeitige Effektquellen"), F("float", "menuMusicVolume", "Lautstärke der Musik im Startbildschirm"), F("float", "menuVolume", "Lautstärke der Schleife im Startbildschirm"),
        F("float", "mouthFullRms", "Ab dieser Lautstärke der Aufnahme ist der Mund ganz offen"),
        F("float", "directorVoiceVolume", "Stimme des Direktors: Lautstärke"), F("float", "directorVoiceBlend", "Stimme: 0 überall gleich laut, 1 nur räumlich"),
        F("float", "directorVoiceDuck", "Stimme: Anteil während einer Durchsage"),
        F("float", "mooEveryMin", "Tierlaut frühestens nach s"), F("float", "mooEveryRand", "plus Zufall bis s"),
        F("float", "cloneVoiceDelay", "Tierlaut nach dem Klonen in s"),
        F("float", "mooBaseHz", "Grundton der Datei moo"), F("float", "mooHzPerA", "tiefer je A"), F("int", "mooWobbleFromB", "wobbelig ab B"),
        F("float", "marchBeatSec", "Marsch: Notenabstand"), F("float", "marchBaseHz", "Grundton der Datei march_note"), F("float[]", "marchNotes", "Melodie in Hz"),
        F("float", "grumbleBaseHz", "Direktor: Grundton bei Wut 0"), F("float", "grumbleHzPerAnger"), F("float", "grumbleRandHz"),
        F("float", "inspectorGrumblePitch", "Gemurmel des Kommissars: Tonhöhe"), F("float", "inspectorGrumbleVolume"), F("float", "grumbleGapSec"), F("int", "grumbleMax"), F("int", "grumbleCharsPerSyllable"), F("float", "grumbleVolPerAnger", "Lautstärke +Anteil je Wutpunkt"),
        F("float", "whirClipHz", "Grundton der Datei whir_loop"), F("float", "whirBaseHz"), F("float", "whirHzPerRpm"),
        F("float", "coinEggChance", "Münzhuhn: Münzklang je Ei"),
        F("ToastSound[]", "toastSounds", "Meldung → Klang")]),
    ("RebindConfig", "Belegbare Taste: Aktion (Map/Name) und bei Laufen der Teil (up, down, left, right).", [
        F("string", "id", "Text unter ui.settings.keyNames"), F("string", "action", "z. B. Player/Interact"),
        F("string", "part", "Teil einer zusammengesetzten Bindung oder leer")]),
    ("SettingsConfig", "Einstellungen: Vorgaben und Grenzen (Maus, Grafik).", [
        F("float", "mouseDefault", "Mausempfindlichkeit Faktor"), F("float", "mouseMin"), F("float", "mouseMax"),
        F("float", "lowRenderScale", "Grafik Niedrig: Auflösungsfaktor"), F("float", "lowShadowDistance", "Grafik Niedrig: Schattenweite m"),
        F("int", "lowShadowResolution", "Grafik Niedrig: Schattenkarte"), F("int", "lowShadowCascades", "Grafik Niedrig: Kaskaden"),
        F("float", "mediumShadowDistance", "Grafik Mittel: Schattenweite m"), F("int", "mediumShadowResolution", "Grafik Mittel: Schattenkarte"),
        F("int", "mediumShadowCascades", "Grafik Mittel: Kaskaden"), F("bool", "mediumSsao", "Grafik Mittel: Umgebungsverdeckung (SSAO) an"),
        F("int", "windowedWidth", "Fenstermodus: Breite"), F("int", "windowedHeight", "Fenstermodus: Höhe"),
        F("RebindConfig[]", "rebind", "Belegbare Tasten in Anzeige-Reihenfolge")]),
    ("EndingsConfig", "Schwellen für die Spielenden (GDD 13).", [
        F("float", "heroMinPop"), F("int", "heroMaxFailedDays"), F("float", "deadBelowPop"),
        F("int", "siberiaFailStreak", "So viele verfehlte Pläne in Folge: ab nach Sibirien (D162)")]),
    ("SiberiaConfig", "Spielende Sibirien (D162/D229): Rolltor, Festnahme durch zwei Stasi-Männer, Gang zum Tor, Mine.", [
        F("float", "gateX", "Tor in der Wand (Proto-x)"), F("float", "gateZ", "Wand (Proto-z)"),
        F("float", "gateYaw", "Drehung des Tors um Y in Unity-Grad (0 = Frontwand nach -Z, -90 = linke Wand nach +X)"),
        F("float", "gateWidth"), F("float", "gateHeight"), F("float", "openSec", "Dauer, bis das Tor offen ist"),
        F("float", "shoutSec", "Direktor schreit, bevor das Tor aufgeht"),
        F("float", "stareSec", "Sie stehen reglos im offenen Tor, bevor sie losgehen"),
        F("float", "darkness", "Hallenlicht bei der Festnahme gedimmt 0..1"), F("float", "droneVolume", "Lautstärke des Dröhnens"),
        F("float", "speakAtSec", "Stummes Anstarren vor dem ersten Satz"), F("float", "stepCloser", "So weit tritt der erste Mann für die Handschellen heran, in m"),
        F("float", "approachSpeed", "Gehtempo der Männer zum Spieler in m/s"), F("float", "approachMaxSpeed", "Laufschritt bei langen Wegen"),
        F("float", "approachMaxSec", "So lange darf ihr Hinweg dauern"), F("float", "stopDist", "Abstand vor dem Spieler in m"),
        F("float", "cuffAtSec", "Handschellen klicken nach"), F("float", "cuffSec", "Dauer der Festnahme"),
        F("float", "escortSpeed", "Tempo des Spielers in Handschellen in m/s"), F("float", "leadDist", "Vorsprung der Männer in m"),
        F("float", "idlePushSec", "Bleibt der Spieler so lange stehen, wird er geschoben"),
        F("float", "stasiScale", "Größe der Stasi-Männer"), F("float", "stasiSpacing", "Abstand zwischen beiden in m"),
        F("float", "strideM", "Weg je Doppelschritt in m"), F("float", "legSwingDeg"),
        F("string", "lightColor", "Gegenlicht im Tor (Hex)"), F("float", "lightIntensity"), F("float", "letterbox", "Kinobalken je Anteil der Bildhöhe"),
        F("float", "voiceVolume"), F("float", "fadeSec", "Blende am Tor und am Ende"),
        F("float", "mineFov"), F("float", "mineWalkSpeed", "Tempo im Wald mit W in m/s"), F("float", "mineLookDeg", "So weit kann man sich im Wald umdrehen (Grad je Seite)"),
        F("float", "mineOverviewSec", "Schwenk von oben über Wald, Berg und Matschweg"),
        F("float", "mineDoorDist", "Ab diesem Abstand öffnet der Stasi-Mann die Metalltür, in m"), F("float", "mineDoorSec", "So lange geht die Tür auf"),
        F("float", "mineNightVolume", "Lautstärke des Nachtwinds"),
        F("float", "mineCaveSec", "In der Mine: die Arbeiter"), F("float", "mineWorkFov", "Sichtfeld beim Hacken"),
        F("float", "mineWorkSec", "Selbst Kohle hacken, man wird angetrieben"), F("float", "mineWorkFaster", "Dauer je Schlag am Ende, Anteil vom Anfang"),
        F("float", "mineSwingSec", "Dauer eines Schlags mit der Spitzhacke"),
        F("string", "mineSkyColor", "Himmel und Nebel (Hex)"), F("string", "mineAmbientColor", "Umgebungslicht (Hex)"), F("float", "mineFogDensity"), F("float", "mineFogDensityOverview", "Dünnerer Nebel im Schwenk, damit man Berg und Weg sieht"),
        F("float", "mineFogDensityInside", "Staub im Stollen")]),
    ("ComboNameEntry", "Fester Name einer Kombination, z. B. 1-1-1 = Planformel.", [
        F("string", "key", "Dosis als A-B-C"), F("string", "displayName", "Name")]),
    ("RoomLayout", "Raummaße in Prototyp-Koordinaten (GDD 3).", [
        F("float", "sideWallX", "Seitenwände bei ±x"), F("float", "frontWallZ", "Wand hinter der Kammer (Proto-z)"),
        F("float", "backWallZ", "Rückwand hinter dem Spieler (Proto-z)"), F("float", "wallThickness"), F("float", "height", "Deckenhöhe")]),
    ("AreaLayout", "Rechteckiger Bereich in Prototyp-Koordinaten.", [
        F("float", "xMin"), F("float", "xMax"), F("float", "zMin"), F("float", "zMax")]),
    ("PlayerStartLayout", "Startpunkt des Spielers in Prototyp-Koordinaten.", [
        F("float", "x"), F("float", "z"), F("float", "eyeHeight", "Augenhöhe")]),
    ("ChamberLayout", "Glaskammer B-12 (GDD 3).", [
        F("float", "x"), F("float", "z"), F("float", "radius"), F("float", "height"), F("float", "baseY"),
        F("float", "playerCollisionRadius", "Spieler kommt der Kammermitte nicht näher")]),
    ("BeltLayout", "Förderband quer durch die Kammer.", [
        F("float", "xMin"), F("float", "xMax"), F("float", "halfWidth"), F("float", "height")]),
    ("ZoneLayout", "Zone über |x| und z in Prototyp-Koordinaten (Pult, Laken).", [
        F("float", "absXMin"), F("float", "absXMax"), F("float", "zMin"), F("float", "zMax")]),
    ("WindowLayout", "Fenster in der rechten Seitenwand.", [
        F("float", "x"), F("float", "y"), F("float", "z"), F("float", "width"), F("float", "height")]),
    ("WingLayout", "Anbau mit Nebenzimmern hinter der Rückwand (Proto-z wächst nach hinten).", [
        F("float", "depth", "Tiefe der Zimmer in m"), F("float", "height", "Deckenhöhe der Zimmer"),
        F("float", "partition", "Dicke der Trennwände"), F("float", "doorWidth"), F("float", "doorHeight"),
        F("float", "margin", "Abstand des Spielers zu den Wänden")]),
    ("SideRoomLayout", "Nebenzimmer im Anbau: x-Bereich und Türmitte in der Rückwand der Halle.", [
        F("string", "id", "storage, locker, bedroom, canteen, director (Schild: ui.rooms.<id>)"),
        F("float", "xMin"), F("float", "xMax"), F("float", "doorX", "Türmitte")]),
    ("BobConfig", "Kopfwippen und Neigen der Kamera beim Laufen.", [
        F("float", "phaseSpeed", "Schrittphase pro s beim Laufen"), F("float", "ampY"), F("float", "ampX"),
        F("float", "breatheAmp"), F("float", "breatheFreq"), F("float", "rollPerSpeedDeg", "Neigung pro m/s Seitwärtslaufen"),
        F("float", "fadeSpeed", "Ein-/Ausblenden des Wippens"), F("float", "rollSmoothing")]),
    ("HandsConfig", "Animation der Ego-Hände mit Spritze.", [
        F("float", "smoothing"), F("float", "bob"), F("float", "sway"), F("float", "idleAmp"),
        F("float", "holdX"), F("float", "holdY"), F("float", "holdZ"), F("float", "holdTiltDeg"),
        F("float", "thrustZ"), F("float", "thrustTiltDeg")]),
    ("PlayerConfig", "Spielfigur in Ego-Sicht (GDD 2, Prototyp updatePlay).", [
        F("float", "walkSpeed"), F("float", "turnSpeedDeg", "Q/E und Pfeiltasten"), F("float", "mouseSensitivityDeg", "Grad pro Mauspixel"),
        F("float", "lookUpMaxDeg"), F("float", "lookDownMaxDeg"), F("float", "radius"), F("float", "height"),
        F("float", "fov"), F("float", "fovMax"), F("float", "fovAspectRef", "Unter diesem Seitenverhältnis wird das Sichtfeld weiter"),
        F("BobConfig", "bob"), F("HandsConfig", "hands"),
        F("float", "fastTurnBoost", "Drehfaktor, wenn die Spielfigur beschleunigt ist (Infektion)"),
        F("float", "sprintMultiplier", "Tempo-Faktor beim Sprinten (Shift)"),
        F("float", "jumpHeight", "Sprunghöhe in m (Leertaste ohne Ziel)"), F("float", "gravity", "Fallbeschleunigung in m/s²")]),
    ("MealConfig", "Essen in der Kantine: Preis und Serumstärke für den Rest der Schicht.", [
        F("string", "id", "Text: ui.canteen.meals[i]"), F("float", "price"), F("float", "boost", "Faktor auf die Serumwirkung (Ertrag, Fleisch)")]),
    ("CanteenConfig", "Kantine: Essen als Produktions-Schub.", [F("MealConfig[]", "meals")]),
    ("LockerRoomConfig", "Umkleide: Schutzkittel für eine Schicht.", [
        F("float", "protectChance", "Anteil der Explosionen, deren Ansteckung der Kittel abhält")]),
    ("OutfitPartConfig", "Kleidungsstück des Direktors mit wählbaren Farben (Texte ui.wardrobe.parts.<id>).", [
        F("string", "id", "cap, coat, pants, trim"), F("string[]", "colors", "Farben als #RRGGBB, die erste ist die Dienstuniform")]),
    ("WardrobeConfig", "Umkleide: Uniform des Direktors gestalten.", [F("OutfitPartConfig[]", "parts")]),
    ("DirectorDeskConfig", "Direktorbüro: Kaviar persönlich abgeben.", [
        F("float", "angerReduce", "Wut −x bei guter Laune"), F("float", "shoutChance", "Chance, dass er stattdessen brüllt"),
        F("float", "shoutAnger", "Wut +x beim Brüllen")]),
    ("SideRoomsConfig", "Funktionen der Nebenzimmer (Kantine, Umkleide, Schlafraum, Direktorbüro).", [
        F("CanteenConfig", "canteen"), F("LockerRoomConfig", "locker"), F("WardrobeConfig", "wardrobe"), F("DirectorDeskConfig", "desk")]),
    ("HoldTimesConfig", "Haltezeiten der Interaktionen in Sekunden.", [
        F("float", "pult"), F("float", "mixing"), F("float", "lever", "Hebel der Mischstation ziehen (+1 Dosis)"),
        F("float", "mixStart", "MISCHEN-Knopf"), F("float", "mixReset", "Hebel-Reset-Knopf"), F("float", "mixRecall", "Rezeptkarte: letzte Mischung einstellen"), F("float", "rackHide"), F("float", "cloth"), F("float", "vodka"),
        F("float", "tasting"), F("float", "rohrpost"), F("float", "beltRepair"), F("float", "centrifugeLoad"),
        F("float", "centrifugeBrake"), F("float", "cryoLoad"), F("float", "cryoTake"), F("float", "terminal"),
        F("float", "canteen"), F("float", "coat"), F("float", "wardrobe"), F("float", "bed"), F("float", "desk")]),
    ("InteractionConfig", "Zielwahl und Haltezeiten (GDD 2, Prototyp pickTarget).", [
        F("float", "pultScore", "Wertung, wenn der Spieler in der Pult-Zone steht"), F("float", "clothScore"),
        F("float", "clothAimDeg", "Laken: so weit (Grad) darf man neben die Kammer zielen"),
        F("float", "disabledHoldSec", "Haltezeit bei nicht möglichen Aktionen (nur Anzeige)"),
        F("AreaLayout", "mixingZone", "Bereich vor der Mischstation (Prototyp-Koordinaten)"), F("HoldTimesConfig", "hold")]),
    ("UiConfig", "Allgemeine Anzeige-Werte (GDD 7.6).", [
        F("int", "toastMax", "Gleichzeitige Kurzmeldungen"), F("float", "toastSec", "Anzeigedauer"),
        F("float", "toastFadeFrom", "Ab diesem Anteil der Dauer ausblenden"),
        F("float", "subtitleMinSec", "Untertitel mindestens so lange"), F("float", "subtitlePerChar", "plus pro Zeichen"),
        F("float", "boardRefreshSec", "Plantafel und TV-Bild auffrischen alle"),
        F("float", "dayEndDelaySec", "Pause zwischen Schichtende und Bestellterminal"),
        F("float", "alertSec", "Anzeigedauer der Warnmeldung in der Bildmitte")]),
    ("PultConfig", "Pult: Reinigung, Hebelanimation, Statuslampen (GDD 6.1).", [
        F("float", "cleanSec", "Dauer der Kammerreinigung"), F("float", "leverPullSec"), F("float", "leverPullDeg"),
        F("float", "statusTempWarn", "Hitze, ab der die Temperaturlampe gelb wird"),
        F("float", "statusVitBad", "Stabilität, unter der die Vitallampe rot wird"),
        F("float", "panelRefreshSec", "Auffrischtakt offener Panels"),
        F("float", "leashMinFloat", "Anleinen erst ab dieser Schwebehöhe möglich")]),
    ("AnimalConfig", "Tier in der Kammer: Bewegung, Eier, Schild, Meter (Prototyp updateSubject).", [
        F("float", "standY"), F("float", "enterDropHeight"), F("float", "enterDropSpeed"), F("float", "enterSpeed"),
        F("float", "exitSpeed"), F("float", "procStopBefore"), F("float", "popInSpeed"), F("float", "popOutSpeed"),
        F("float", "destroySec"), F("float", "sinkSpeed"), F("float", "flyRiseSpeed"), F("float", "flyDriftSpeed"),
        F("float", "flyGoneHeight"), F("float", "eggInterval"), F("float", "labelHeightCow"), F("float", "labelHeightHen"),
        F("float", "meterRateMaxCow"), F("float", "meterRateMaxHen"), F("int", "meterSegments"),
        F("float", "meterStabGood"), F("float", "meterStabMid"), F("float", "sprayToastBad"), F("float", "sprayToastWarn"),
        F("float", "gasFlashSec")]),
    ("ChamberDoorsConfig", "Hubtüren links (Einlass) und rechts (Auslass) der Kammer.", [
        F("float", "openSec", "Dauer Öffnen"), F("float", "closeSec", "Dauer Schließen"),
        F("float", "width", "Lichte Breite der Schleuse"), F("float", "height", "Lichte Höhe ab Kammerboden"),
        F("float", "lift", "Hubweg der Tür nach oben"), F("float", "radialOffset", "Abstand der Tür vor dem Glas"),
        F("float", "waitGapCow", "Kuh wartet so weit vor der geschlossenen Tür (Mitte, mal Größe)"),
        F("float", "waitGapHen"), F("float", "clearGapCow", "Tür schließt, wenn die Kuh so weit hindurch ist (mal Größe)"),
        F("float", "clearGapHen")]),
    ("ButcherConfig", "Schlachtungskammer hinter der Glasfront am Bandende (D256).", [
        F("float", "standDepth", "So weit hinter der Wandvorderseite steht das Tier beim Schlag (m)"),
        F("float", "doorSec", "Dauer Glastür öffnen oder schließen"),
        F("float", "doorWaitGap", "Tier wartet so weit vor der geschlossenen Glastür (m)"),
        F("float", "doorClearGap", "Tür schließt, wenn das Tier so weit hindurch ist (m)"),
        F("float", "turnDepth", "Ab hier hinter der Wand dreht sich das Tier quer zum Schlächter (m)"),
        F("float", "windupSec", "Axt ausholen"), F("float", "holdSec", "Kurz oben halten"),
        F("float", "strikeSec", "Zuschlagen"),
        F("float", "redSec", "So lange bleibt die Scheibe rot"), F("float", "wipeSec", "Scheibenwischer: je Richtung"),
        F("float", "recoverSec", "Axt wieder abstellen"),
        F("float", "volume", "Lautstärke von Schlag und Wischer")]),
    ("ChamberFireConfig", "Feuer bei der Vernichtung (Not-Stopp) statt Gas.", [
        F("float", "afterSec", "Nachbrennen, nachdem das Tier weg ist"),
        F("float", "lightIntensity"), F("float", "flickerAmp"), F("float", "flickerFreq"),
        F("string", "lightColor"), F("string", "nozzleColor", "Farbe von Düsenlicht und Kegel während des Feuers"),
        F("float", "fadeSec", "Ein- und Ausblenden von Licht und Düsenfarbe")]),
    ("FeelConfig", "Rückmeldung und Gefühl: Geld-Zahlen, Plan-erfüllt-Moment, wackelnder Fernseher, Tierangst.", [
        F("float", "moneyIntervalSec", "Geld-Zahl höchstens so oft (kleine Beträge werden gesammelt)"),
        F("float", "moneyMin", "Kleinere Summen erst zusammen mit späteren zeigen"),
        F("float", "moneyRiseSec", "So lange steigt eine Geld-Zahl auf"), F("float", "moneyRisePx", "So weit steigt sie (Pixel)"),
        F("float", "cheerSec", "Direktor jubelt nach erfülltem Plan"),
        F("float", "tvShakeM", "Fernseher wackelt bei voller Wut so weit (m)"), F("float", "tvShakeDeg", "… und dreht so weit (Grad)"),
        F("float", "tvShakeFreq", "Wackeln pro Sekunde"),
        F("float", "distressBelowStab", "Tier klagt unter dieser Stabilität"), F("float", "distressIntervalSec", "Abstand der Angstlaute"),
        F("float", "distressPitch", "Tonhöhe der Angstlaute (Faktor)")]),
    ("FxConfig", "Kamerawackeln und Effektstärken (Prototyp shake).", [
        F("float", "shakeExplosion"), F("float", "shakeProcExplosion"), F("float", "shakeBelt"), F("float", "shakeCable"),
        F("float", "shakeDecay", "Abbau pro s"), F("float", "shakeScale", "Meter Kameraversatz pro Wackel-Einheit"),
        F("int", "slimeSplats", "Schleimflecken am Boden nach einer Explosion"),
        F("float", "splatRadiusMin"), F("float", "splatRadiusMax"), F("float", "alarmTurnDegPerSec", "Drehung der Warnleuchte")]),
    ("AnimalVisualsConfig", "Sichtbare Mutation am Tier (GDD 5.5).", [
        F("float", "growPerA"), F("float", "growCapA"), F("float", "kolossGrowExtra"), F("float", "kolossA"), F("float", "omegaB"),
        F("float", "inflPerA"), F("float", "inflPerBOver2"), F("float", "inflBCap"), F("float", "inflSmoothing"),
        F("float", "udderPerB"), F("float", "udderBCap"), F("float", "udderSmoothing"), F("float", "henScale"),
        F("float", "glowFromInstab"), F("float", "glowFactor"), F("float", "glowOmega"), F("float", "glowSmoothing"),
        F("float", "emissiveFactor"), F("float", "lightFactor"),
        F("float", "legSwingFloatDeg"), F("float", "legSwingWalkDeg"), F("float", "legWalkFreq"), F("float", "legFloatFreq"),
        F("float", "wobbleUnstableDeg"), F("float", "wobbleLowStabDeg"), F("float", "lowStabWobbleBelow"),
        F("float", "floatBobAmp"), F("float", "floatRollDeg"), F("float", "floatBobFrom"),
        F("float", "wingFlapFast"), F("float", "wingFlapSlow"), F("float", "wingFlapDeg"),
        F("float", "floatRollFreq"), F("float", "floatBobFreq"), F("float", "wobbleUnstableFreq"), F("float", "wobbleLowStabFreq"),
        F("float", "pulseBase"), F("float", "pulseAmp"), F("float", "pulseFreq"), F("float", "pulseHeatFreq"), F("float", "pulseUnstableFreq"),
        F("string", "glowColor"), F("string", "heatColor"), F("string", "goldColor"), F("string", "spotColor"), F("string", "spotGlowColor"),
        F("float", "spotGlowFactor"), F("float", "unstableHeatColorMix"), F("float", "lightOffsetY"), F("float", "lightOffsetZ"),
        F("string", "funLabelColor"), F("float", "gasFlashAlpha"), F("float", "gasIdleAlpha"),
        F("float", "growTweenSec", "Wachsen per Tween mit S-Kurve: Dauer in s"),
        F("float", "wobbleStrength", "Wabbeln nach dem Wachsen: Stauchen/Strecken (Anteil)"),
        F("float", "wobbleSec", "Dauer des Wabbelns"), F("int", "wobbleVibrato", "Schwingungen beim Wabbeln"),
        F("float", "wobbleElasticity", "Rückfederung 0..1"),
        F("int", "legsGrowUntilA", "Wachstum: Beine wachsen nur bis zu dieser Dosis A mit"),
        F("int", "headGrowUntilA", "Wachstum: Kopf wächst nur bis zu dieser Dosis A mit"),
        F("int", "stretchFromA", "Wachstum: ab dieser Dosis A wird der Körper länger"),
        F("float", "stretchPerA", "Verlängerung des Körpers pro Dosis ab stretchFromA"),
        F("int", "udderBigUntilB", "Laktation: Euter wird bis zu dieser Dosis B größer"),
        F("float", "udderLongPerB", "Laktation: Euter wird danach pro Dosis länger"),
        F("int", "udderLongCapB", "Höchstzahl Dosen für die Euterlänge"),
        F("int", "extraUddersFromB", "Laktation: ab dieser Dosis B wachsen Zusatz-Euter (Kuh)"),
        F("int", "inflateFromB", "Laktation: ab dieser Dosis B bläht sich das Tier auf"),
        F("float", "tintPerDose", "Fellfarbe: Anteil der Serumfarbe pro Dosis"),
        F("float", "tintMax", "Fellfarbe: höchster Anteil"),
        F("float", "tintSmoothing", "Fellfarbe: Annäherung pro s"),
        F("string", "tintMixAB", "Fellfarbe bei gleich viel A und B (Hex)"),
        F("string", "tintKoloss", "Fellfarbe beim Fleischkoloss (Hex)"),
        F("float", "extraGrowSpeed", "Zusatz-Euter/Wucherungen: Ein-/Ausblenden pro s"),
        F("float", "breatheFreq", "Atmen: Kreisfrequenz"), F("float", "breatheAmp", "Atmen: Stärke 0..1 (Blendshape)"),
        F("float", "breatheUnstableMult", "Atmen schneller bei INSTABIL"),
        F("float", "headLookDeg", "Kopf: Umschauen in Grad"), F("float", "headLookFreq", "Kopf: Umschau-Frequenz"),
        F("float", "headNodDeg", "Kopf: Nicken in Grad"), F("float", "headWalkBobDeg", "Kopf: Nicken beim Laufen"),
        F("float", "henHeadBob", "Huhn: Kopf vor/zurück beim Laufen in m"),
        F("float", "earFlickDeg", "Ohrenzucken in Grad"), F("float", "earFlickEverySec", "Ohrenzucken alle n s"), F("float", "earFlickSec", "Dauer eines Zuckens"),
        F("float", "tailSwingDeg", "Schwanz: Pendeln in Grad"), F("float", "tailFreq", "Schwanz: Frequenz"),
        F("float", "kneeBendDeg", "Knie beim Laufen in Grad"),
        F("float", "shiverDeg", "Zittern des Rumpfs bei INSTABIL in Grad"), F("float", "shiverFreq", "Zittern: Frequenz")]),
    ("MutationConfig", "Eine sichtbare Veränderung am Tier (D235).", [
        F("string", "id", "Kurzname; Teile am Modell in AnimalMutations, Name in Texte_de.json unter mutations"),
        F("string", "animal", "cow, hen oder both"),
        F("string", "group", "Nur eine Mutation je Gruppe gleichzeitig, spätere Einträge gehen vor (leer = frei)"),
        F("int", "minA", "Nötige Dosis Wachstum im Tier"), F("int", "minB", "Nötige Dosis Laktation im Tier"), F("int", "minC", "Nötige Dosis Stabilität im Tier"),
        F("float", "grow", "Größe auf der höchsten Stufe (1 = wächst nicht weiter)"), F("bool", "surprise", "Wird ausgelost statt fest zur Dosis zu gehören"),
        F("float", "weight", "Gewicht beim Auslosen der Überraschung")]),
    ("MutationsConfig", "Sichtbare Veränderungen nach dem Sprühen, ohne Wirkung auf Werte (D235).", [
        F("int", "topStage", "Höchste Stufe je Stoff (Gesamtdosis im Tier)"), F("int", "sideStages", "So viele Stufen zeigen die schwächeren Stoffe"), F("int", "creepySideStages", "Dasselbe im Gruselmodus"), F("int", "maxSurprises", "Ausgeloste Überraschungen je Tier"), F("int", "toastNames", "So viele Namen nennt eine Meldung"),
        F("float", "growSpeed", "Herauswachsen pro s"), F("string", "baldColor", "Haut ohne Fell oder Federn (Hex)"),
        F("string[]", "spotColors", "Zufallsfarben für bunte Flecken (Hex)"), F("float", "rainbowFreq", "Farbwechsel des Regenbogenfells in Runden pro s"), F("float", "rainbowSat", "Sättigung 0..1"),
        F("float", "bigHeadScale", "Riesenkopf auf Stufe 1"), F("float", "tinyHeadScale", "Schrumpfkopf"), F("float", "flapDeg", "Zappeln von Flügeln und Beinen in Grad"), F("float", "flapFreq"),
        F("float", "longStretch", "Dackelkörper: Länge auf der ersten Stufe"), F("float", "longFitCow", "Dackelkörper: größte Rumpflänge der Kuh (1 = normal), passt so in die Kammer"), F("float", "longFitHen", "Dasselbe beim Huhn"), F("float", "shortLegs", "Dackelkörper: Beinlänge"), F("float", "bellyRadius", "Abstand Rücken-Mitte bis Bauch in m, damit er nicht im Boden steckt"),
        F("float", "wrongMooPitch", "Falsche Stimme: Tonhöhe des muhenden Huhns"), F("float", "wrongCluckPitch", "Falsche Stimme: Tonhöhe der gackernden Kuh"),
        F("float", "echoDelaySec", "Zusatzköpfe antworten nach n s"), F("float", "echoPitch", "Tonhöhe der Antwort"),
        F("float", "actFirstSec", "Nummer: Beginn nach dem Sprühen in s"), F("float", "actOnSec", "Dauer der Nummer in s (16 Schläge)"), F("float", "actOffSec", "Pause bis zur nächsten Nummer in s"), F("float", "actBlendSec", "Übergang in die Nummer und zurück in s"), F("float", "actBeat", "Schläge pro s, passend zur Polka"), F("float", "actKickDeg", "Strampeln der Beine in Grad"), F("float", "actVolume", "Lautstärke der Geräusche"), F("float", "danceTiltCow", "Kasatschok: Kuh richtet sich auf, Grad"), F("float", "danceTiltHen", "Dasselbe beim Huhn"), F("float", "danceYawDeg", "Hin- und Herdrehen in Grad"), F("float", "danceHop", "Hüpfen im Takt in m"), F("float", "breakSpinDeg", "Breakdance: Grad pro s"), F("float", "bounceHeight", "Hüpfball: Sprunghöhe in m"), F("float", "bounceSquash", "Stauchung beim Aufprall"), F("float", "headTop", "Kopfmitte bis Scheitel in m (Breakdance)"), F("float", "bigHeadShift", "Riesenkopf: Kuh rückt je Kopfgröße nach hinten, in m"), F("float", "propLift", "Propeller: Flughöhe in m"), F("float", "propYawDeg", "Propeller: Drehung in Grad pro s"), F("float", "propCueSec", "Propellergeräusch alle n s"), F("float", "rotorDeg", "Drehung der Propellerblätter in Grad pro s"), F("float", "fartEverySec", "Pupsantrieb: alle n s"), F("float", "fartJump", "Pupsantrieb: Sprunghöhe in m"), F("float", "googlySpinDeg", "Kulleraugen: Ausschlag der Pupillen in Grad"),
        F("MutationConfig[]", "items"), F("MutationConfig[]", "creepyItems", "Liste im Gruselmodus")]),
    ("DirectorWishConfig", "Ein Sonderwunsch des Direktors (D242).", [
        F("string", "id", "gewünschte Veränderung (mutations)"), F("string", "animal", "cow oder hen"), F("int", "fromPlan", "ab diesem Plan (1 = erster)")]),
    ("DirectorActsConfig", "Verhalten des Direktors: Wünsche, Würfe, Kontrollgang, Nickerchen, Anruf, Serum im Kaviar (D242).", [
        F("int", "laterFromPlan", "Nickerchen, Anruf und Serum im Kaviar ab diesem Plan"),
        F("float", "wishAtSec", "Sekunden nach Schichtbeginn bis zum Sonderwunsch"), F("float", "wishSec", "Zeit für den Wunsch"),
        F("float", "wishMoney"), F("float", "wishAnger"), F("DirectorWishConfig[]", "wishes"),
        F("float", "throwFromAnger", "Er wirft ab dieser Wut"), F("float[]", "throwGapSec", "Abstand der Würfe [min, max]"),
        F("float", "throwWindupSec", "So lange holt er sichtbar aus"), F("float", "throwFlySec"), F("float", "throwArc", "Höhe des Bogens"),
        F("float", "throwHitRadius"), F("float", "throwRange"),
        F("float", "stunSec", "Benommen nach einem Treffer"), F("float", "stunFactor", "Lauftempo dabei"), F("float", "stunShake"),
        F("float", "tourAtSec", "Kontrollgang so viele Sekunden nach Schichtbeginn"), F("float", "tourSpeed"), F("float", "tourStopSec"),
        F("float", "tourZ", "Weg vor den Stationen (Unity-Z)"), F("string[]", "tourStops", "Stationen, an denen er stehen bleibt"),
        F("float", "quietEverySec", "Abstand zwischen Nickerchen und Anruf"), F("float", "napMaxAnger"), F("float", "napSec"), F("float", "callSec"),
        F("float", "laughSec"), F("float", "duckSec"),
        F("float", "spiceCatchChance", "Chance, dass er das Serum im Kaviar bemerkt"), F("float", "spiceAnger", "Wut, wenn er es bemerkt"),
        F("float", "spiceSec", "So lange ist er selbst mutiert"), F("float", "spiceVoiceSec", "Abstand seiner Tierlaute")]),
    ("HumanMutationConfig", "Eine Mutation für Direktor oder Kommissar (D244).", [
        F("string", "id", "tiny, bigHead, longArms, muscles, extraArms, extraEyes, udder, beak, bigNose, beard, round, longNeck, spring, propeller"), F("string", "substance", "stärkster Stoff im Serum: A, B oder C"),
        F("string", "who", "director, inspector oder both"), F("string", "creepy", "Gruselmodus: on, off oder both")]),
    ("HumanMutationsConfig", "Mutationen der Menschen: immer nur eine auf einmal (D244).", [
        F("float", "growSec", "So lange wächst sie heraus"), F("float", "tinyScale"), F("float", "bigHeadScale"), F("float", "longArmScale"),
        F("float", "tinyVoicePitch", "Stimme, wenn er geschrumpft ist"),
        F("float", "roundScale", "Kugelbauch, Breite"), F("float", "neckLift", "Giraffenhals in Metern"), F("float", "springLift", "Kopf auf der Sprungfeder in Metern"),
        F("float", "hoverHeight", "So hoch hebt ihn der Propeller"), F("float", "rainbowSpeed", "Farbdurchläufe pro Sekunde"),
        F("float", "sideEverySec", "Abstand der Nebenwirkung"), F("string[]", "sideEffects", "Nebenwirkungen des Direktors: spin, hiccup, fart, rainbow"), F("HumanMutationConfig[]", "items")]),
    ("InspectorQuestionConfig", "Eine Frage im Verhör (Texte inspector.questions.<id>).", [
        F("string", "id"), F("string", "when", "leer = immer, contaminated, animal oder Id einer Mutation")]),
    ("InspectorActsConfig", "Auftritte des Kommissars: Verhör, Mängelliste, Schnüffelnase, Beschlagnahmung, Streit (D244).", [
        F("float", "askRange", "Verhör nur, wenn der Spieler so nah ist"), F("float", "askFromX", "Verhör frühestens ab hier (er läuft nach -x)"), F("float", "askToX", "danach nicht mehr"),
        F("float", "askSec", "Zeit zum Antworten"), F("float", "reactSec", "Er bewertet die Antwort"),
        F("float", "askGood", "Verdacht: absurd und parteitreu"), F("float", "askLame", "Verdacht: lahme Ausrede oder keine Antwort"), F("float", "askHonest", "Verdacht: ehrlich"),
        F("float", "sniffSec"), F("float", "monocleSec"), F("float", "seizeSec"),
        F("float", "quarrelChance", "Streit mit dem Direktor, Chance pro Kontrolle"), F("float", "quarrelSec", "So lange prüft er dabei nichts"), F("float", "quarrelX", "Streit ab hier"),
        F("float", "readSec", "Mängelliste vorlesen"), F("float", "readX", "ab hier"), F("int", "readNotes", "So viele Punkte liest er vor"),
        F("float", "listStart", "Länge der Liste am Anfang (1 = bis zum Boden)"), F("float", "listPerNote", "Zuwachs je Mangel"),
        F("InspectorQuestionConfig[]", "questions")]),
    ("LevelConfig", "Ein Level des Level-Modus (ca. 1 Minute, Ziel statt Uhr).", [
        F("string", "id", "Kurzname, z. B. cow, meat, hen, inspector, ultimate"),
        F("GoodsValues", "goal", "Ziel in Tonnen je Ware (0 = nicht verlangt)"),
        F("bool", "ultimate", "Ziel: ultimatives Serum herstellen und sprühen; schaltet Zentrifuge und Kryokammer frei"),
        F("SubstanceAmounts", "inventory", "Vorrat an A/B/C zu Levelbeginn"),
        F("int", "antidote", "Gegenmittel zu Levelbeginn"),
        F("int", "cloths", "Laken zu Levelbeginn"),
        F("bool", "hen", "Huhn darf geklont werden"),
        F("bool", "inspection", "Kommissar kommt in diesem Level"),
        F("float", "inspectionAfterSec", "Sekunden nach Levelbeginn bis zur Kontrolle"),
        F("string[]", "risks", "Aktive Risiken: heat, acid, float, belt, blackout")]),
    ("LevelsConfig", "Level-Modus: 5 Level à ca. 1 Minute ohne Schichtuhr, ohne Geld und Bestellen.", [
        F("float", "endDelaySec", "Pause zwischen erreichtem Ziel und Levelende"),
        F("float", "startMoney", "Kasse zu Levelbeginn (Klonen kostet weiter, soll aber nie knapp werden)"),
        F("string[]", "stationsOff", "Stationen, die im Level-Modus nicht benutzbar sind"),
        F("LevelConfig[]", "items", "Die Level in Reihenfolge")]),
]

CS_KEYWORDS = {"base", "float", "string", "int"}

def field_line(t, n, c, d, j):
    out = []
    if c:
        out.append(f"        /// <summary>{c}</summary>")
    ident = ("@" + n) if n in CS_KEYWORDS else n
    if j:
        out.append(f"        [JsonProperty(\"{j}\")]")
    init = ""
    if t.endswith("[]"):
        init = f" = new {t[:-2]}[0]"
    elif t not in ("float", "int", "string", "bool"):
        init = f" = new {t}()"
    elif d is not None:
        init = f" = {d}"
    out.append(f"        public {t} {ident}{init};")
    return out

for cls, comment, fields in CLASSES:
    uses_json = any(f[4] for f in fields)
    lines = []
    lines.append("using System;")
    if uses_json:
        lines.append("using Newtonsoft.Json;")
    lines.append("")
    lines.append("namespace PlanErfuellt")
    lines.append("{")
    lines.append(f"    /// <summary>{comment}</summary>")
    lines.append("    [Serializable]")
    lines.append(f"    public class {cls}")
    lines.append("    {")
    body = []
    for f in fields:
        body.extend(field_line(*f))
    lines.extend(body)
    lines.append("    }")
    lines.append("}")
    with open(os.path.join(OUT, cls + ".cs"), "w", encoding="utf-8", newline="\n") as fh:
        fh.write("\n".join(lines) + "\n")
print(len(CLASSES), "Klassen geschrieben")
