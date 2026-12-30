using System;

namespace PlanErfuellt
{
    /// <summary>Auftritte des Kommissars: Verhör, Mängelliste, Schnüffelnase, Beschlagnahmung, Streit (D244).</summary>
    [Serializable]
    public class InspectorActsConfig
    {
        /// <summary>Verhör nur, wenn der Spieler so nah ist</summary>
        public float askRange;
        /// <summary>Verhör frühestens ab hier (er läuft nach -x)</summary>
        public float askFromX;
        /// <summary>danach nicht mehr</summary>
        public float askToX;
        /// <summary>Zeit zum Antworten</summary>
        public float askSec;
        /// <summary>Er bewertet die Antwort</summary>
        public float reactSec;
        /// <summary>Verdacht: absurd und parteitreu</summary>
        public float askGood;
        /// <summary>Verdacht: lahme Ausrede oder keine Antwort</summary>
        public float askLame;
        /// <summary>Verdacht: ehrlich</summary>
        public float askHonest;
        public float sniffSec;
        public float monocleSec;
        public float seizeSec;
        /// <summary>Streit mit dem Direktor, Chance pro Kontrolle</summary>
        public float quarrelChance;
        /// <summary>So lange prüft er dabei nichts</summary>
        public float quarrelSec;
        /// <summary>Streit ab hier</summary>
        public float quarrelX;
        /// <summary>Mängelliste vorlesen</summary>
        public float readSec;
        /// <summary>ab hier</summary>
        public float readX;
        /// <summary>So viele Punkte liest er vor</summary>
        public int readNotes;
        /// <summary>Länge der Liste am Anfang (1 = bis zum Boden)</summary>
        public float listStart;
        /// <summary>Zuwachs je Mangel</summary>
        public float listPerNote;
        public InspectorQuestionConfig[] questions = new InspectorQuestionConfig[0];
    }
}
