using System;

namespace PlanErfuellt
{
    /// <summary>Hinweis auf den nächsten Schritt im Arbeitsablauf (Texte ui.tutorial.next.<id>).</summary>
    [Serializable]
    public class TutorialNextConfig
    {
        /// <summary>clean, belt, takeSerum, clone, advance, gas, insert, waitMix, mix, order</summary>
        public string id;
        /// <summary>Station-Id, chamber oder leer</summary>
        public string target;
    }
}
