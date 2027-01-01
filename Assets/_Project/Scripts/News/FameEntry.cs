using System.Collections.Generic;

namespace PlanErfuellt
{
    /// <summary>Ein Tier auf der Ehrentafel (D251): so, wie es beim Verarbeiten aussah.</summary>
    public class FameEntry
    {
        public string name;
        public AnimalKind kind;
        public Dose dose;
        public string ultimateId;
        public List<string> mutations = new List<string>();
        public bool creepy;
        public int spotColor;
        public int day;
        public float score;
    }
}
