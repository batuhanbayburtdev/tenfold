"""Golden cases: the Unity C# engine must reproduce these numbers exactly (bot_win to 1e-9).

Hand-picked edge cases + a sample of generated levels. Written to out/golden.json.
"""
import json
import os

from .engine import Puzzle, metrics

OUT = os.path.join(os.path.dirname(__file__), "..", "out")

HAND = [
    # name, nums, target, ops, int_only, no_neg
    ("classic_fraction", [8, 3, 8, 3], 24, "+-*/", False, False),
    ("classic_fraction_int_only_unsolvable", [8, 3, 8, 3], 24, "+-*/", True, False),
    ("all_ones_unsolvable", [1, 1, 1, 1], 10, "+-*/", False, False),
    ("plus_only", [2, 3, 4, 1], 10, "+", False, False),
    ("times_only", [2, 3, 2, 1], 12, "*", False, False),
    ("minus_div_no_neg", [9, 3, 6, 2], 7, "-/", False, True),
    ("zero_division_guard", [5, 5, 1, 1], 6, "+-*/", False, False),
    ("duplicates_heavy", [4, 4, 4, 4], 10, "+-*/", False, False),
    ("no_neg_and_int", [10, 12, 7, 8], 14, "+-*/", True, True),
    ("division_needed", [4, 7, 8, 8], 10, "+-*/", False, False),
]


def case(name, nums, target, ops, int_only, no_neg):
    p = Puzzle(nums, target, ops, int_only, no_neg)
    m = metrics(p)
    return {"name": name, "nums": list(nums), "target": target, "ops": ops, "intOnly": int_only, "noNeg": no_neg,
            "ways": m["ways"], "firstTotal": m["first_total"], "firstDead": m["first_dead"], "botWin": m["bot_win"]}


def main():
    cases = [case(*h) for h in HAND]
    lv = json.load(open(os.path.join(OUT, "levels.json")))["levels"]
    for L in lv[::3]:
        cases.append(case(f"level_{L['id']}", L["nums"], L["target"], L["ops"], L["int_only"], L["no_neg"]))
    json.dump({"cases": cases}, open(os.path.join(OUT, "golden.json"), "w"), indent=1)
    print(len(cases), "golden cases ->", os.path.join(OUT, "golden.json"))


if __name__ == "__main__":
    main()
