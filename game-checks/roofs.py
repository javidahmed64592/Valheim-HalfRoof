"""Every roof in the hammer, whether it keeps the rain off, and how the small ones snap to the game's.

devharness --profile Dev check game-checks/roofs.py --use bin/Release/HalfRoof.dll
"""

import math
import time

MODS = ["HalfRoof", "Jotunn"]

# Flat, open ground in the test world.
SITE = (-283, 283)
SLOPES = (
    "wood_roof",
    "wood_roof_45",
    "wood_roof_67",
    "darkwood_roof",
    "darkwood_roof_45",
    "darkwood_roof_67",
    "grausten_roof_45",
    "grausten_roof_45_arch",
)
RIDGES = tuple(f"{wood}_roof_top{angle}" for wood in ("wood", "darkwood") for angle in ("", "_45", "_67"))
CORNERS = (
    *(
        f"{wood}_roof_{corner}{angle}"
        for wood in ("wood", "darkwood")
        for corner in ("icorner", "ocorner")
        for angle in ("", "_45", "_67")
    ),
    *(f"grausten_roof_45{arch}_{corner}" for arch in ("", "_arch") for corner in ("corner", "corner2")),
)
ROOFS = (
    *(f"{size}_{slope}" for slope in SLOPES for size in ("half_width", "half_height", "quarter")),
    *(f"half_{ridge}" for ridge in RIDGES),
    *(f"quarter_{corner}" for corner in CORNERS),
)

# The snap points of the game's roofs, as x, y and z from their root.
ROOF_45 = ((1, 1, -1), (1, -1, 1), (-1, 1, -1), (-1, -1, 1))
ROOF_67 = ((1, 3, -1), (1, -1, 1), (-1, 3, -1), (-1, -1, 1))
# Small roof, the roof it's held against, its snap points, how much smaller it is, and where on the large roof to aim.
SNAPS = (
    ("half_width_wood_roof_45", "wood_roof_45", ROOF_45, (0.5, 1, 1), (0.55, 0, 0)),
    ("half_height_wood_roof_45", "wood_roof_45", ROOF_45, (1, 0.5, 0.5), (0, -0.55, 0.55)),
    ("quarter_wood_roof_45", "wood_roof_45", ROOF_45, (0.5, 0.5, 0.5), (0.55, -0.55, 0.55)),
    ("quarter_darkwood_roof_67", "darkwood_roof_67", ROOF_67, (0.5, 0.5, 0.5), (0.55, -0.4, 0.7)),
    ("quarter_grausten_roof_45", "piece_grausten_roof_45", ROOF_45, (0.5, 0.5, 0.5), (0.55, -0.55, 0.55)),
)


def before_each(game):
    """Start at noon on open ground, unnoticed, without the roofs of an earlier check."""
    game.console("tod 0.5")
    game.console("env Clear")
    game.cheat("god", True)
    game.cheat("ghost", True)
    if not game.state()["takesInput"]:
        game.press("Escape")
    game.wait_until(lambda: game.state()["takesInput"], "the windows to close")
    if math.dist(game.state()["position"][::2], SITE) > 50:
        game.console(f"goto {SITE[0]} {SITE[1]}")
        game.wait_until(lambda: arrived(game), "the character to arrive", timeout=60)
        # The ground takes a moment to load around it.
        time.sleep(5)
    for left in game.find(radius=60):
        if "_roof" in left["prefab"]:
            game.remove(left)
    game.move([SITE[0], 600, SITE[1]])
    game.console("nocost on")


def arrived(game):
    """Whether the character is standing still at the site, after the teleport."""
    before = game.state()["position"]
    time.sleep(0.5)
    after = game.state()["position"]
    return math.dist(after[::2], SITE) < 5 and math.dist(before, after) < 0.01 and after[1] > 31


def hold_hammer(game):
    """Put a hammer in the character's hand."""
    if not game.state()["piece"]:
        game.give("Hammer", equip=True)
    game.wait_until(lambda: game.state()["piece"], "the hammer to be in hand")


def check_hammer_has_every_roof(game):
    """Each of the roofs can be picked in the hammer, and the mod had nothing to complain about."""
    hold_hammer(game)
    for roof in ROOFS:
        game.select(roof)
        game.expect(game.state()["piece"] == roof, f"{roof} to be picked")
    complaints = [entry for entry in game.log("Warning", "Error") if "Half" in str(entry)]
    game.expect(not complaints, f"no warnings or errors about the mod: {complaints}")


def is_wet(game):
    """Whether the rain has reached the character."""
    return any("Wet" in effect for effect in game.state()["effects"])


def check_roofs_keep_the_rain_off(game):
    """Under every roof the character stays dry, and in the open it gets wet."""
    x, y, z = game.state()["position"]
    game.console("env Rain")
    game.wait_until(lambda: is_wet(game), "the character to get wet in the open", timeout=20)
    # A roof in the air stays up for half a minute.
    built = game.spawn(ROOFS[0], position=[x, y + 3, z])
    # The game looks once a second whether there's a roof.
    time.sleep(1.5)
    game.console("clearstatus")
    for roof in ROOFS:
        # The next one is there before the last one goes.
        game.move([x, y, z], ground=False)
        following = game.spawn(roof, position=[x, y + 3, z])
        game.remove(built)
        built = following
        time.sleep(1.2)
        game.expect(not is_wet(game), f"the character to stay dry under {roof}, at {game.state()['position']}")
    game.remove(built)
    game.wait_until(lambda: is_wet(game), "the character to get wet again in the open")
    game.console("env Clear")


def snap_points(root, points, turn, scale=(1, 1, 1)):
    """Where a roof's snap points are when it stands somewhere, turned by some degrees."""
    cos, sin = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    for point in points:
        x, y, z = (value * factor for value, factor in zip(point, scale, strict=True))
        yield [root[0] + x * cos + z * sin, root[1] + y, root[2] - x * sin + z * cos]


def face_east(game, place):
    """Put the character somewhere, facing along the X axis, as things are spawned facing the character."""
    game.move(place, ground=False)
    game.look_at([place[0] + 1000, place[1], place[2]])
    # The body only turns when it walks, and it can't do that while it falls.
    time.sleep(0.3)
    game.press("W", 0.3)
    game.wait_until(lambda: game.state()["forward"][0] > 0.999, "the character to turn")
    game.move(place, ground=False)


def check_small_roofs_snap(game):
    """A small roof held against one of the game's is built with a corner exactly on one of the other's."""
    hold_hammer(game)
    x, y, z = game.state()["position"]
    # A platform above the grass and stones, which stays up long enough.
    y += 6
    for east in range(-1, 3):
        for north in range(-1, 2):
            game.spawn("wood_floor", position=[x + 2 * east, y, z + 2 * north])
    for small, large, points, scale, aim in SNAPS:
        large_points = ROOF_67 if large.endswith("67") else ROOF_45
        place = [x + 3, y + 1.2, z]
        face_east(game, [x, y + 0.2, z])
        forward = game.state()["forward"]
        turn = math.degrees(math.atan2(-forward[0], -forward[2]))
        target = game.spawn(large, position=place)
        # Copying the large roof turns the hammer the same way.
        game.look_at(place)
        time.sleep(0.4)
        with game.controls.held("Shift"):
            game.controls.click("middle")
        game.wait_until(lambda name=large: game.state()["piece"] == name, f"{large} to be copied")
        game.select(small)
        # The roof slopes down towards the character, so its Z axis is the world's -X, and its X axis the world's Z.
        game.look_at([place[0] - aim[2], place[1] + aim[1], place[2] + aim[0]])
        time.sleep(0.4)
        game.controls.click("left")
        game.wait_until(lambda name=small: game.find(name), f"{small} to be built")
        built = game.find(small)[0]
        off = min(
            math.dist(theirs, own)
            for theirs in snap_points(place, large_points, turn)
            for own in snap_points(built["position"], points, -90, scale)
        )
        game.expect(off < 0.03, f"{small} to snap to {large}; the nearest corners are {off:.3f} m apart")
        game.remove(built)
        game.remove(target)
        time.sleep(0.5)
