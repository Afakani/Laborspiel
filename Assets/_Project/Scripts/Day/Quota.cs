namespace PlanErfuellt
{
    /// <summary>Tagesquote (GDD 7.1): Soll, Ist, Restzeit, Prämie, erfüllt, Übererfüllung je Ware.</summary>
    public class Quota
    {
        public GoodsValues target = new GoodsValues();
        public readonly GoodsValues prod = new GoodsValues();
        public float left;
        public float duration;
        public float prize;
        public bool met;
        /// <summary>Sekunden seit Beginn der Schicht bzw. des Levels (Stoppuhr im Level-Modus).</summary>
        public float elapsed;
        /// <summary>Level-Modus: Ziel ist ein ultimatives Serum (statt Tonnen) und ob es schon gesprüht wurde.</summary>
        public bool needUltimate, ultDone;
        /// <summary>Level-Modus: Das Level endet erst, wenn die Kontrolle des Kommissars bestanden ist.</summary>
        public bool needInspection;
        /// <summary>Übererfüllung schon gemeldet (Milch, Eier, Fleisch).</summary>
        public readonly bool[] over = new bool[3];

        public bool Reached => prod.m >= target.m && prod.e >= target.e && prod.f >= target.f && (!needUltimate || ultDone);

        public static int Index(char good) => good == 'm' ? 0 : good == 'e' ? 1 : 2;

        public static float Get(GoodsValues g, char good) => good == 'm' ? g.m : good == 'e' ? g.e : g.f;

        public static void Add(GoodsValues g, char good, float v)
        {
            if (good == 'm') g.m += v;
            else if (good == 'e') g.e += v;
            else g.f += v;
        }
    }
}
