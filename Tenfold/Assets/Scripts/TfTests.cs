using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tenfold
{
    [Serializable] public class GoldenCase
    {
        public string name; public int[] nums; public int target; public string ops;
        public bool intOnly, noNeg; public int ways, firstTotal, firstDead; public double botWin;
    }
    [Serializable] public class GoldenPack { public GoldenCase[] cases; }

    // Replays the cases the Python engine produced. The C# rules must give the same numbers.
    public static class TfTests
    {
        public static string Run(out int passed, out int total)
        {
            passed = 0; total = 0;
            var ta = Resources.Load<TextAsset>("golden_unity");
            if (ta == null) return "golden tests: file missing";
            var pack = JsonUtility.FromJson<GoldenPack>(ta.text);
            string firstFail = "";
            foreach (var c in pack.cases)
            {
                total++;
                var p = new Puzzle(c.nums, c.target, c.ops, c.intOnly, c.noNeg);
                int ft, fd; p.FirstStats(out ft, out fd);
                bool ok = p.Ways() == c.ways && ft == c.firstTotal && fd == c.firstDead && Math.Abs(p.BotWin() - c.botWin) < 1e-9;
                // hint chain must reach the target whenever the puzzle is solvable
                if (ok && c.ways > 0)
                {
                    var v = p.Start();
                    while (v.Count > 1)
                    {
                        Move m;
                        if (!p.Hint(v, out m)) { ok = false; break; }
                        v = Rules.Apply(v, m.i, m.j, m.r);
                    }
                    if (ok && v[0] != p.target) ok = false;
                }
                if (ok) passed++; else if (firstFail == "") firstFail = c.name;
            }
            return passed == total ? passed + "/" + total + " golden puzzles match Python" : passed + "/" + total + " golden puzzles match (first fail: " + firstFail + ")";
        }
    }
}
