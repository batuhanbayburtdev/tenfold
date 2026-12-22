"""Write Unity-friendly JSON (flat, JsonUtility-compatible) into the Unity project's Resources folder.

    python -m tf.unity_export <path-to-Resources>
"""
import json
import os
import sys

OUT = os.path.join(os.path.dirname(__file__), "..", "out")


def main(dest):
    os.makedirs(dest, exist_ok=True)
    lv = json.load(open(os.path.join(OUT, "levels.json")))["levels"]
    levels = [{"id": L["id"], "nums": L["nums"], "target": L["target"], "ops": L["ops"], "intOnly": L["int_only"],
               "noNeg": L["no_neg"], "difficulty": L["difficulty"], "ways": L["ways"]} for L in lv]
    json.dump({"levels": levels}, open(os.path.join(dest, "levels_unity.json"), "w"))
    json.dump(json.load(open(os.path.join(OUT, "golden.json"))), open(os.path.join(dest, "golden_unity.json"), "w"))
    print("wrote levels_unity.json, golden_unity.json ->", dest)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "../Tenfold/Assets/Resources")
