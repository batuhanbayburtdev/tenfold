using System;
using System.Collections.Generic;
using System.Text;

namespace Tenfold
{
    // Exact rational number: no floating-point doubt about "equals the target".
    public struct Frac : IComparable<Frac>, IEquatable<Frac>
    {
        public readonly long n, d;   // d > 0, always reduced

        public Frac(long num, long den = 1)
        {
            if (den < 0) { num = -num; den = -den; }
            long g = Gcd(num < 0 ? -num : num, den);
            if (g > 1) { num /= g; den /= g; }
            n = num; d = den;
        }

        static long Gcd(long a, long b) { while (b != 0) { long t = a % b; a = b; b = t; } return a == 0 ? 1 : a; }

        public bool IsInt { get { return d == 1; } }
        public bool IsNeg { get { return n < 0; } }
        public bool IsZero { get { return n == 0; } }

        public static Frac operator +(Frac a, Frac b) { return new Frac(a.n * b.d + b.n * a.d, a.d * b.d); }
        public static Frac operator -(Frac a, Frac b) { return new Frac(a.n * b.d - b.n * a.d, a.d * b.d); }
        public static Frac operator *(Frac a, Frac b) { return new Frac(a.n * b.n, a.d * b.d); }
        public static Frac operator /(Frac a, Frac b) { return new Frac(a.n * b.d, a.d * b.n); }

        public int CompareTo(Frac o) { return (n * o.d).CompareTo(o.n * d); }
        public bool Equals(Frac o) { return n == o.n && d == o.d; }
        public override bool Equals(object o) { return o is Frac && Equals((Frac)o); }
        public override int GetHashCode() { return (int)(n * 31 + d); }
        public static bool operator ==(Frac a, Frac b) { return a.Equals(b); }
        public static bool operator !=(Frac a, Frac b) { return !a.Equals(b); }
        public override string ToString() { return d == 1 ? n.ToString() : n + "/" + d; }
    }

    public struct Move { public int i, j; public char op; public Frac r; }

    public static class Rules
    {
        public const string AllOps = "+-*/";

        // Same order as the Python engine: i, j, then operators in the order given.
        // i is the left operand, j the right. Commutative ops are listed once (i < j).
        public static List<Move> Moves(List<Frac> v, string ops, bool intOnly, bool noNeg)
        {
            var res = new List<Move>();
            int n = v.Count;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    if (i == j) continue;
                    Frac a = v[i], b = v[j];
                    for (int k = 0; k < ops.Length; k++)
                    {
                        char op = ops[k];
                        if ((op == '+' || op == '*') && i > j) continue;
                        Frac r;
                        if (op == '+') r = a + b;
                        else if (op == '*') r = a * b;
                        else if (op == '-') r = a - b;
                        else { if (b.IsZero) continue; r = a / b; }
                        if (noNeg && r.IsNeg) continue;
                        if (intOnly && !r.IsInt) continue;
                        res.Add(new Move { i = i, j = j, op = op, r = r });
                    }
                }
            return res;
        }

        // The result takes the place of the left operand; the right operand disappears.
        public static List<Frac> Apply(List<Frac> v, int i, int j, Frac r)
        {
            var o = new List<Frac>(v.Count - 1);
            for (int k = 0; k < v.Count; k++)
            {
                if (k == i) o.Add(r);
                else if (k != j) o.Add(v[k]);
            }
            return o;
        }

        public static List<Frac> Sorted(List<Frac> v) { var s = new List<Frac>(v); s.Sort(); return s; }

        public static string Key(List<Frac> v)
        {
            var s = Sorted(v);
            var sb = new StringBuilder();
            for (int i = 0; i < s.Count; i++) { if (i > 0) sb.Append(','); sb.Append(s[i].n).Append('/').Append(s[i].d); }
            return sb.ToString();
        }
    }

    public class Puzzle
    {
        public readonly int[] nums;
        public readonly Frac target;
        public readonly string ops;
        public readonly bool intOnly, noNeg;
        readonly Dictionary<string, long> waysMemo = new Dictionary<string, long>();
        readonly Dictionary<string, double> winMemo = new Dictionary<string, double>();

        public Puzzle(int[] nums, int target, string ops, bool intOnly, bool noNeg)
        {
            this.nums = nums; this.target = new Frac(target);
            // keep operators in canonical order, like the Python side
            var sb = new StringBuilder();
            foreach (char c in Rules.AllOps) if (ops.IndexOf(c) >= 0) sb.Append(c);
            this.ops = sb.ToString(); this.intOnly = intOnly; this.noNeg = noNeg;
        }

        public List<Frac> Start()
        {
            var v = new List<Frac>();
            foreach (int x in nums) v.Add(new Frac(x));
            return v;
        }

        // distinct successor states (sorted), keyed by canonical string
        Dictionary<string, List<Frac>> Next(List<Frac> state)
        {
            var d = new Dictionary<string, List<Frac>>();
            foreach (var m in Rules.Moves(state, ops, intOnly, noNeg))
            {
                var s = Rules.Sorted(Rules.Apply(state, m.i, m.j, m.r));
                string k = Rules.Key(s);
                if (!d.ContainsKey(k)) d[k] = s;
            }
            return d;
        }

        public long Ways(List<Frac> state)
        {
            string key = Rules.Key(state);
            long w;
            if (waysMemo.TryGetValue(key, out w)) return w;
            if (state.Count == 1) w = state[0] == target ? 1 : 0;
            else { w = 0; foreach (var kv in Next(state)) w += Ways(kv.Value); }
            waysMemo[key] = w;
            return w;
        }

        public long Ways() { return Ways(Start()); }

        // exact win probability of a bot that picks a uniformly random legal move every turn
        public double BotWin(List<Frac> state)
        {
            string key = Rules.Key(state);
            double p;
            if (winMemo.TryGetValue(key, out p)) return p;
            if (state.Count == 1) p = state[0] == target ? 1.0 : 0.0;
            else
            {
                var ms = Rules.Moves(state, ops, intOnly, noNeg);
                if (ms.Count == 0) p = 0.0;
                else
                {
                    double sum = 0;
                    foreach (var m in ms) sum += BotWin(Rules.Sorted(Rules.Apply(state, m.i, m.j, m.r)));
                    p = sum / ms.Count;
                }
            }
            winMemo[key] = p;
            return p;
        }

        public double BotWin() { return BotWin(Start()); }

        public void FirstStats(out int total, out int dead)
        {
            var succ = Next(Start());
            total = succ.Count; dead = 0;
            foreach (var kv in succ) if (Ways(kv.Value) == 0) dead++;
        }

        // First move (in tile order) that keeps the puzzle solvable; false if the position is lost.
        public bool Hint(List<Frac> values, out Move hint)
        {
            foreach (var m in Rules.Moves(values, ops, intOnly, noNeg))
                if (Ways(Rules.Sorted(Rules.Apply(values, m.i, m.j, m.r))) > 0) { hint = m; return true; }
            hint = default(Move);
            return false;
        }
    }
}
