"""Draws the picture sheets ZFX Effects uses into Tools/Shaders/Assets/Zetori/Effects.

Needs numpy, scipy and Pillow. The flame sheet also needs the folder flame_simulation.py wrote to.
Run: python Tools/Effects/sheets.py smoke splash flame=<work folder>
"""

import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates, zoom

TARGET = Path(__file__).resolve().parents[1] / "Shaders" / "Assets" / "Zetori" / "Effects"
GRAVITY = 9.8
WORKERS = 8


def save(frames, columns, name):
    count, height, width, channels = frames.shape
    sheet = np.zeros((count // columns * height, columns * width, channels), np.float32)
    for index, frame in enumerate(frames):
        top, left = index // columns * height, index % columns * width
        sheet[top:top + height, left:left + width] = frame
    TARGET.mkdir(parents=True, exist_ok=True)
    Image.fromarray((sheet.clip(0, 1) * 255 + 0.5).astype("uint8").squeeze()).save(TARGET / name, optimize=True)


def flame_sheet(folder, count=64, lead=28, overlap=8):
    source = np.load(f"{folder}/flame.npy")
    frames = []
    for index in range(count):
        frame = source[lead + index]
        late = index - (count - overlap - 1)
        if late > 0:
            share = late / (overlap + 1)
            frame = frame * (1 - share) + source[lead - overlap + late - 1] * share
        frames.append(frame)
    centre = source.shape[1] // 2
    heat = 1 - np.exp(-np.stack(frames)[:, centre - 32:centre + 32, 2:130] * 0.16)
    across, up = np.meshgrid(np.arange(64), np.arange(128), indexing="ij")
    narrowed = 31.5 + (across - 31.5) * (1 + 0.55 * np.clip(1 - up / 34, 0, 1) ** 1.3)
    heat = np.stack([map_coordinates(frame, [narrowed, up], order=1, mode="constant") for frame in heat])
    heat *= (np.clip((up[0] - 1) / 26, 0, 1) ** 0.8 * np.clip((127 - up[0]) / 14, 0, 1))[None, None]
    heat *= np.clip(np.minimum(across[:, 0], 63 - across[:, 0]) / 5, 0, 1)[None, :, None]
    upright = np.flip(heat.transpose(0, 2, 1), 1)
    cells = [np.asarray(Image.fromarray(cell).resize((128, 256), Image.BICUBIC)) for cell in upright]
    save(np.stack(cells)[..., None], 8, "flame.png")


SMOKE_GRID, SMOKE_FRAMES, SMOKE_CELL = 96, 64, 128


def smoke_noise(seed, low, high, power):
    size = SMOKE_GRID
    spectrum = np.fft.rfftn(np.random.default_rng(seed).normal(size=(size, size, size)))
    axes = np.meshgrid(np.fft.fftfreq(size) * size, np.fft.fftfreq(size) * size, np.fft.rfftfreq(size) * size, indexing="ij")
    wave = np.sqrt(sum(axis ** 2 for axis in axes))
    band = np.where((wave >= low) & (wave <= high), 1 / np.maximum(wave, 1) ** power, 0)
    noise = np.fft.irfftn(spectrum * band, s=(size, size, size))
    return (noise / noise.std()).astype(np.float32)


def smoke_frame(index):
    size = SMOKE_GRID
    drift = [smoke_noise(seed, 2, 5, 1.6) for seed in (1, 2, 3)]
    detail = smoke_noise(4, 3, 44, 1.75)
    age = (index + 0.5) / SMOKE_FRAMES
    place = (np.indices((size, size, size)).astype(np.float32) + 0.5) / size * 2 - 1
    puff = place / (0.50 + 0.38 * (1 - (1 - age) ** 2.2))
    swirl = [map_coordinates(noise, ((puff + 1) / 2 * size * 0.8 + index * 0.12) % size, order=1, mode="wrap") for noise in drift]
    bent = puff + np.stack(swirl) * (0.16 + 0.10 * age) * 0.55
    scroll = np.array([0, -index * 0.10, 0])[:, None, None, None]
    curls = map_coordinates(detail, ((bent + 1) / 2 * size * 0.62 + scroll) % size, order=1, mode="wrap")
    density = np.clip((0.80 - np.sqrt((bent ** 2).sum(0)) + curls * (0.13 + 0.10 * age)) * 5.5 - 1.6 * age ** 1.5, 0, 1)
    density *= np.clip((1 - np.sqrt((place ** 2).sum(0))) * 7, 0, 1) * (1 - age) ** 0.55
    return shade_smoke(density, 13 / size * 2)


def shade_smoke(density, absorption):
    def lit_from(axis, far_side):
        ordered = np.flip(density, axis) if far_side else density
        depth = np.cumsum(ordered, axis) - ordered * 0.5
        return np.exp(-(np.flip(depth, axis) if far_side else depth) * absorption * 0.8)

    seen = np.exp(-(np.cumsum(density, 2) - density * 0.5) * absorption) * density * absorption
    total = seen.sum(2) + 1e-5
    sides = [(lit_from(*side) * seen).sum(2) / total for side in ((0, True), (0, False), (1, True), (1, False), (2, False))]
    right, left, top, bottom, front = sides
    alpha = 1 - np.exp(-density.sum(2) * absorption)
    empty = alpha < 0.004
    cell = np.stack([
        np.where(empty, 0.5, (right - left) * 0.5 + 0.5), np.where(empty, 0.5, (top - bottom) * 0.5 + 0.5),
        np.where(empty, 0.6, (right + left + top + bottom + 2 * front) / 6), alpha], -1)
    return zoom(np.flip(cell.transpose(1, 0, 2), 0), (SMOKE_CELL / SMOKE_GRID, SMOKE_CELL / SMOKE_GRID, 1), order=1)


SPLASH_SPAN, SPLASH_CELL, SPLASH_FRAMES, SPLASH_SECONDS, SPLASH_DROPS = 1.62, 192, 32, 0.74, 9000
SPLASH_WATERLINE = 0.36


def ripple(angle, seed, waves, low, high):
    random = np.random.default_rng(seed)
    total = 0
    for _ in range(waves):
        total = total + random.uniform(0.4, 1) * np.sin(random.integers(low, high) * angle + random.uniform(0, 6.28))
    return total / waves


def throw_drops():
    random = np.random.default_rng(7)
    count = SPLASH_DROPS
    angle = random.uniform(0, 2 * np.pi, count)
    finger = np.clip(0.5 + 1.1 * ripple(angle, 3, 4, 7, 15), 0, 1) ** 1.4
    lean = ripple(angle, 5, 3, 1, 4)
    start = random.uniform(0, 1, count) * 0.10
    rise = random.uniform(0, 1, count)
    up = (1.15 + 2.35 * rise * (0.45 + 0.55 * finger)) * (1 + 0.22 * lean)
    out = (0.95 - 0.32 * rise) * (1 + 0.15 * lean) + random.normal(0, 0.03, count)
    stray = random.uniform(0, 1, count) < 0.05
    up = np.where(stray, up * random.uniform(1, 1.35, count), up)
    out = np.where(stray, out * random.uniform(0.8, 1.6, count), out)
    size = np.where(stray, random.uniform(0.012, 0.026, count), random.uniform(0.016, 0.03, count)) * (1.15 - 0.35 * rise)
    return angle, start, up, out, size, random.normal(0, 0.05, count)


def splash_frame(index):
    angle, start, up, out, size, swirl = throw_drops()
    time = (index + 0.6) / SPLASH_FRAMES * SPLASH_SECONDS
    age = time - start
    height = up * age - GRAVITY / 2 * age * age
    alive = (age > 0) & (height > 0)
    turn = angle + swirl * age
    turn = turn + 0.035 * np.sin(12 * turn + ripple(turn, 3, 2, 7, 15) * 2) * np.clip(age * 2, 0, 1)
    radius = 0.17 + out * age * (1 - 0.25 * age)
    x, y = radius * np.cos(turn), radius * np.sin(turn)
    tilt = np.radians(24)
    cells, step = SPLASH_CELL, SPLASH_SPAN / SPLASH_CELL
    place = np.stack([
        x / step + cells / 2, (height * np.cos(tilt) + y * np.sin(tilt) + SPLASH_WATERLINE) / step,
        (y * np.cos(tilt) - height * np.sin(tilt)) / step + cells / 2], -1)[alive]
    spread = (size * (1 - 0.25 * age))[alive] / step * 0.95 + 0.42
    field = splat(place, spread, cells, 4)
    return shade_splash(field, step, 1 if time < 0.5 else max(0, 1 - (time - 0.5) / (SPLASH_SECONDS - 0.5)))


def splat(place, spread, cells, reach):
    field = np.zeros((cells, cells, cells), np.float32)
    offsets = np.stack(np.meshgrid(*[np.arange(-reach, reach + 1)] * 3, indexing="ij"), -1).reshape(-1, 3)
    voxels = np.floor(place).astype(int)[:, None] + offsets[None]
    amount = np.exp(-((voxels - place[:, None]) ** 2).sum(-1) / (2 * spread[:, None] ** 2)).astype(np.float32)
    inside = ((voxels >= 0) & (voxels < cells)).all(-1)
    np.add.at(field, tuple(voxels[inside].T), amount[inside])
    return field


def shade_splash(field, step, fade, surface=0.62):
    solid = field > surface
    columns, rows = np.indices(field.shape[:2])
    normal = -np.stack(np.gradient(field), -1)[columns, rows, solid.argmax(2)]
    normal /= np.linalg.norm(normal, axis=-1, keepdims=True) + 1e-6
    alpha = np.clip((field.max(2) - surface * 0.55) / (surface * 0.7), 0, 1) * fade
    alpha *= np.clip((np.arange(field.shape[1]) * step - 0.01) / 0.02, 0, 1)[None]
    thickness = np.where(solid.any(2), np.clip(solid.sum(2) * step * 5, 0, 1), 0)
    cell = np.stack([normal[..., 0] * 0.5 + 0.5, normal[..., 1] * 0.5 + 0.5, thickness, alpha], -1)
    cell[alpha <= 0] = [0.5, 0.5, 0, 0]
    return np.flip(cell.transpose(1, 0, 2), 0)


def draw(frame, count):
    with ProcessPoolExecutor(WORKERS) as workers:
        return np.stack(list(workers.map(frame, range(count))))


def main():
    for wanted in sys.argv[1:]:
        name, _, folder = wanted.partition("=")
        if name == "flame":
            flame_sheet(folder)
        elif name == "smoke":
            save(draw(smoke_frame, SMOKE_FRAMES), 8, "smoke.png")
        elif name == "splash":
            save(draw(splash_frame, SPLASH_FRAMES), 8, "splash.png")
        else:
            sys.exit(f"Unknown sheet {name}. Use smoke, splash or flame=<folder>.")


if __name__ == "__main__":
    main()
