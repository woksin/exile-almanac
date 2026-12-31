#!/usr/bin/env python3
"""Writes an invented Client.txt with two characters and about three weeks of play, ending now.

Usage: python3 demo/make-log.py > Client.txt

Every name, time and seed is made up. Only the line shapes and area codes follow the game.
"""
import datetime as dt
import json
import pathlib
import random
import re

rng = random.Random(2)
areas = json.loads((pathlib.Path(__file__).parent.parent / "ExileAlmanac/Journal/Areas/areas.json").read_text())


def order(code):
    return [int(part) for part in re.findall(r"\d+", code)]


campaign = sorted((a for a in areas if a["kind"] == "Campaign" and re.fullmatch(r"G[1-6](_\d+)+[ab]?", a["code"])),
                  key=lambda a: order(a["code"]))
towns = {a["act"]: a["code"] for a in areas if re.fullmatch(r"G\d_town", a["code"], re.I)}
maps = [a for a in areas if a["kind"] == "Map" and a["code"] in {
    "MapRiverside", "MapSavanna", "MapBurialBog", "MapCreek", "MapBloodwood", "MapSteppe", "MapHeadland",
    "MapVaalCity", "MapMire", "MapWoodland", "MapCrypt", "MapForge", "MapSteamingSprings", "MapRustbowl"}]
rewards = {6: "2 Passive Skill Points", 13: "2 Weapon Set Passive Skill Points", 21: "2 Passive Skill Points",
           33: "2 Weapon Set Passive Skill Points", 45: "2 Passive Skill Points", 58: "2 Weapon Set Passive Skill Points"}
HIDEOUT = "HideoutSummit"
now = dt.datetime.now().replace(microsecond=0)
lines = []


class Clock:
    def __init__(self, at):
        self.at = at

    def pass_(self, low, high):
        self.at += dt.timedelta(seconds=rng.randint(low, high))


def write(clock, text, kind="INFO"):
    lines.append(f"{clock.at:%Y/%m/%d %H:%M:%S} {int(clock.at.timestamp()) % 10**9} 3ef23181 [{kind} Client 4242] {text}")


def enter(clock, code, level, seed=1):
    write(clock, f'Generating level {level} area "{code}" with seed {seed}', "DEBUG")


class Exile:
    def __init__(self, name, base, ascended, pace, danger):
        self.name, self.base, self.ascended, self.pace, self.danger = name, base, ascended, pace, danger
        self.level, self.step = 1, 0

    @property
    def cls(self):
        return self.ascended if self.level >= 24 else self.base

    def level_up(self, clock):
        self.level += 1
        write(clock, f": {self.name} ({self.cls}) is now level {self.level}")

    def play_campaign(self, clock, until):
        while self.step < len(campaign) and clock.at < until:
            area = campaign[self.step]
            seed = rng.randint(10**6, 4 * 10**9)
            enter(clock, area["code"], area["level"], seed)
            clock.pass_(int(170 * self.pace), int(560 * self.pace))
            goal = min(65, area["level"] + 1)
            while self.level < goal:
                self.level_up(clock)
                clock.pass_(10, 70)
            if rng.random() < self.danger:
                write(clock, f": {self.name} has been slain.")
                clock.pass_(5, 15)
                enter(clock, area["code"], area["level"], seed)
                clock.pass_(60, 200)
            if self.step in rewards:
                write(clock, f": You have received {rewards[self.step]}.")
            if rng.random() < 0.3 and area["act"] in towns:
                enter(clock, towns[area["act"]], area["level"])
                clock.pass_(40, 260)
            self.step += 1

    def play_maps(self, clock, until):
        while clock.at < until:
            enter(clock, HIDEOUT, 65)
            clock.pass_(35, 240)
            area, level, seed = rng.choice(maps), rng.randint(67, 80), rng.randint(10**6, 4 * 10**9)
            enter(clock, area["code"], level, seed)
            clock.pass_(110, 300)
            if rng.random() < 0.35:
                enter(clock, HIDEOUT, 65)
                clock.pass_(20, 70)
                enter(clock, area["code"], level, seed)
            clock.pass_(60, 260)
            if rng.random() < self.danger:
                write(clock, f": {self.name} has been slain.")
                clock.pass_(5, 10)
            elif self.level < 93 and rng.random() < max(0.06, (96 - self.level) / 45):
                self.level_up(clock)
        enter(clock, HIDEOUT, 65)
        clock.pass_(30, 90)


def evening(exile, days_ago, hour, length):
    """One sitting. Skipped when it would end after now."""
    start = (now - dt.timedelta(days=days_ago)).replace(hour=hour, minute=rng.randint(0, 50), second=rng.randint(0, 59))
    end = start + dt.timedelta(hours=length)
    if end > now - dt.timedelta(minutes=30):
        return
    clock = Clock(start)
    lines.append(f"{clock.at:%Y/%m/%d %H:%M:%S} ***** LOG FILE OPENING *****")
    clock.pass_(40, 90)
    exile.play_campaign(clock, end)
    if exile.step >= len(campaign):
        exile.play_maps(clock, end)


brann = Exile("BrannAshveil", "Warrior", "Titan", 1.0, 0.07)
isolde = Exile("IsoldeFrostwake", "Sorceress", "Stormweaver", 0.72, 0.11)

for day in range(22, -1, -1):
    who = brann if day > 11 or day % 4 == 0 else isolde
    if day % 7 == 3:
        continue
    weekend = (now - dt.timedelta(days=day)).weekday() >= 5
    if weekend:
        evening(who, day, 11, rng.uniform(2, 3.5))
    evening(who, day, 19, rng.uniform(1.6, 4.2))

# The sitting that is still going on.
clock = Clock(now - dt.timedelta(minutes=48))
lines.append(f"{clock.at:%Y/%m/%d %H:%M:%S} ***** LOG FILE OPENING *****")
isolde.play_campaign(clock, now - dt.timedelta(minutes=6))
if isolde.step >= len(campaign):
    isolde.play_maps(clock, now - dt.timedelta(minutes=6))

# Invented tries at two bosses, in short morning sittings. They use their own dice, so the play above stays as it was.
boss_rng = random.Random(7)


def boss_try(clock, code, level, stays):
    """One arena. Each stay is its length in seconds and whether it ended in a death."""
    seed = boss_rng.randint(10**6, 4 * 10**9)
    for length, died in stays:
        enter(clock, HIDEOUT, 65)
        clock.at += dt.timedelta(seconds=boss_rng.randint(40, 150))
        enter(clock, code, level, seed)
        clock.at += dt.timedelta(seconds=length)
        if died:
            write(clock, f": {isolde.name} has been slain.")
            clock.at += dt.timedelta(seconds=6)


MONOLITH, FALLEN_STAR = "MapUberBoss_Monolith", "MapUberBoss_FallenStar"
for days_ago, tries in {
        6: [(MONOLITH, [(48, True)]), (MONOLITH, [(95, True), (71, True)])],
        5: [(MONOLITH, [(130, True)]), (MONOLITH, [(156, True), (88, True)])],
        3: [(MONOLITH, [(204, True)]), (FALLEN_STAR, [(64, True)]), (MONOLITH, [(388, False)])],
        2: [(MONOLITH, [(241, True)]), (FALLEN_STAR, [(112, True), (90, True)])],
        1: [(MONOLITH, [(327, False)])]}.items():
    clock = Clock((now - dt.timedelta(days=days_ago)).replace(hour=8, minute=10, second=0))
    lines.append(f"{clock.at:%Y/%m/%d %H:%M:%S} ***** LOG FILE OPENING *****")
    clock.at += dt.timedelta(seconds=60)
    for code, stays in tries:
        boss_try(clock, code, 80, stays)
    enter(clock, HIDEOUT, 65)
lines.sort(key=lambda line: line[:19])

limit = f"{now:%Y/%m/%d %H:%M:%S}"
print("\n".join(line for line in lines if line[:19] <= limit))
