#!/usr/bin/env python3
"""Adds invented gear for the character played last to a running almanac, for looking at Notebook and Gear.

    python3 demo/add-gear.py [address] [character]     (default http://localhost:5210 and IsoldeFrostwake)
"""
import json
import sys
import urllib.error
import urllib.request
import uuid

ADDRESS = (sys.argv[1] if len(sys.argv) > 1 else "http://localhost:5210").rstrip("/")
CHARACTER = sys.argv[2] if len(sys.argv) > 2 else "IsoldeFrostwake"


def tell(path, **command):
    request = urllib.request.Request(f"{ADDRESS}{path}", json.dumps(command).encode(), {"Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(request) as answer:
            result = json.load(answer)
    except urllib.error.HTTPError as refusal:
        result = json.load(refusal)
    if not result["isSuccess"]:
        problems = [problem["message"] for problem in result["validationResults"]] or result["exceptionMessages"]
        sys.exit(f"{path}: {' '.join(problems)}")


def rare(kind, name, base, level, *lines):
    return f"Item Class: {kind}\nRarity: Rare\n{name}\n{base}\n--------\nItem Level: {level}\n--------\n" + "\n".join(lines)


# Text, slot (null: kept, not worn), where it came from, divine paid, note
GEAR = [
    (rare("Helmets", "Pale Crest", "Hallowed Crown", 78, "+94 to maximum Energy Shield", "+38% to Fire Resistance", "+22% to Lightning Resistance"), "helmet", "dropped", 0, ""),
    (rare("Body Armours", "Rime Shroud", "Vile Robe", 81, "+142 to maximum Energy Shield", "+97 to maximum Life", "+31% to Cold Resistance"), "bodyArmour", "bought", 4, "Bought the evening the gloves sold"),
    (rare("Boots", "Fleet Stride", "Sandsworn Sandals", 80, "30% increased Movement Speed", "+36% to Lightning Resistance", "+17% to Chaos Resistance"), "boots", "dropped", 0, "From a corrupted map"),
    (rare("Belts", "Storm Cord", "Heavy Belt", 77, "+118 to maximum Life", "+29% to Fire Resistance"), "belt", "crafted", 0, ""),
    (rare("Rings", "Glyph Loop", "Sapphire Ring", 79, "+28% to Cold Resistance", "+64 to maximum Mana", "+19% to Lightning Resistance"), "leftRing", "dropped", 0, ""),
    (rare("Rings", "Doom Whorl", "Sapphire Ring", 81, "+87 to maximum Life", "+38% to Fire Resistance", "24% increased Cast Speed"), None, "dropped", 0, "Sold it, still miss it"),
    (rare("Rings", "Woe Turn", "Amethyst Ring", 82, "+23% to Chaos Resistance", "+41% to Cold Resistance", "+71 to maximum Life"), None, "bought", 2.5, "For when the left ring has to go"),
]
for text, slot, origin, paid, note in GEAR:
    item = str(uuid.uuid4())
    tell("/api/gear/keeping", itemId=item, text=text, origin=origin, paidDivine=paid, league="", craft="", note=note)
    if slot:
        tell("/api/gear/putting-on", itemId=item, character=CHARACTER, slot=slot)

tell("/api/gear/resistances/sources", character=CHARACTER, penalty=60, fire=20, cold=30, lightning=10, chaos=0)
print(f"{len(GEAR)} items added, {CHARACTER} wears {sum(1 for item in GEAR if item[1])} of them")
