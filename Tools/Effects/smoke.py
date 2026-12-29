"""Draws smoke.png, a puff of smoke that spreads and thins, and plume.png, a column of smoke that loops.

Run: python Tools/Effects/smoke.py puff plume=<folder simulate.py wrote the plume to>
"""

import sys

import numpy as np
from scipy.ndimage import map_coordinates, zoom

from sheets import draw, margin, noise, shade, sheet, upright

COLUMNS, FRAMES = 8, 64
PUFF_GRID, PUFF_CELL = 96, 128
PLUME_LEAD, PLUME_OVERLAP = 76, 8


def puff(index):
    size = PUFF_GRID
    drift = [noise(seed, size, 2, 5, 1.6) for seed in (1, 2, 3)]
    detail = noise(4, size, 3, 44, 1.75)
    age = (index + 0.5) / FRAMES
    place = (np.indices((size, size, size)).astype(np.float32) + 0.5) / size * 2 - 1
    grown = place / (0.50 + 0.38 * (1 - (1 - age) ** 2.2))
    swirl = [map_coordinates(wave, ((grown + 1) / 2 * size * 0.8 + index * 0.12) % size, order=1, mode="wrap") for wave in drift]
    bent = grown + np.stack(swirl) * (0.16 + 0.10 * age) * 0.55
    scroll = np.array([0, -index * 0.10, 0])[:, None, None, None]
    curls = map_coordinates(detail, ((bent + 1) / 2 * size * 0.62 + scroll) % size, order=1, mode="wrap")
    density = np.clip((0.80 - np.sqrt((bent ** 2).sum(0)) + curls * (0.13 + 0.10 * age)) * 5.5 - 1.6 * age ** 1.5, 0, 1)
    density *= np.clip((1 - np.sqrt((place ** 2).sum(0))) * 7, 0, 1) * (1 - age) ** 0.55
    return zoom(upright(shade(density, 13 / size * 2, 0.8)), (PUFF_CELL / size, PUFF_CELL / size, 1), order=1)


def plume(density):
    fine = np.clip(zoom(density, (2, 2, 2), order=1), 0, 1)
    return upright(shade(fine.transpose(0, 2, 1), 0.10, 1.1))


def looped_plume(folder):
    frames = np.load(f"{folder}/density.npy").astype(np.float32)[PLUME_LEAD:PLUME_LEAD + FRAMES + PLUME_OVERLAP]
    loop = frames[:FRAMES].copy()
    for index in range(PLUME_OVERLAP):
        share = (index + 1) / (PLUME_OVERLAP + 1)
        loop[index] = frames[index] * share + frames[FRAMES + index] * (1 - share)
    side = margin(loop.shape[1], 6)
    return loop * side[None, :, None, None] * side[None, None, :, None]


def main():
    for wanted in sys.argv[1:]:
        name, _, folder = wanted.partition("=")
        if name == "puff":
            sheet(draw(puff, range(FRAMES)), COLUMNS, "smoke.png")
        elif name == "plume":
            sheet(draw(plume, looped_plume(folder)), COLUMNS, "plume.png")
        else:
            sys.exit(f"Unknown picture {name}. Use puff or plume=<folder>.")


if __name__ == "__main__":
    main()
