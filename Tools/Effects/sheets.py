"""What the picture scripts share: noise, smoke shading, and saving into Tools/Shaders/Assets/Zetori/Effects.

Needs numpy, scipy and Pillow.
"""

from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image

TARGET = Path(__file__).resolve().parents[1] / "Shaders" / "Assets" / "Zetori" / "Effects"
WORKERS = 8
UNLIT = 0.004


def picture(values, name):
    TARGET.mkdir(parents=True, exist_ok=True)
    Image.fromarray((values.clip(0, 1) * 255 + 0.5).astype("uint8")).save(TARGET / name, optimize=True)


def sheet(frames, columns, name):
    rows = [np.concatenate(frames[start:start + columns], 1) for start in range(0, len(frames), columns)]
    picture(np.concatenate(rows, 0), name)


def draw(frame, wanted):
    with ProcessPoolExecutor(WORKERS) as workers:
        return np.stack(list(workers.map(frame, wanted)))


def noise(seed, size, low, high, power):
    spectrum = np.fft.rfftn(np.random.default_rng(seed).normal(size=(size, size, size)))
    axes = np.meshgrid(np.fft.fftfreq(size) * size, np.fft.fftfreq(size) * size, np.fft.rfftfreq(size) * size, indexing="ij")
    wave = np.sqrt(sum(axis ** 2 for axis in axes))
    band = np.where((wave >= low) & (wave <= high), 1 / np.maximum(wave, 1) ** power, 0)
    values = np.fft.irfftn(spectrum * band, s=(size, size, size))
    return (values / values.std()).astype(np.float32)


def shade(density, absorption, self_shadow):
    """Lights a cloud, given as across, up and depth, from five sides: right-left, top-bottom, all round, and how solid it is."""
    def lit_from(axis, far_side):
        ordered = np.flip(density, axis) if far_side else density
        depth = np.cumsum(ordered, axis) - ordered * 0.5
        return np.exp(-(np.flip(depth, axis) if far_side else depth) * absorption * self_shadow)

    seen = np.exp(-(np.cumsum(density, 2) - density * 0.5) * absorption) * density * absorption
    total = seen.sum(2) + 1e-5
    sides = [(lit_from(*side) * seen).sum(2) / total for side in ((0, True), (0, False), (1, True), (1, False), (2, False))]
    right, left, top, bottom, front = sides
    solid = 1 - np.exp(-density.sum(2) * absorption)
    empty = solid < UNLIT
    return np.stack([
        np.where(empty, 0.5, (right - left) * 0.5 + 0.5), np.where(empty, 0.5, (top - bottom) * 0.5 + 0.5),
        np.where(empty, 0.6, (right + left + top + bottom + 2 * front) / 6), solid], -1)


def upright(cell):
    return np.flip(cell.transpose(1, 0, 2), 0).astype(np.float32)


def margin(cells, width):
    edge = np.minimum(np.arange(cells), cells - 1 - np.arange(cells))
    return np.clip(edge / width, 0, 1)
