# Tenfold

A number puzzle: combine four numbers with + - × ÷ until one is left, and hit the target. 30 levels, each with its own target and rule limits (allowed operators, whole numbers only, no negatives). Original game, name, art and levels.

**Play:** (add your GitHub Pages link here)

## Development notes

Levels are generated and tuned in Python, then played in Unity (WebGL).

| Step | What |
|---|---|
| `tf/engine.py` | Exact solver on `Fraction`s. Counts distinct solution paths, dead-end first moves, random-bot win chance, and whether a level needs fractions or division |
| `tf/build.py` | Picks, per slot, the candidate whose difficulty score is closest to a target curve (spike every 5th level, breather after) |
| `tests/` | 6 tests, including solver parity with an independent brute force over expression trees on 1,200 random puzzles |
| `tf/golden.py` | Exports golden cases. The Unity port (`TfEngine.cs`) must match Python; the title screen shows "N/N golden puzzles match Python" |

![difficulty curve](out/difficulty_curve.png)

Coins buy cosmetics in the store: 4 tile skins, 5 colour themes, 5 backgrounds, 4 merge effects and 3 sound packs (all drawn or synthesised in code). Hints cost 15 coins and are only charged when a winning continuation exists. Stars: 3 clean, 2 with undo/reset, 1 with a hint.

## Commands

```
python -m pytest tests -q
python -m tf.build
python -m tf.golden
python -m tf.unity_export Tenfold/Assets/Resources
python art/make_art.py
```
