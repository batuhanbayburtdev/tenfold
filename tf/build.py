"""Generate 30 levels along a designed difficulty curve.

For each slot: sample many candidate puzzles from that range's template, solve + score each,
keep the one whose difficulty is closest to the slot's target.
Curve: steady ramp, a harder spike every 5th level, a breather right after it.
"""
from __future__ import annotations

import csv
import json
import os
import random
import sys

from .engine import ALL_OPS, Puzzle, difficulty, metrics

OUT = os.path.join(os.path.dirname(__file__), "..", "out")


def target_curve(n: int) -> float:
    d = 14 + 2.0 * n
    if n % 5 == 0:
        d += 12
    elif n % 5 == 1 and n > 1:
        d -= 8
    return max(10.0, min(88.0, d))


# Signature levels: the spike levels teach a new trick. 20 and 25 must need division, 30 must need fractions.
REQUIRE = {20: "div", 25: "div", 30: "frac"}


def template(n: int, rnd: random.Random):
    """Random puzzle parameters appropriate for level n."""
    if n in REQUIRE:
        return dict(hi=13, target=rnd.choice([10, 12, 14, 16, 18, 20, 24, 30]), ops=ALL_OPS, int_only=False, no_neg=False)
    if n <= 4:
        return dict(hi=9, target=10, ops=ALL_OPS, int_only=False, no_neg=False)
    if n <= 8:
        return dict(hi=9, target=rnd.choice([10, 12, 15, 24]), ops=ALL_OPS, int_only=False, no_neg=rnd.random() < .2)
    if n <= 14:
        return dict(hi=12, target=rnd.choice([6, 8, 10, 12, 15, 18, 20, 24]), ops=ALL_OPS,
                    int_only=rnd.random() < .25, no_neg=rnd.random() < .3)
    if n <= 22:
        ops = ALL_OPS if rnd.random() < .35 else "".join(sorted(rnd.sample(ALL_OPS, 3), key=ALL_OPS.index))
        return dict(hi=13, target=rnd.choice([6, 9, 10, 12, 14, 16, 18, 20, 24, 30]), ops=ops,
                    int_only=rnd.random() < .4, no_neg=rnd.random() < .4)
    ops = "".join(sorted(rnd.sample(ALL_OPS, rnd.choice([3, 3, 4])), key=ALL_OPS.index))
    return dict(hi=13, target=rnd.choice([7, 9, 11, 14, 16, 18, 21, 24, 30, 36]), ops=ops,
                int_only=rnd.random() < .5, no_neg=rnd.random() < .5)


def make_level(n: int, rnd: random.Random, seen: set, cands: int = 350):
    tgt = target_curve(n)
    if n in REQUIRE:
        cands = 1400
    best = None
    for _ in range(cands):
        t = template(n, rnd)
        nums = [rnd.randint(1, t["hi"]) for _ in range(4)]
        sig = (tuple(sorted(nums)), t["target"], t["ops"], t["int_only"], t["no_neg"])
        if sig in seen:
            continue
        p = Puzzle(nums, t["target"], t["ops"], t["int_only"], t["no_neg"])
        m = metrics(p)
        if not m["solvable"]:
            continue
        if REQUIRE.get(n) == "frac" and not m["needs_fraction"]:
            continue
        if REQUIRE.get(n) == "div" and not m["needs_division"]:
            continue
        d = difficulty(m, p)
        gap = abs(d - tgt)
        if best is None or gap < best[0]:
            best = (gap, nums, t, m, d, sig)
    gap, nums, t, m, d, sig = best
    seen.add(sig)
    rnd.shuffle(nums)
    return {
        "id": n, "nums": nums, "target": t["target"], "ops": t["ops"],
        "int_only": t["int_only"], "no_neg": t["no_neg"],
        "difficulty": d, "target_difficulty": round(tgt, 1),
        "ways": m["ways"], "dead_ratio": round(m["dead_ratio"], 3), "bot_win": round(m["bot_win"], 4),
        "needs_fraction": m["needs_fraction"], "needs_division": m["needs_division"],
    }


def main(levels: int = 30, seed: int = 11):
    rnd = random.Random(seed)
    seen: set = set()
    out = [make_level(n, rnd, seen) for n in range(1, levels + 1)]
    os.makedirs(OUT, exist_ok=True)
    with open(os.path.join(OUT, "levels.json"), "w") as f:
        json.dump({"levels": out}, f, indent=1)
    with open(os.path.join(OUT, "report.csv"), "w", newline="") as f:
        w = csv.writer(f)
        w.writerow(["level", "nums", "target", "ops", "int_only", "no_neg", "ways", "dead_ratio", "bot_win",
                    "needs_fraction", "needs_division", "difficulty", "target_difficulty"])
        for L in out:
            w.writerow([L["id"], " ".join(map(str, L["nums"])), L["target"], L["ops"], int(L["int_only"]), int(L["no_neg"]),
                        L["ways"], L["dead_ratio"], L["bot_win"], int(L["needs_fraction"]), int(L["needs_division"]),
                        L["difficulty"], L["target_difficulty"]])
    for L in out:
        print(f'{L["id"]:2d} {str(L["nums"]):18s} ->{L["target"]:>3} ops={L["ops"]:4s} int={int(L["int_only"])} neg={int(L["no_neg"])} '
              f'ways={L["ways"]:3d} dead={L["dead_ratio"]:.2f} bot={L["bot_win"]:.3f} frac={int(L["needs_fraction"])} '
              f'd={L["difficulty"]:5.1f} (target {L["target_difficulty"]})')
    return out


if __name__ == "__main__":
    main(*(int(a) for a in sys.argv[1:]))
