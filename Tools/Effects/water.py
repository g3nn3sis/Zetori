"""Draws splash.png, the crown and jet of something landing in water, and burst.png, a water balloon breaking.

Run: python Tools/Effects/water.py splash burst
"""

import functools
import sys
from dataclasses import dataclass

import numpy as np

from sheets import draw, margin, sheet, upright

CELL = 192
GRAVITY = 9.8
SURFACE = 0.62
CHUNK = 2000


@dataclass(frozen=True)
class Shot:
    columns: int
    frames: int
    seconds: float
    span: float
    ground: float
    tilt: float
    pace: float
    drag: float
    lands: bool


SHOTS = {
    "splash": Shot(8, 40, 1.12, 1.62, 0.34, np.radians(24), 1.15, 0.25, True),
    "burst": Shot(6, 24, 0.72, 1.7, 0.80, 0, 1.35, 0.9, False),
}


def ripple(angle, seed, waves, low, high):
    random = np.random.default_rng(seed)
    total = 0
    for _ in range(waves):
        total = total + random.uniform(0.4, 1) * np.sin(random.integers(low, high) * angle + random.uniform(0, 6.28))
    return total / waves


def crown(random, count=10500):
    angle = random.uniform(0, 2 * np.pi, count)
    finger = np.clip(0.5 + 1.15 * ripple(angle, 3, 4, 7, 15), 0, 1) ** 1.5
    lean = ripple(angle, 5, 3, 1, 4)
    rise = random.uniform(0, 1, count)
    up = (1.15 + 2.5 * rise * (0.42 + 0.58 * finger)) * (1 + 0.22 * lean)
    out = (0.95 - 0.34 * rise) * (1 + 0.15 * lean) + random.normal(0, 0.03, count)
    start = random.uniform(0, 0.10, count)
    stray = random.uniform(0, 1, count) < 0.05
    up = np.where(stray, up * random.uniform(1, 1.4, count), up)
    out = np.where(stray, out * random.uniform(0.8, 1.7, count), out)
    size = np.where(stray, random.uniform(0.010, 0.026, count), random.uniform(0.015, 0.029, count)) * (1.15 - 0.35 * rise)
    around = np.stack([np.cos(angle), np.sin(angle), 0 * angle], -1)
    velocity = around * out[:, None] + np.array([0, 0, 1]) * up[:, None]
    return around * 0.17, velocity, start, size


def jet(random, count=1700):
    rise = random.uniform(0, 1, count)
    start = 0.33 + random.uniform(0, 0.13, count)
    angle = random.uniform(0, 2 * np.pi, count)
    radius = (0.012 + 0.085 * (1 - rise) ** 1.5) * np.sqrt(random.uniform(0, 1, count))
    velocity = np.stack([
        0.10 * np.cos(angle) * random.uniform(0, 1, count), 0.10 * np.sin(angle) * random.uniform(0, 1, count), 0.15 + 3.0 * rise], -1)
    origin = np.stack([radius * np.cos(angle), radius * np.sin(angle), 0 * rise], -1)
    size = np.where(rise > 0.95, random.uniform(0.013, 0.019, count), 0.008 + 0.012 * (1 - rise) * random.uniform(0.6, 1.3, count))
    return origin, velocity, start, size


def balloon(random, count=5200, jets=30):
    golden = np.pi * (3 - np.sqrt(5))
    order = np.arange(jets) + 0.5
    height = 1 - 2 * order / jets
    level = np.sqrt(1 - height * height)
    aim = np.stack([level * np.cos(golden * order), level * np.sin(golden * order), height], -1) + random.normal(0, 0.16, (jets, 3))
    aim /= np.linalg.norm(aim, axis=1, keepdims=True)
    force = random.uniform(0.6, 1.35, jets)
    picked = random.integers(0, jets, count)
    along = random.uniform(0, 1, count)
    heading = aim[picked] + random.normal(0, 0.11, (count, 3)) * (1.2 - 0.6 * along[:, None])
    sheeted = random.uniform(0, 1, count) < 0.30
    heading = np.where(sheeted[:, None], random.normal(size=(count, 3)), heading)
    heading /= np.linalg.norm(heading, axis=1, keepdims=True)
    speed = np.where(sheeted, 0.5 + 1.6 * along ** 1.5, force[picked] * (0.45 + 2.7 * along))
    velocity = heading * speed[:, None]
    velocity[:, 2] += 0.35
    start = random.uniform(0, 0.018, count)
    size = np.where(sheeted, random.uniform(0.008, 0.019, count), random.uniform(0.010, 0.024, count) * (1.3 - 0.7 * along))
    return heading * 0.075, velocity, start, size


@functools.cache
def thrown(name):
    if name == "burst":
        return balloon(np.random.default_rng(4))
    random = np.random.default_rng(7)
    return [np.concatenate(parts) for parts in zip(crown(random), jet(random))]


def gathered(place, age, start):
    angle = np.arctan2(place[:, 1], place[:, 0])
    radius = np.hypot(place[:, 0], place[:, 1])
    angle = angle + 0.035 * np.sin(12 * angle + ripple(angle, 3, 2, 7, 15) * 2) * np.clip(age * 2, 0, 1) * (start < 0.2)
    return np.stack([radius * np.cos(angle), radius * np.sin(angle), place[:, 2]], -1)


def splat(place, spread, reach):
    offsets = np.stack(np.meshgrid(*[np.arange(-reach, reach + 1)] * 3, indexing="ij"), -1).reshape(-1, 3)
    field = np.zeros(CELL ** 3, np.float32)
    for first in range(0, len(place), CHUNK):
        some, wide = place[first:first + CHUNK], spread[first:first + CHUNK, None]
        cells = np.floor(some).astype(int)[:, None] + offsets[None]
        amount = np.exp(-((cells - some[:, None]) ** 2).sum(-1) / (2 * wide ** 2)).astype(np.float32)
        inside = ((cells >= 0) & (cells < CELL)).all(-1)
        kept = cells[inside]
        field += np.bincount((kept[:, 0] * CELL + kept[:, 1]) * CELL + kept[:, 2], amount[inside], CELL ** 3).astype(np.float32)
    return field.reshape(CELL, CELL, CELL)


def surface(field, step, strength):
    solid = field > SURFACE
    columns, rows = np.indices((CELL, CELL))
    normal = -np.stack(np.gradient(field), -1)[columns, rows, solid.argmax(2)]
    normal /= np.linalg.norm(normal, axis=-1, keepdims=True) + 1e-6
    side = margin(CELL, 4)
    alpha = np.clip((field.max(2) - SURFACE * 0.55) / (SURFACE * 0.7), 0, 1) * strength * side[None] * side[:, None]
    thickness = np.where(solid.any(2), np.clip(solid.sum(2) * step * 5, 0, 1), 0)
    cell = np.stack([normal[..., 0] * 0.5 + 0.5, normal[..., 1] * 0.5 + 0.5, thickness, alpha], -1)
    cell[alpha <= 0] = [0.5, 0.5, 0, 0]
    return upright(cell)


def frame(name, index):
    shot = SHOTS[name]
    origin, velocity, start, size = thrown(name)
    time = shot.seconds * ((index + 0.6) / shot.frames) ** shot.pace
    age = time - start
    alive = age > 0
    travelled = (1 - np.exp(-shot.drag * np.maximum(age, 0))) / shot.drag
    place = origin + velocity * travelled[:, None]
    place[:, 2] -= GRAVITY / 2 * age * age
    if shot.lands:
        alive &= place[:, 2] > 0
        place = gathered(place, age, start)
    step = shot.span / CELL
    seen = np.stack([
        place[:, 0] / step + CELL / 2, (place[:, 2] * np.cos(shot.tilt) + place[:, 1] * np.sin(shot.tilt) + shot.ground) / step,
        (place[:, 1] * np.cos(shot.tilt) - place[:, 2] * np.sin(shot.tilt)) / step + CELL / 2], -1)
    spread = size * (1 - 0.28 * np.minimum(age, 1)) / step * 0.95 + 0.42 * CELL / 128
    end = 0.78 * shot.seconds
    strength = 1 if time < end else max(0, 1 - (time - end) / (shot.seconds - end))
    return surface(splat(seen[alive], spread[alive], int(np.ceil(0.03 / step * 2.2)) + 1), step, strength)


def main():
    for name in sys.argv[1:]:
        if name not in SHOTS:
            sys.exit(f"Unknown picture {name}. Use splash or burst.")
        shot = SHOTS[name]
        sheet(draw(functools.partial(frame, name), range(shot.frames)), shot.columns, f"{name}.png")


if __name__ == "__main__":
    main()
