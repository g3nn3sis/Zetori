"""Paints the skies of deep space: python space.py source_folder Resources/Skies

Gas and dust are noise on a sphere, so they have no seam and no pinched poles. source_folder holds the
untouched noon.png and sunset.png, which give the land on the horizon and the dusk behind the planet.
"""

import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parent))
from prepare import finish, to_linear
from rework import clear_top, glow, hide_sun, load, luminance, recolour, shade

NOON_SUN = 0.537
HIGHEST = 0.97
RADIUS = np.tan(np.radians(15))


def directions(shape):
    rows, columns = shape[:2]
    latitude = (0.5 - (np.arange(rows, dtype=np.float32) + 0.5) / rows)[:, None] * np.pi
    turn = ((np.arange(columns, dtype=np.float32) + 0.5) / columns - 0.5)[None, :] * 2 * np.pi
    flat = np.cos(latitude)
    return np.stack([np.sin(turn) * flat, np.broadcast_to(np.sin(latitude), (rows, columns)), np.cos(turn) * flat], axis=2).astype(np.float32)


def noise(points, seed):
    lattice = np.random.default_rng(seed).random((64, 64, 64), dtype=np.float32)
    base = np.floor(points).astype(np.int32)
    part = points - base
    part = part * part * (3 - 2 * part)
    total = np.zeros(points.shape[:2], dtype=np.float32)
    for corner in range(8):
        step = np.array([corner & 1, corner >> 1 & 1, corner >> 2 & 1])
        weight = np.where(step, part, 1 - part).prod(axis=2)
        cell = (base + step) & 63
        total += lattice[cell[:, :, 0], cell[:, :, 1], cell[:, :, 2]] * weight
    return total


def cloudy(points, scale, octaves, seed):
    total, weight, size = 0, 0, 1.0
    for octave in range(octaves):
        total = total + noise(points * scale + 17.3 * (octave + 1), seed + octave) * size
        weight += size
        size *= 0.52
        scale *= 2.03
    return total / weight


def ridged(points, scale, octaves, seed):
    total, weight, size = 0, 0, 1.0
    for octave in range(octaves):
        total = total + (1 - np.abs(noise(points * scale + 9.1 * (octave + 1), seed + octave) * 2 - 1)) ** 2 * size
        weight += size
        size *= 0.5
        scale *= 2.1
    return total / weight


def swirled(points, amount, scale, seed):
    drift = np.stack([cloudy(points, scale, 3, seed + axis * 10) for axis in range(3)], axis=2)
    return points + (drift - 0.5) * amount


def ramp(values, stops):
    places = [stop[0] for stop in stops]
    return np.stack([np.interp(values, places, [stop[1][channel] for stop in stops]) for channel in range(3)], axis=2).astype(np.float32)


def between(values, low, high):
    share = np.clip((values - low) / (high - low), 0, 1)
    return share * share * (3 - 2 * share)


def brushed(pixels, size):
    image = Image.fromarray((np.clip(pixels, 0, 1) * 255).astype(np.uint8))
    return np.asarray(image.filter(ImageFilter.MedianFilter(size)), dtype=np.float32) / 255


def add_stars(pixels, count, seed, visible, crowd=None):
    """Scatters stars evenly over the sphere, or more thickly where crowd is high."""
    rows, columns = pixels.shape[:2]
    chance = np.random.default_rng(seed)
    height = chance.uniform(-HIGHEST, HIGHEST, count)
    y = ((0.5 - np.arcsin(height) / np.pi) * rows).astype(int).clip(4, rows - 5)
    x = chance.integers(0, columns, count)
    power = chance.pareto(2.1, count) * 0.16 + 0.08
    if crowd is not None:
        kept = chance.random(count) < crowd[y, x]
        y, x, power = y[kept], x[kept], power[kept]
    tints = np.array([[1, 1, 1], [0.75, 0.86, 1], [1, 0.9, 0.74], [1, 0.78, 0.84]], dtype=np.float32)[chance.integers(0, 4, len(y))]
    light = np.zeros_like(pixels)
    for row, column, bright, tint in zip(y, x, np.minimum(power, 2.2), tints):
        size = 0.75 + min(bright, 1.6) * 0.8
        reach = int(np.ceil(size * 3))
        wide = 1 / max(0.12, np.cos((0.5 - row / rows) * np.pi))
        across = int(np.ceil(reach * wide))
        down, side = np.arange(-reach, reach + 1), np.arange(-across, across + 1)
        spot = np.exp(-(down[:, None] ** 2 + (side[None, :] / wide) ** 2) / (size * size))
        lines = down + row
        inside = (lines >= 0) & (lines < rows)
        light[lines[inside][:, None], (side + column)[None, :] % columns] += (spot[inside] * min(bright, 1.1))[:, :, None] * tint
    return pixels + light * visible


def land(noon, stops):
    """Keeps the painted hills of the noon sky and returns them with a mask that ends at the skyline."""
    rows = np.arange(noon.shape[0], dtype=np.float32)[:, None] / noon.shape[0]
    painted = shade(noon, stops)
    return painted, between(rows, 0.497, 0.503)[:, :, None]


def galaxy(noon, sunset):
    points = directions(noon.shape)
    bent = swirled(points, 0.35, 2.2, 40)
    axis = np.array([0.52, 0.42, -0.74], dtype=np.float32)
    axis /= np.linalg.norm(axis)
    away = bent @ axis
    along = points @ np.cross(axis, [0.0, 1.0, 0.0]).astype(np.float32)
    band = np.exp(-(away / 0.24) ** 2)
    core = np.exp(-(away / 0.1) ** 2) * (0.55 + 0.45 * between(along, -0.6, 0.9))
    dust = between(ridged(bent, 3.1, 6, 60), 0.5, 0.78) * np.exp(-((away + 0.015) / 0.13) ** 2)
    gas = cloudy(bent, 4.2, 6, 80)
    glowing = band * between(gas, 0.28, 0.72) * 0.75 + core * 0.55
    glowing = np.clip(glowing * (1 - dust * 0.82), 0, 1)
    height = points[:, :, 1]
    sky = ramp(np.clip(height, 0, 1), [(0, (0.05, 0.16, 0.25)), (0.12, (0.03, 0.1, 0.2)), (0.45, (0.02, 0.045, 0.13)), (1, (0.012, 0.022, 0.08))])
    tinted = ramp(glowing, [(0, (0, 0, 0)), (0.2, (0.06, 0.07, 0.2)), (0.45, (0.25, 0.2, 0.44)), (0.7, (0.62, 0.45, 0.62)), (1, (1.0, 0.86, 0.76))])
    clumps = between(cloudy(bent, 6.5, 4, 120), 0.6, 0.76) * band
    pixels = brushed(sky + tinted + clumps[:, :, None] * np.array([0.42, 0.08, 0.26], dtype=np.float32) * 0.7, 5)
    open_sky = between(height, 0.0, 0.16)[:, :, None]
    pixels = add_stars(pixels, 9000, 7, open_sky)
    pixels = add_stars(pixels, 26000, 8, open_sky * 0.8, np.clip(glowing * 0.9, 0, 1))
    hills, mask = land(noon, [(0.2, (0.008, 0.025, 0.045)), (0.32, (0.015, 0.05, 0.075)), (0.5, (0.035, 0.11, 0.15)), (1, (0.05, 0.16, 0.22))])
    return pixels * (1 - mask) + hills * mask


def nebula(noon, sunset):
    points = directions(noon.shape)
    bent = swirled(swirled(points, 0.9, 1.4, 200), 0.28, 4.5, 240)
    body = cloudy(bent, 2.1, 7, 260)
    veins = ridged(bent, 2.6, 6, 280)
    hue = cloudy(points, 1.3, 3, 300)
    dark = between(cloudy(bent, 3.4, 6, 320), 0.52, 0.72)
    thick = between(body, 0.36, 0.7)
    rose = ramp(thick, [(0, (0.07, 0.03, 0.16)), (0.3, (0.25, 0.07, 0.35)), (0.6, (0.62, 0.14, 0.46)), (0.85, (0.98, 0.46, 0.52)), (1, (1.0, 0.82, 0.68))])
    teal = ramp(thick, [(0, (0.04, 0.05, 0.18)), (0.3, (0.07, 0.17, 0.4)), (0.6, (0.08, 0.38, 0.56)), (0.85, (0.32, 0.76, 0.8)), (1, (0.82, 0.98, 0.92))])
    share = between(hue, 0.42, 0.6)[:, :, None]
    pixels = rose * (1 - share) + teal * share
    pixels = pixels * (1 - dark[:, :, None] * 0.5) + between(veins, 0.62, 0.9)[:, :, None] * thick[:, :, None] * np.array([0.34, 0.2, 0.3], dtype=np.float32)
    pixels = brushed(pixels, 7)
    pixels = add_stars(pixels, 11000, 21, 1 - thick[:, :, None] * 0.55)
    return pixels


def giant(noon, sunset):
    dusk = recolour(np.roll(hide_sun(sunset, NOON_SUN, 2.8, 7), int(sunset.shape[1] * 0.1), axis=1), [
        ((0.99, 0.95, 0.56), (1.0, 0.9, 0.76)), ((1.0, 0.83, 0.26), (1.0, 0.76, 0.6)), ((0.97, 0.58, 0.25), (0.97, 0.58, 0.52)),
        ((0.87, 0.48, 0.27), (0.88, 0.47, 0.5)), ((0.75, 0.43, 0.3), (0.74, 0.39, 0.49)), ((0.63, 0.39, 0.26), (0.58, 0.32, 0.45)),
        ((0.54, 0.35, 0.27), (0.45, 0.26, 0.41)), ((0.45, 0.31, 0.27), (0.35, 0.21, 0.37)), ((0.33, 0.25, 0.26), (0.21, 0.14, 0.28)),
        ((0.28, 0.22, 0.24), (0.15, 0.1, 0.22)), ((0.45, 0.35, 0.42), (0.36, 0.25, 0.44)), ((0.54, 0.44, 0.43), (0.43, 0.31, 0.49)),
        ((0.41, 0.44, 0.47), (0.31, 0.27, 0.46)), ((0.29, 0.42, 0.48), (0.2, 0.2, 0.4)), ((0.11, 0.33, 0.45), (0.09, 0.09, 0.25))])
    dusk = clear_top(dusk, (0.07, 0.06, 0.19), 0.05, 0.4)
    points = directions(dusk.shape)
    height = points[:, :, 1]
    dusk = add_stars(dusk, 6000, 31, (between(height, 0.25, 0.7) * (1 - between(luminance(dusk)[:, :, 0], 0.16, 0.34)))[:, :, None])

    turn, rise = (0.538 - 0.5) * 2 * np.pi, np.radians(38)
    centre = np.array([np.sin(turn) * np.cos(rise), np.sin(rise), np.cos(turn) * np.cos(rise)])
    right = np.array([np.cos(turn), 0, -np.sin(turn)])
    up = np.cross(centre, right)
    facing = points @ centre.astype(np.float32)
    ahead = np.maximum(facing, 0.2)
    lean = np.radians(-19)
    flat_x, flat_y = points @ right.astype(np.float32) / ahead, points @ up.astype(np.float32) / ahead
    x = (flat_x * np.cos(lean) + flat_y * np.sin(lean)) / RADIUS
    y = (-flat_x * np.sin(lean) + flat_y * np.cos(lean)) / RADIUS
    front = facing > 0.25

    reach = np.sqrt(x * x + y * y)
    depth = np.sqrt(np.clip(1 - reach * reach, 0, 1))
    disc = np.clip((1 - reach) * RADIUS * dusk.shape[0] / np.pi, 0, 1) * front
    tilt = np.sin(np.radians(17))
    belt = y * np.cos(np.radians(17)) - depth * tilt
    ball = np.stack([x, y, depth], axis=2).astype(np.float32)
    wobble = (cloudy(ball * np.array([1, 3, 1], dtype=np.float32) + 5, 2.4, 5, 400) - 0.5) * 0.16
    stripes = 0.5 + 0.5 * np.sin((belt + wobble) * 19) * 0.7 + (cloudy(np.stack([belt * 7, belt * 0, belt * 0], axis=2) + 11, 1.6, 3, 430) - 0.5) * 0.9
    surface = ramp(np.clip(stripes, 0, 1), [(0, (0.55, 0.3, 0.42)), (0.35, (0.8, 0.48, 0.46)), (0.65, (0.96, 0.72, 0.58)), (1, (1.0, 0.9, 0.78))])
    sunward = np.array([0.7, -0.38, 0.6])
    lit = between(ball @ (sunward / np.linalg.norm(sunward)).astype(np.float32), -0.12, 0.75)

    ring_x, ring_y = x, y / tilt
    distance = np.sqrt(ring_x * ring_x + ring_y * ring_y)
    grain = noise(np.stack([distance * 38, distance * 0 + 3, distance * 0 + 3], axis=2).astype(np.float32), 460)
    coarse = noise(np.stack([distance * 9, distance * 0 + 5, distance * 0 + 5], axis=2).astype(np.float32), 470)
    ring = between(distance, 1.32, 1.38) * (1 - between(distance, 2.28, 2.36)) * np.clip(0.3 + grain * 0.5 + coarse * 0.5, 0, 1)
    ring *= 1 - between(distance, 1.86, 1.88) * (1 - between(distance, 1.95, 1.97)) * 0.9
    ring = (ring * front * 0.94)[:, :, None]
    ring_colour = ramp(coarse, [(0, (0.6, 0.42, 0.5)), (0.5, (0.93, 0.74, 0.64)), (1, (1.0, 0.92, 0.82))])
    shadow = np.clip((1.02 - np.sqrt((ring_x * 0.35 + ring_y * 0.94) ** 2)) * 6, 0, 1) * (ring_y * 0.35 - ring_x * 0.94 > 0) * 0.8
    ring_colour = ring_colour * (1 - shadow[:, :, None]) + np.array([0.12, 0.09, 0.24], dtype=np.float32) * shadow[:, :, None]

    under = np.exp(-np.abs(belt + 0.1) * 26)[:, :, None] * 0.45
    planet = surface * (0.05 + 0.95 * lit[:, :, None]) * (1 - under) + np.array([0.09, 0.07, 0.2], dtype=np.float32) * (1 - lit[:, :, None])
    rim = (np.clip(reach, 0, 1) ** 7 * lit)[:, :, None] * np.array([0.5, 0.36, 0.34], dtype=np.float32)
    behind = (y > 0)[:, :, None]
    pixels = glow(dusk, 0.538, 38, 21, (0.62, 0.42, 0.56)) * 0.6 + dusk * 0.4
    pixels = np.where(behind, pixels * (1 - ring) + ring_colour * ring, pixels)
    pixels = pixels * (1 - disc[:, :, None]) + (planet + rim) * disc[:, :, None]
    return np.where(behind, pixels, pixels * (1 - ring) + ring_colour * ring)


def main():
    source, target = Path(sys.argv[1]), Path(sys.argv[2])
    noon, sunset = load(source, "noon"), load(source, "sunset")
    for paint in (galaxy, nebula, giant):
        finish(to_linear(np.clip(paint(noon, sunset), 0, 1)), target / f"{paint.__name__}.jpg")


if __name__ == "__main__":
    main()
