"""Packs a simulated campfire into the volume ZFX Effects draws its fires from, with the noise that roughens it.

Run: python Tools/Effects/fire.py <folder simulate.py wrote the fire to>
"""

import sys

import numpy as np
from scipy.ndimage import gaussian_filter, grey_closing, zoom

from sheets import noise, picture

LEAD, COUNT, OVERLAP = 24, 64, 8
SLICE, TALL, TILES, COLUMNS = 48, 96, 8, 12
HEIGHT_KEPT, WIDTH_KEPT, GROUND = 0.86, 0.74, 4
DETAIL = 32
LOG_REACH, LOG_TOP, LOG_FADE, FILLED_FROM = 15, 30, 8, 16


def load(folder):
    flame = np.load(f"{folder}/flame.npy").astype(np.float32)[LEAD:LEAD + COUNT + OVERLAP]
    if len(flame) != COUNT + OVERLAP:
        sys.exit(f"{folder} holds too few frames.")
    middle = flame.shape[1] // 2
    reach = min(round(flame.shape[1] / 2 * WIDTH_KEPT), middle)
    top = GROUND + int(flame.shape[3] * HEIGHT_KEPT)
    return flame[:, middle - reach:middle + reach, middle - reach:middle + reach, GROUND:top], flame.shape[3] / 80


def sheets_of_flame(flame, scale):
    slopes = [gaussian_filter(frame, 0.6) for frame in flame]
    edge = np.stack([np.sqrt(sum(np.gradient(slope, axis=axis) ** 2 for axis in range(3))) for slope in slopes])
    heat = np.clip(edge * 7 * scale, 0, 1) * np.clip(flame * 6, 0, 1) * 0.8 + 0.22 * flame
    size = (SLICE, SLICE, TALL)
    return np.stack([zoom(frame, [wanted / had for wanted, had in zip(size, frame.shape)], order=1) for frame in heat])


def looped(frames):
    loop = frames[:COUNT].copy()
    for index in range(OVERLAP):
        share = (index + 1) / (OVERLAP + 1)
        loop[index] = frames[index] * share + frames[COUNT + index] * (1 - share)
    return loop


def without_logs(frames):
    """Fills the hollow the simulated logs leave in the middle of the fire with the flames burning above it."""
    above = np.concatenate([frames[..., FILLED_FROM:], np.repeat(frames[..., -1:], FILLED_FROM, 3)], 3)
    reach = np.clip((LOG_TOP - np.arange(TALL)) / LOG_FADE, 0, 1)
    filled = []
    for frame, flames in zip(frames, above):
        soft = gaussian_filter(frame, 1.5)
        hollow = np.clip((grey_closing(soft, size=(LOG_REACH, LOG_REACH, 1)) - soft) * 4, 0, 1)
        filled.append(np.maximum(frame, flames * hollow * reach))
    return np.stack(filled)


def faded(frames):
    side = np.clip(np.minimum(np.arange(SLICE), SLICE - 1 - np.arange(SLICE)) / 3, 0, 1)
    top = np.clip((TALL - 1 - np.arange(TALL)) / 10, 0, 1)
    frames = frames * top * side[:, None, None] * side[None, :, None]
    return np.clip(frames / np.percentile(frames[frames > 0.02], 99.7), 0, 1)


def pack(frames):
    wide = SLICE * TILES
    levels = np.zeros((TALL, wide, wide), np.float32)
    for index, frame in enumerate(frames):
        top, left = index // TILES * SLICE, index % TILES * SLICE
        levels[:, top:top + SLICE, left:left + SLICE] = frame.transpose(2, 1, 0)
    return grid(levels, COLUMNS)


def grid(levels, columns):
    rows = [np.concatenate(levels[start:start + columns], 1) for start in range(0, len(levels), columns)]
    return np.concatenate(rows, 0)


def main():
    flame, scale = load(sys.argv[1])
    picture(np.sqrt(pack(faded(without_logs(looped(sheets_of_flame(flame, scale)))))), "fire.png")
    waves = [noise(3, DETAIL, 1, 6, 1.5), noise(4, DETAIL, 1, 6, 1.5), noise(5, DETAIL, 4, 15, 1.1)]
    picture(grid(np.clip(0.5 + 0.2 * np.stack(waves, -1), 0, 1), 8), "detail.png")


if __name__ == "__main__":
    main()
