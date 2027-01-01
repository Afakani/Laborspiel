using System;
using System.Globalization;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Befehle der Entwicklerkonsole (D243). Sie rufen dieselben Wege auf wie das Spiel selbst, damit man die echten
    /// Ereignisse sieht. Entwicklerwerkzeug, daher Texte im Code.
    /// </summary>
    public static class DevCommands
    {
        const string NoShift = "!Dafür muss eine Schicht laufen. Tipp: spiel kreativ";
        const string Queued = "Er kommt. Er macht es, sobald er am Geländer steht und nichts anderes tut.";

        static GameManager GM => GameManager.Instance;
        static GameState S => GM.State;
        static GameConfig Cfg => GM.Config;
        static DayCycle Day => DayCycle.Instance;
        static T Any<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>();

        public static void Register(ConsoleRegistry r, Action clear)
        {
            r.Add("hilfe", "[gruppe]", "alle Befehle oder die einer Gruppe", a => r.Help(a.Length > 0 ? a[0] : null), () => r.Groups().ToArray());
            r.Add("status", "", "Stand von Schicht, Direktor, Kommissar und Tier", a => Status());
            r.Add("leeren", "", "Anzeige leeren", a => { clear(); return ""; });
            Inspector(r);
            Boss(r);
            Stasi(r);
            Animal(r);
            Hall(r);
            Game(r);
        }

        // ---------- Hilfen ----------

        /// <summary>Läuft nur in einer Schicht; eine Pause wird beendet, sonst passierte nichts.</summary>
        static Func<string[], string> InShift(Func<string[], string> run) => a =>
        {
            if (GM == null || Day == null || Day.Mode != DayMode.Play || S.quota == null) return NoShift;
            GM.Clock.SetPaused(false);
            return run(a);
        };

        static bool Number(string[] a, int i, out float v)
        {
            v = 0f;
            return a.Length > i && float.TryParse(a[i].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v)
                && !float.IsNaN(v) && !float.IsInfinity(v);
        }

        static string Show(Feedback f, string ok) => f.IsOk ? ok : "!" + GM.Texts.Format(f.key, f.args ?? new (string, object)[0]);

        // ---------- Kommissar ----------

        static Inspection Visit()
        {
            if (S.inspection == null) Any<InspectionSystem>().ForceStart(false);
            S.inspection.arriveIn = 0f;
            return S.inspection;
        }

        static string StartVisit(bool boss)
        {
            if (S.inspection != null) return "!Es ist schon einer da. Erst: kommissar weg";
            if (boss) S.bossDone = false;
            Any<InspectionSystem>().ForceStart(boss);
            return (boss ? "Der Oberkommissar" : "Der Kommissar") + " kommt nach der Durchsage herein. Schneller: kommissar rein";
        }

        static void Inspector(ConsoleRegistry r)
        {
            r.Add("kommissar kontrolle", "", "Parteikontrolle starten", InShift(a => StartVisit(false)));
            r.Add("kommissar ober", "", "Kontrolle durch den Oberkommissar", InShift(a => StartVisit(true)));
            r.Add("kommissar rein", "", "sofort eintreten, ohne Durchsage abzuwarten", InShift(a => { Visit(); return "Er ist drin."; }));
            r.Add("kommissar kammer", "", "direkt vor die Kammer stellen", InShift(a =>
            {
                Visit().x = Cfg.layout.chamber.x + Cfg.inspection.range;
                return "Er steht vor der Kammer.";
            }));
            r.Add("kommissar verdacht", "<0-100>", "Verdacht setzen", InShift(a =>
            {
                if (!Number(a, 0, out float v)) return "!So: kommissar verdacht 60";
                Visit().suspicion = Mathf.Clamp(v, 0f, Cfg.inspection.suspMax);
                return "Verdacht " + S.inspection.suspicion.ToString("0");
            }));
            r.Add("kommissar wodka", "", "Wodka anbieten (Flasche gibt es dazu)", InShift(a =>
            {
                Visit();
                S.vodka++;
                var f = InspectionLogic.OfferVodka(S, Cfg);
                if (!f.IsOk) S.vodka--;
                return Show(f, "Er trinkt.");
            }));
            r.Add("kommissar bestanden", "", "Kontrolle sofort bestehen", InShift(a =>
            {
                var v = Visit();
                v.suspicion = v.pause = 0f;
                v.x = Cfg.inspector.endX - 0.01f;
                return "Bestanden.";
            }));
            r.Add("kommissar skandal", "", "Verdacht voll, Spielende", InShift(a =>
            {
                Visit().suspicion = Cfg.inspection.suspMax;
                return "Skandal.";
            }), null, true);
            Scene(r, "streit", "Wettsalutieren mit dem Direktor", InspectorAct.Quarrel, "!Der Direktor steht nicht am Geländer oder hat zu tun. Gleich noch mal versuchen.");
            Scene(r, "schnueffeln", "schnüffelt vor der Kammer", InspectorAct.Sniff);
            Scene(r, "monokel", "Monokel fällt herunter", InspectorAct.Monocle);
            Scene(r, "trinken", "beschlagnahmt ein Serum und mutiert", InspectorAct.Seize);
            Scene(r, "liste", "liest aus der Mängelliste vor", InspectorAct.Read);
            r.Add("kommissar verhoer", "[frage]", "Verhör, Antwort mit 1 bis 3 bei geschlossener Konsole", InShift(a =>
            {
                if (S.levelMode) return "!Im Level-Modus macht er das nicht.";
                Visit();
                string id = a.Length > 0 ? Array.Find(Questions(), q => string.Equals(q, a[0], StringComparison.OrdinalIgnoreCase)) : null;
                if (a.Length > 0 && id == null) return "!Es gibt: " + string.Join(", ", Questions());
                return Any<InspectorActs>().Trigger(InspectorAct.Ask, id) ? "Er fragt." : "!Keine passende Frage.";
            }), Questions, true);
            r.Add("kommissar mutation", "<name>", "eine bestimmte Mutation geben", InShift(a =>
            {
                string id = a.Length > 0 ? Array.Find(HumanMutations("inspector"), m => string.Equals(m, a[0], StringComparison.OrdinalIgnoreCase)) : null;
                if (id == null) return "!Es gibt: " + string.Join(", ", HumanMutations("inspector"));
                Visit();
                Any<InspectorActs>().ForceMutation(id);
                return "Er mutiert.";
            }), () => HumanMutations("inspector"));
            r.Add("kommissar weg", "", "Kontrolle abbrechen, ohne Folgen", InShift(a =>
            {
                if (S.inspection == null) return "!Es ist keiner da.";
                S.inspection = null;
                S.inspectionDoneAt = S.playTime;
                S.nextInspectionAt = S.playTime + Cfg.inspection.gapSec;
                S.authority = Cfg.authority.afterInspection;
                return "Er ist weg.";
            }));
        }

        static void Scene(ConsoleRegistry r, string name, string help, InspectorAct act, string failed = "!Geht gerade nicht.") =>
            r.Add("kommissar " + name, "", help, InShift(a =>
            {
                if (S.levelMode) return "!Im Level-Modus macht er das nicht.";
                Visit();
                return Any<InspectorActs>().Trigger(act) ? "Er bleibt stehen." : failed;
            }));

        static string[] Questions() => Array.ConvertAll(Cfg.inspectorActs.questions, q => q.id);

        static string[] HumanMutations(string who) =>
            Array.ConvertAll(Array.FindAll(Cfg.humanMutations.items, m => m.who == "both" || m.who == who), m => m.id);

        // ---------- Direktor ----------

        static Func<string[], string> WithBoss(Func<DirectorActs, UpperDirectorController, string[], string> run) => InShift(a =>
        {
            if (S.levelMode) return "!Im Level-Modus macht er das nicht. Tipp: spiel kreativ";
            if (TutorialLogic.Active(S, Cfg)) return "!Im Tutorial macht er das nicht. Tipp: spiel tutorialaus";
            var acts = Any<DirectorActs>();
            return acts == null ? "!Kein Direktor in der Szene." : run(acts, acts.GetComponent<UpperDirectorController>(), a);
        });

        static void Event(ConsoleRegistry r, string name, string help, DirectorEvent e, string answer = Queued) =>
            r.Add("direktor " + name, "", help, WithBoss((d, c, a) => { d.Trigger(e); return answer; }));

        static void Pose(ConsoleRegistry r, string name, string help, DirectorPose p, float sec) =>
            r.Add("direktor " + name, "", help, WithBoss((d, c, a) => { c.SetPose(p, sec); return "Haltung: " + name; }));

        static void Boss(ConsoleRegistry r)
        {
            Event(r, "drohen", "droht dir", DirectorEvent.Threat);
            Event(r, "werfen", "wirft etwas nach dir", DirectorEvent.Throw, "Er wirft, sobald er dich frei sehen kann.");
            Event(r, "rundgang", "Kontrollgang durch die Halle", DirectorEvent.Tour);
            Event(r, "schlafen", "Nickerchen", DirectorEvent.Nap);
            Event(r, "moskau", "Anruf aus Moskau", DirectorEvent.Moscow);
            r.Add("direktor wunsch", "[wunsch|ja|nein]", "Sonderwunsch äußern, erfüllen oder platzen lassen", WithBoss((d, c, a) =>
            {
                string id = a.Length > 0 ? a[0] : null;
                if (id == "ja" || id == "nein") return d.EndWish(id == "ja") ? "Erledigt." : "!Er wünscht sich gerade nichts.";
                return d.Wish(id) ? "Wunsch: " + GM.Texts.Get("mutations." + S.wish.id) : "!So: direktor wunsch, oder mit einem von: " + string.Join(", ", Wishes());
            }), () => Wishes("ja", "nein"));
            r.Add("direktor serum", "<a|b|c>", "Serum im Kaviar: Mutation nach Stoff", WithBoss((d, c, a) =>
            {
                int k = a.Length > 0 ? "abc".IndexOf(a[0].ToLowerInvariant()[0]) : -1;
                if (k < 0) return "!So: direktor serum b";
                d.Spice(new Dose(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0));
                return "Er mutiert.";
            }), () => new[] { "a", "b", "c" });
            r.Add("direktor nebenwirkung", "<name>", "zufällige Mutation mit dieser Nebenwirkung", WithBoss((d, c, a) =>
            {
                string id = a.Length > 0 ? Array.Find(HumanSide.All, m => string.Equals(m, a[0], StringComparison.OrdinalIgnoreCase)) : null;
                if (id == null) return "!Es gibt: " + string.Join(", ", HumanSide.All);
                var all = HumanMutations("director");
                d.Spice(all[UnityEngine.Random.Range(0, all.Length)], id);
                return "Er mutiert.";
            }), () => HumanSide.All);
            r.Add("direktor mutation", "<name>", "eine bestimmte Mutation geben", WithBoss((d, c, a) =>
            {
                string id = a.Length > 0 ? Array.Find(HumanMutations("director"), m => string.Equals(m, a[0], StringComparison.OrdinalIgnoreCase)) : null;
                if (id == null) return "!Es gibt: " + string.Join(", ", HumanMutations("director"));
                d.Spice(id);
                return "Er mutiert.";
            }), () => HumanMutations("director"));
            r.Add("direktor schlagen", "", "Schlag wie von Hand, beim dritten kommt die Stasi", WithBoss((d, c, a) =>
            {
                if (c.IsDown) return "!Er liegt schon.";
                c.GetComponent<DirectorPoke>().Execute();
                return "Zack.";
            }));
            r.Add("direktor toben", "", "Wutanfall", WithBoss((d, c, a) => { c.StartFury(Cfg.anger.punchFurySec); return "Er tobt."; }));
            r.Add("direktor jubeln", "", "Freudentanz wie beim Kaviar", WithBoss((d, c, a) => { c.CelebrateCaviar(); return "Er freut sich."; }));
            Pose(r, "lachen", "lacht", DirectorPose.Laugh, 4f);
            Pose(r, "ducken", "geht in Deckung", DirectorPose.Duck, 3f);
            Pose(r, "nase", "hält sich die Nase zu", DirectorPose.HoldNose, 4f);
            r.Add("direktor wut", "<0-100>", "Wut setzen, bei 100 kommt die Stasi", InShift(a =>
            {
                if (!Number(a, 0, out float v)) return "!So: direktor wut 70";
                S.AddAnger(v - S.anger, Cfg);
                return "Wut " + S.anger.ToString("0");
            }));
        }

        static string[] Wishes(params string[] more)
        {
            var list = Cfg.directorActs.wishes;
            var ids = new string[list.Length + more.Length];
            for (int i = 0; i < list.Length; i++) ids[i] = list[i].id;
            more.CopyTo(ids, list.Length);
            return ids;
        }

        // ---------- Stasi und Spielende ----------

        static void Stasi(ConsoleRegistry r)
        {
            r.Add("stasi wut", "", "Festnahme, weil der Direktor tobt", InShift(a => { Day.CallStasi(); return "Sie kommen."; }), null, true);
            r.Add("stasi plan", "", "Festnahme wegen verfehlter Pläne", InShift(a => { Day.CallStasi(true); return "Sie kommen."; }), null, true);
            r.Add("stasi mine", "", "direkt in die Mine in Sibirien", InShift(a =>
            {
                Day.CallStasi(true);
                Any<ArrestEscort>().SkipToMine();
                return "Sibirien.";
            }), null, true);
            r.Add("ende", "<final|entlassen|skandal|sibirien>", "Endbildschirm zeigen", InShift(a =>
            {
                int k = a.Length > 0 ? Array.IndexOf(Ends, a[0].ToLowerInvariant()) : -1;
                if (k < 0) return "!So: ende " + string.Join(" | ", Ends);
                Day.GameOver((GameOverKind)k);
                return "Ende.";
            }), () => Ends, true);
        }

        /// <summary>Reihenfolge wie GameOverKind.</summary>
        static readonly string[] Ends = { "final", "entlassen", "skandal", "sibirien" };

        // ---------- Tier ----------

        static Func<string[], string> WithAnimal(Func<Chamber, string[], string> run) => InShift(a =>
        {
            var ch = Any<Chamber>();
            return ch.HasLivingAnimal ? run(ch, a) : "!Kein Tier in der Kammer. Tipp: tier kuh (und kurz warten)";
        });

        static string Clone(AnimalKind kind)
        {
            var ch = Any<Chamber>();
            if (ch.State != AnimalState.Empty) ch.Clear();
            S.contaminated = S.beltBroken = false;
            S.blackoutTimer = 0f;
            // Kostet hier nichts
            float money = S.Money;
            S.SetMoney(money + OrderLogic.CloneCost(Cfg, kind));
            var f = ch.Clone(kind);
            S.SetMoney(money);
            return Show(f, "Kommt aufs Band.");
        }

        static void Animal(ConsoleRegistry r)
        {
            r.Add("tier kuh", "", "Kuh klonen, ein altes Tier verschwindet", InShift(a => Clone(AnimalKind.Cow)));
            r.Add("tier huhn", "", "Huhn klonen, ein altes Tier verschwindet", InShift(a => Clone(AnimalKind.Hen)));
            r.Add("tier serum", "<a> <b> <c>", "Serum sofort sprühen, z. B. tier serum 4 0 0", WithAnimal((ch, a) =>
            {
                if (!Number(a, 0, out float x) || !Number(a, 1, out float y) || !Number(a, 2, out float z) || x < 0 || y < 0 || z < 0 || x + y + z < 1)
                    return "!So: tier serum 4 0 0";
                S.serums.Add(new Serum(new Dose(Mathf.Min(10, (int)x), Mathf.Min(10, (int)y), Mathf.Min(10, (int)z)), SerumStage.Ready));
                var f = ch.Spray(S.serums.Count - 1);
                if (!f.IsOk) S.serums.RemoveAt(S.serums.Count - 1);
                EventBus.RaiseSerumRackChanged();
                return Show(f, "Gesprüht.");
            }));
            r.Add("tier mutation", "<name>", "eine bestimmte Mutation geben (TAB zeigt alle)", WithAnimal((ch, a) =>
            {
                string id = Array.Find(Mutations(), m => a.Length > 0 && string.Equals(m, a[0], StringComparison.OrdinalIgnoreCase));
                if (id == null) return "!Es gibt: " + string.Join(", ", Mutations());
                if (!ch.Stats.mutations.Contains(id)) ch.Stats.mutations.Add(id);
                return GM.Texts.Get("mutations." + id);
            }), Mutations);
            r.Add("tier instabil", "", "wird instabil und explodiert bald", WithAnimal((ch, a) =>
            {
                var kind = ch.Stats.kind;
                if (kind != AnimalKind.Cow) return "!Geht nur mit einer Kuh.";
                ch.SpawnTutorialUnstableCow();
                ch.Stats.unstableTimer = Cfg.risks.unstableCountdownSec;
                return "Not-Stopp oder Deckung.";
            }));
            r.Add("tier explosion", "", "explodiert sofort", WithAnimal((ch, a) => { ch.Explode(); return "Bumm."; }));
            r.Add("tier schweben", "", "schwebt davon", WithAnimal((ch, a) => { ch.FlyAway(); return "Tschüss."; }));
            r.Add("tier weg", "", "Kammer leeren", InShift(a => { Any<Chamber>().Clear(); return "Kammer leer."; }));
        }

        static string[] Mutations() => Array.ConvertAll(GameSettings.Creepy ? Cfg.mutations.creepyItems : Cfg.mutations.items, m => m.id);

        // ---------- Halle ----------

        static void Hall(ConsoleRegistry r)
        {
            r.Add("halle strom", "", "Stromausfall", InShift(a =>
            {
                S.blackoutTimer = Cfg.risks.blackoutSec;
                GM.Toast("ui.toasts.cableTorn", ToastKind.Bad);
                EventBus.RaiseRisk(RiskEvent.CableTorn);
                return "Licht aus.";
            }));
            r.Add("halle band", "", "Förderband reißt", InShift(a =>
            {
                S.beltBroken = true;
                GM.Toast("ui.toasts.beltBroken", ToastKind.Bad);
                EventBus.RaiseRisk(RiskEvent.BeltBroken);
                return "Band gerissen.";
            }));
            r.Add("halle verseucht", "", "Luft verseuchen", InShift(a => { S.contaminated = true; return "Es stinkt."; }));
            r.Add("halle heil", "", "Strom, Band und Luft in Ordnung bringen", InShift(a =>
            {
                S.blackoutTimer = S.cleanTimer = 0f;
                S.beltBroken = S.contaminated = false;
                return "Alles heil.";
            }));
            r.Add("halle laken", "", "Laken über die Kammer oder wieder weg", InShift(a =>
            {
                S.chamberCovered = !S.chamberCovered;
                EventBus.RaiseClothChanged(S.chamberCovered);
                return S.chamberCovered ? "Verdeckt." : "Offen.";
            }));
            r.Add("halle krank", "", "dich mit Mutation anstecken", InShift(a => { Any<InfectionSystem>().ForceInfect(); return "Gute Besserung."; }));
        }

        // ---------- Spiel ----------

        static void Game(ConsoleRegistry r)
        {
            r.Add("spiel kreativ", "", "vom Hauptmenü direkt in den Kreativmodus", a =>
            {
                if (Day.Mode != DayMode.Intro) return "!Geht nur im Hauptmenü.";
                Day.StartCreativeMode();
                return "Kreativmodus läuft.";
            });
            r.Add("spiel tutorialaus", "", "Tutorial beenden", InShift(a => { S.tutorialStep = -1; return "Tutorial aus."; }));
            r.Add("spiel plan", "<1-5>", "zu einem Plan springen", InShift(a =>
            {
                if (!Number(a, 0, out float v) || v < 1 || v > Cfg.day.plans) return "!So: spiel plan 3 (1 bis " + Cfg.day.plans + ")";
                S.planIdx = (int)v - 1;
                return "Plan " + (int)v + ". Die Sollmengen ändern sich erst in der nächsten Schicht.";
            }));
            r.Add("spiel erfuellt", "", "Soll dieser Schicht erfüllen", InShift(a =>
            {
                var q = S.quota;
                q.prod.m = Mathf.Max(q.prod.m, q.target.m);
                q.prod.e = Mathf.Max(q.prod.e, q.target.e);
                q.prod.f = Mathf.Max(q.prod.f, q.target.f);
                return "Plan erfüllt.";
            }));
            r.Add("spiel feierabend", "", "Schicht beenden", InShift(a => { S.quota.left = 0.05f; return "Feierabend."; }), null, true);
            r.Add("spiel geld", "<betrag>", "Kasse setzen", InShift(a =>
            {
                if (!Number(a, 0, out float v)) return "!So: spiel geld 5000";
                S.SetMoney(Mathf.Clamp(v, 0f, 9999999f));
                return "Kasse: " + S.Money.ToString("0") + " SM";
            }));
            r.Add("spiel vorrat", "", "von allem 20 Stück", InShift(a =>
            {
                for (int i = 0; i < 3; i++) S.substances[i] = 20;
                S.antidote = S.vodka = S.caviar = S.cloths = 20;
                S.NotifyInventoryChanged();
                return "Lager voll.";
            }));
            r.Add("spiel zeit", "<faktor>", "Zeitraffer, 1 = normal, höchstens 10", InShift(a =>
            {
                if (!Number(a, 0, out float v) || v < 0.1f || v > 10f) return "!So: spiel zeit 5 (0,1 bis 10)";
                GM.Clock.SetTimeScale(v);
                return "Zeit ×" + v.ToString("0.##");
            }));
            r.Add("spiel tv", "", "Staatsfernsehen, Sondersendung", InShift(a => { Day.ShowNews(false); return "Sendung läuft."; }), null, true);
            r.Add("spiel grusel", "<an|aus>", "Gruselmodus umschalten", a =>
            {
                if (a.Length == 0 || a[0] != "an" && a[0] != "aus") return "!So: spiel grusel an";
                GameSettings.Creepy = a[0] == "an";
                return "Gruselmodus " + a[0] + ".";
            }, () => new[] { "an", "aus" });
        }

        static string Status()
        {
            if (GM == null || Day == null) return "!Kein Spiel.";
            var ch = Any<Chamber>();
            var v = S.inspection;
            string t = $"Ablauf {Day.Mode} · Tag {S.dayNum} · Plan {S.planIdx + 1} · Rest {(S.quota != null ? S.quota.left : 0f):0} s · Kasse {S.Money:0} SM · Zeit ×{GM.Clock.TimeScale:0.##}";
            t += $"\nDirektor: Wut {S.anger:0} · {(S.directorAsleep ? "schläft" : "wach")} · Wunsch {(S.wish != null ? S.wish.id + " noch " + S.wish.left.ToString("0") + " s" : "keiner")}";
            t += v != null
                ? $"\nKommissar: {(v.boss ? "Oberkommissar" : "Kommissar")} · {(v.arriveIn > 0f ? "vor der Tür" : "in der Halle")} · Verdacht {v.suspicion:0}"
                : $"\nKommissar: nicht da · Parteikontrolle {S.authority:0}";
            if (ch != null)
                t += $"\nTier: {(ch.HasLivingAnimal ? (ch.Stats.kind == AnimalKind.Cow ? "Kuh" : "Huhn") + " " + ch.Stats.dose.Key + " · " + string.Join(", ", ch.Stats.mutations) : ch.State.ToString())}";
            return t;
        }
    }
}
