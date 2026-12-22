import os
import random
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
sys.path.insert(0, os.path.dirname(__file__))

from fractions import Fraction as F

from brute import solvable as brute_solvable
from tf.engine import ALL_OPS, Puzzle, apply, key, metrics, moves


def test_classic_needs_fractions():
    p = Puzzle([8, 3, 8, 3], 24)
    m = metrics(p)
    assert m["solvable"] and m["needs_fraction"] and m["ways"] == 1
    assert not metrics(Puzzle([8, 3, 8, 3], 24, int_only=True))["solvable"]


def test_unsolvable_and_division_by_zero():
    assert not metrics(Puzzle([1, 1, 1, 1], 10))["solvable"]
    for i, j, op, r in moves([F(0), F(5)], "/"):
        assert not (j == 0)  # never divide by zero


def test_no_neg_blocks_negative_intermediates():
    for _i, _j, _op, r in moves([F(2), F(5)], "-", no_neg=True):
        assert r >= 0


def test_matches_independent_brute_force():
    rnd = random.Random(2024)
    checked = 0
    for _ in range(1200):
        nums = [rnd.randint(1, 13) for _ in range(4)]
        target = rnd.choice([6, 8, 10, 12, 15, 18, 24])
        ops = "".join(rnd.sample(ALL_OPS, rnd.choice([2, 3, 4])))
        int_only, no_neg = rnd.random() < .4, rnd.random() < .4
        mine = Puzzle(nums, target, ops, int_only, no_neg).ways() > 0
        theirs = brute_solvable(nums, target, ops, int_only, no_neg)
        assert mine == theirs, (nums, target, ops, int_only, no_neg, mine, theirs)
        checked += 1
    assert checked == 1200


def test_hint_always_leads_to_a_win():
    rnd = random.Random(5)
    done = 0
    while done < 150:
        nums = [rnd.randint(1, 13) for _ in range(4)]
        p = Puzzle(nums, rnd.choice([10, 12, 24]), "".join(rnd.sample(ALL_OPS, 3)), rnd.random() < .3, rnd.random() < .3)
        if p.ways() == 0:
            continue
        vals = [F(x) for x in nums]
        while len(vals) > 1:
            h = p.hint(vals)
            assert h is not None
            i, j, op = h
            r = next(r for ii, jj, o, r in moves(vals, p.ops, p.int_only, p.no_neg) if (ii, jj, o) == h)
            vals = apply(vals, i, j, r)
        assert vals[0] == p.target
        done += 1


def test_bot_win_is_a_probability_and_zero_when_unsolvable():
    p = Puzzle([2, 3, 4, 6], 24)
    assert 0 < p.bot_win() <= 1
    assert Puzzle([1, 1, 1, 1], 10).bot_win() == 0.0
