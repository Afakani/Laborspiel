using System;

namespace PlanErfuellt
{
    /// <summary>Eine Frage im Verhör (Texte inspector.questions.<id>).</summary>
    [Serializable]
    public class InspectorQuestionConfig
    {
        public string id;
        /// <summary>leer = immer, contaminated, animal oder Id einer Mutation</summary>
        public string when;
    }
}
