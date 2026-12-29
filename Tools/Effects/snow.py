"""Draws impact.png, a snowball breaking up: fine powder that hangs, grains that arc and a few solid pieces.

Run: python Tools/Effects/snow.py
"""

import functools

import numpy as np
from scipy.ndimage import gaussian_filter, map_coordinates

from sheets import draw, margin, noise, shade, sheet, upright

COLUMNS, FRAMES, CELL = 6, 36, 208
SECONDS, PACE, SPAN, GROUND = 1.35, 1.7, 1.0, 0.16
TILT = np.radians(18)
GRAVITY = 9.8 * 0.55
JETS, PARTS = 17, 90000
POWDER, GRAIN, PIECE = 0, 1, 2
SCALE = CELL / 160


@functools.cache
def thrown():
    random = np.random.default_rng(11)
    turn = np.arange(JETS) * 2 * np.pi / JETS + random.uniform(-0.16, 0.16, JETS)
    rise = np.radians(random.uniform(10, 72, JETS))
    force = random.uniform(0.55, 1.25, JETS)
    share = random.uniform(0.5, 1.4, JETS)
    jet = random.choice(JETS, PARTS, p=share / share.sum())
    stray = random.uniform(size=PARTS) < 0.38
    angle = turn[jet] + random.normal(0, 0.11, PARTS)
    lift = rise[jet] + random.normal(0, 0.12, PARTS)
    speed = force[jet] * random.beta(2.0, 1.3, PARTS)
    angle = np.where(stray, random.uniform(0, 2 * np.pi, PARTS), angle)
    lift = np.where(stray, np.arcsin(random.uniform(0.05, 1, PARTS)), lift)
    speed = np.where(stray, random.beta(1.5, 2.2, PARTS) * 0.8, speed)
    pick = random.uniform(size=PARTS)
    kind = np.where(pick < 0.90, POWDER, np.where(pick < 0.9965, GRAIN, PIECE))
    drag = np.choose(kind, [random.uniform(4.2, 10, PARTS), random.uniform(1.4, 3, PARTS), random.uniform(0.4, 0.9, PARTS)])
    speed = np.choose(kind, [3.9 * speed, 2.7 * speed, 1.7 * (0.35 + speed)])
    fall = np.choose(kind, [GRAVITY * 0.10, GRAVITY * 0.75, GRAVITY])
    weight = np.choose(kind, [1.0, 2.2, 1.0])
    size = np.where(kind == PIECE, random.uniform(0.006, 0.017, PARTS), 0)
    heading = np.stack([np.cos(lift) * np.cos(angle), np.cos(lift) * np.sin(angle), np.sin(lift)], -1)
    origin = random.normal(0, 0.018, (PARTS, 3))
    origin[:, 2] = np.abs(origin[:, 2]) + 0.01
    return kind, drag, speed[:, None] * heading, fall, weight, size, origin, random.uniform(0.45, 1.3, PARTS)


@functools.cache
def waves():
    return [noise(seed, 48, 1.5, 7, 1.5) for seed in (1, 2, 3)], noise(9, 96, 4, 40, 1.5)


def moved(time):
    kind, drag, velocity, fall, _, _, origin, _ = thrown()
    slowed = 1 - np.exp(-drag * time)
    place = origin + velocity * (slowed / drag)[:, None]
    place[:, 2] += fall / drag * (slowed / drag) - fall * time / drag
    swirl = 0.10 * (1 - np.exp(-3 * time)) * np.where(kind == POWDER, 1, 0.1)
    at = ((place * 1.4 + 0.5 + np.array([0, 0, -time * 0.12])) * 48) % 48
    for axis, wave in enumerate(waves()[0]):
        place[:, axis] += swirl * map_coordinates(wave, at.T, order=1, mode="wrap") * 0.55
    resting = np.maximum(place[:, 2], 0.004 + np.abs(place[:, 2]) * 0.3)
    place[:, 2] = np.where(kind == POWDER, resting, place[:, 2])
    return place


def splat(place, weight):
    corner = np.floor(place - 0.5).astype(int)
    share = place - 0.5 - corner
    total = np.zeros(CELL ** 3, np.float32)
    for index in range(8):
        offset = np.array([index & 1, index >> 1 & 1, index >> 2 & 1])
        cell = corner + offset
        inside = ((cell >= 0) & (cell < CELL)).all(-1)
        amount = np.prod(np.where(offset, share, 1 - share), -1) * weight
        total += np.bincount((cell[inside, 0] * CELL + cell[inside, 1]) * CELL + cell[inside, 2], amount[inside], CELL ** 3).astype(np.float32)
    return total.reshape(CELL, CELL, CELL)


def pieces(place, radius):
    solid = np.zeros((CELL, CELL, CELL), np.float32)
    for centre, size in zip(place, radius):
        reach = int(np.ceil(size)) + 1
        low = [int(max(0, np.floor(axis - reach))) for axis in centre]
        high = [int(min(CELL, np.ceil(axis + reach) + 1)) for axis in centre]
        if size < 0.4 or min(end - start for start, end in zip(low, high)) <= 0:
            continue
        box = tuple(slice(start, end) for start, end in zip(low, high))
        spots = np.stack(np.meshgrid(*[np.arange(start, end) for start, end in zip(low, high)], indexing="ij"), -1) + 0.5
        distance = np.sqrt((((spots - centre) * np.array([1, 1.15, 1])) ** 2).sum(-1))
        solid[box] = np.maximum(solid[box], np.clip(size - distance + 0.5, 0, 1))
    return solid


def impact(index):
    kind, _, _, _, weight, size, _, life = thrown()
    time = SECONDS * ((index + 0.7) / FRAMES) ** PACE
    place = moved(time)
    step = SPAN / CELL
    seen = np.stack([
        place[:, 0] / step + CELL / 2, (place[:, 2] * np.cos(TILT) + place[:, 1] * np.sin(TILT) + GROUND) / step,
        (place[:, 1] * np.cos(TILT) - place[:, 2] * np.sin(TILT)) / step + CELL / 2], -1)
    above = place[:, 2] > -0.004
    powder, grain, piece = [above & (kind == wanted) for wanted in (POWDER, GRAIN, PIECE)]
    thinning = np.exp(-(time / life) ** 1.6 * 1.1)
    settling = np.clip(1.4 - time / life * 1.1, 0, 1)
    cloud = gaussian_filter(splat(seen[powder], (weight * thinning)[powder]), (0.9 + 2.6 * min(1, time * 1.6)) * SCALE)
    grains = gaussian_filter(splat(seen[grain], (weight * settling)[grain]), 0.62 * SCALE)
    scroll = np.array([0, -time * 10, 0])[:, None, None, None]
    at = (np.indices((CELL, CELL, CELL)).astype(np.float32) / CELL * 96 * 1.5 + scroll) % 96
    rough = map_coordinates(waves()[1], at.reshape(3, -1), order=1, mode="wrap").reshape(CELL, CELL, CELL)
    density = cloud * 1.9 * np.clip(1 + 0.55 * rough, 0.05, 3) + grains * 3.4
    density = np.minimum(density, 6) + 6 * pieces(seen[piece], size[piece] / step * min(1, (SECONDS - time) * 3))
    cell = shade(density, 0.34 / SCALE, 0.75)
    side = margin(CELL, 6)
    cell[..., 3] *= np.minimum(side[:, None], side[None])
    return upright(cell)


if __name__ == "__main__":
    sheet(draw(impact, range(FRAMES)), COLUMNS, "impact.png")
