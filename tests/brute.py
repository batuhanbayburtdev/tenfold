"""Independent verifier: enumerate full expression trees (5 bracket shapes x orderings x operators)
with exact Fractions. Shares no code with tf.engine, so agreement is a real cross-check."""
from fractions import Fraction as F
from itertools import permutations, product


def _apply(op, a, b):
    if op == "+":
        return a + b
    if op == "-":
        return a - b
    if op == "*":
        return a * b
    return None if b == 0 else a / b


def _ok(r, int_only, no_neg):
    if r is None:
        return False
    if int_only and r.denominator != 1:
        return False
    if no_neg and r < 0:
        return False
    return True


def solvable(nums, target, ops="+-*/", int_only=False, no_neg=False):
    target = F(target)
    for a, b, c, d in set(permutations([F(x) for x in nums])):
        for o1, o2, o3 in product(ops, repeat=3):
            # shape trees: each lambda returns the final value or None if an intermediate breaks a rule
            def node(op, x, y):
                if x is None or y is None:
                    return None
                r = _apply(op, x, y)
                return r if _ok(r, int_only, no_neg) else None
            shapes = (
                node(o3, node(o2, node(o1, a, b), c), d),
                node(o3, node(o1, a, node(o2, b, c)), d),
                node(o2, node(o1, a, b), node(o3, c, d)),
                node(o1, a, node(o3, node(o2, b, c), d)),
                node(o1, a, node(o2, b, node(o3, c, d))),
            )
            if any(s is not None and s == target for s in shapes):
                return True
    return False
