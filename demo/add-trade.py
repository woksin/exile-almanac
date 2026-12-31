#!/usr/bin/env python3
"""Adds an invented vault count, sales and a craft to a running almanac, at today's real prices.

    python3 demo/add-trade.py [address]     (default http://localhost:5210)

Everything is recorded as of now, because the almanac does not let anyone write its past. Come back after some
hours to see Hindsight and Worth compare it with later prices.
"""
import json
import sys
import urllib.error
import urllib.request
import uuid

ADDRESS = (sys.argv[1] if len(sys.argv) > 1 else "http://localhost:5210").rstrip("/")


def ask(path):
    with urllib.request.urlopen(f"{ADDRESS}{path}") as answer:
        return json.load(answer)["data"]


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


league = ask("/api/market/leagues/current-price-source?waitForFirstResult=true")["league"]
prices = {line["name"]: line for line in ask(f"/api/market/prices/listing/prices-in-league?league={urllib.request.quote(league)}&waitForFirstResult=true")}

VAULT = {"Divine Orb": 31, "Exalted Orb": 412, "Chaos Orb": 96, "Orb of Annulment": 7, "Perfect Exalted Orb": 3, "Omen of Whittling": 2,
         "Fracturing Orb": 1, "Greater Exalted Orb": 14, "Perfect Jeweller's Orb": 2, "Omen of Sinistral Erasure": 1}
tell("/api/vault/worth/counting", league=league, items=[{"itemId": prices[name]["id"], "count": count} for name, count in VAULT.items() if name in prices])


def stack(name, count):
    return f"Item Class: Stackable Currency\nRarity: Currency\n{name}\n--------\nStack Size: {count}/20"


def rare(kind, name, base, level, *lines):
    return f"Item Class: {kind}\nRarity: Rare\n{name}\n{base}\n--------\nItem Level: {level}\n--------\n" + "\n".join(lines)


SALES = [
    (rare("Rings", "Doom Whorl", "Sapphire Ring", 81, "+87 to maximum Life", "+38% to Fire Resistance", "24% increased Cast Speed"), 6, 5),
    (stack("Omen of Whittling", 2), None, 1.0),
    (stack("Orb of Annulment", 5), None, 0.97),
    (rare("Amulets", "Raven Locket", "Solar Amulet", 82, "+2 to Level of all Spell Skills", "+51 to Spirit"), 24, None),
    (rare("Gloves", "Grim Clutch", "Vile Gloves", 79, "+61 to maximum Energy Shield", "+31% to Cold Resistance"), 1.5, None),
]
for text, asking, got in SALES:
    sale, name, size = str(uuid.uuid4()), text.split("\n")[2], text.rsplit("Stack Size: ", 1)[-1].split("/")[0]
    worth = prices[name]["divine"] * int(size) if name in prices else 0
    asking = round(asking or worth * 1.05, 2)
    tell("/api/vault/sales/offering", saleId=sale, league=league, itemText=text, askingDivine=asking)
    if got:
        tell("/api/vault/sales/selling", saleId=sale, divine=round(got * worth if worth else got, 2))

craft = str(uuid.uuid4())
tell("/api/workbench/crafts/starting", craftId=craft, league=league, goal="Wand with +5 spell skills and cast speed",
     itemText=rare("Wands", "Gale Barb", "Attuned Wand", 82, "+4 to Level of all Spell Skills"), baseDivine=3.5)
for name, count, note in [("Perfect Exalted Orb", 2, "Hoping for cast speed"), ("Omen of Whittling", 1, "Keep the two good ones"), ("Perfect Chaos Orb", 4, "Lowest line out")]:
    if name in prices:
        tell("/api/workbench/crafts/spending", craftId=craft, itemId=prices[name]["id"], count=count, note=note)

print(f"Added a vault count, {len(SALES)} sales and a craft to {league}.")
