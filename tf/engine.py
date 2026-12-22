"""Rules + exact solver for the four-number target puzzle.

A state is a sorted tuple of Fractions. A move combines two numbers with an operator into one,
so a puzzle is solved in exactly three moves. Constraints make levels differ:
  ops      which operators are allowed (subset of "+-*/")
  int_only every intermediate result must be a whole number
  no_neg   no intermediate result may be negative
All arithmetic is exact (Fractions), so there is no floating-point doubt about "equals the target".
"""
from __future__ import annotations

import math
from fractions import Fraction as F
from functools import lru_cache

ALL_OPS = "+-*/"


def moves(values, ops=ALL_OPS, int_only=False, no_neg=False):
    """Yield (i, j, op, result): i is the left operand's index, j the right operand's index.
    Commutative ops are emitted once (i < j); - and / are emitted in both orders."""
    n = len(values)
    for i in range(n):
        for j in range(n):
            if i == j:
                continue
            a, b = values[i], values[j]
            for op in ops:
                if op in "+*" and i > j:
                    continue
                if op == "+":
                    r = a + b
                elif op == "*":
                    r = a * b
                elif op == "-":
                    r = a - b
                else:
                    if b == 0:
                        continue
                    r = a / b
                if no_neg and r < 0:
                    continue
                if int_only and r.denominator != 1:
                    continue
                yield i, j, op, r


def apply(values, i, j, r):
    """Replace the two operands with the result (result goes where the left operand was)."""
    out = []
    for k, v in enumerate(values):
        if k == i:
            out.append(r)
        elif k != j:
            out.append(v)
    return out


def key(values):
    return tuple(sorted(values))


def next_states(state, ops, int_only, no_neg):
    """Distinct successor states (sorted tuples)."""
    return {key(apply(state, i, j, r)) for i, j, _op, r in moves(list(state), ops, int_only, no_neg)}


class Puzzle:
    def __init__(self, nums, target, ops=ALL_OPS, int_only=False, no_neg=False):
        self.nums = tuple(int(x) for x in nums)
        self.target = F(target)
        self.ops = "".join(o for o in ALL_OPS if o in ops)
        self.int_only = bool(int_only)
        self.no_neg = bool(no_neg)
        self._ways = {}
        self._win = {}

    # ---- counting ----
    def ways(self, state=None):
        """Number of distinct state paths that end on the target (each distinct successor counted once)."""
        if state is None:
            state = key([F(x) for x in self.nums])
        if state in self._ways:
            return self._ways[state]
        if len(state) == 1:
            w = 1 if state[0] == self.target else 0
        else:
            w = sum(self.ways(s) for s in next_states(state, self.ops, self.int_only, self.no_neg))
        self._ways[state] = w
        return w

    def bot_win(self, state=None):
        """Exact win probability of a bot that picks a uniformly random legal move each turn."""
        if state is None:
            state = key([F(x) for x in self.nums])
        if state in self._win:
            return self._win[state]
        if len(state) == 1:
            p = 1.0 if state[0] == self.target else 0.0
        else:
            ms = list(moves(list(state), self.ops, self.int_only, self.no_neg))
            if not ms:
                p = 0.0
            else:
                p = sum(self.bot_win(key(apply(list(state), i, j, r))) for i, j, _o, r in ms) / len(ms)
        self._win[state] = p
        return p

    def first_move_stats(self):
        start = key([F(x) for x in self.nums])
        succ = next_states(start, self.ops, self.int_only, self.no_neg)
        dead = sum(1 for s in succ if self.ways(s) == 0)
        return len(succ), dead

    def hint(self, values):
        """First move (i, j, op) on `values` (tile order) that keeps the puzzle solvable, or None."""
        vals = [F(v) for v in values]
        for i, j, op, r in moves(vals, self.ops, self.int_only, self.no_neg):
            if self.ways(key(apply(vals, i, j, r))) > 0:
                return i, j, op
        return None


def metrics(p: Puzzle):
    start_ways = p.ways()
    total, dead = p.first_move_stats()
    # feature probes: does the puzzle still work without fractions / without division / without negatives?
    int_ok = Puzzle(p.nums, p.target, p.ops, True, p.no_neg).ways() > 0
    nodiv_ok = Puzzle(p.nums, p.target, p.ops.replace("/", ""), p.int_only, p.no_neg).ways() > 0 if "/" in p.ops else True
    return {
        "ways": start_ways,
        "solvable": start_ways > 0,
        "first_total": total,
        "first_dead": dead,
        "dead_ratio": (dead / total) if total else 1.0,
        "bot_win": p.bot_win(),
        "needs_fraction": start_ways > 0 and not int_ok,
        "needs_division": start_ways > 0 and not nodiv_ok,
    }


def difficulty(m, p: Puzzle):
    """0-100. Fewer solutions, more dead-end first moves, a clueless bot failing, needing fractions /
    division and a restricted operator set all push it up."""
    if not m["solvable"]:
        return 100.0
    s_ways = max(0.0, 1.0 - math.log(m["ways"]) / math.log(60))
    s_bot = 1.0 - min(1.0, m["bot_win"] * 4.0)
    s_dead = m["dead_ratio"]
    s_frac = 1.0 if m["needs_fraction"] else 0.0
    s_div = 1.0 if m["needs_division"] else 0.0
    s_ops = (4 - len(p.ops)) / 3.0
    s_flags = 0.5 * p.int_only + 0.5 * p.no_neg
    d = 0.30 * s_ways + 0.25 * s_bot + 0.15 * s_dead + 0.12 * s_frac + 0.08 * s_div + 0.06 * s_ops + 0.04 * s_flags
    return round(100.0 * d, 1)
