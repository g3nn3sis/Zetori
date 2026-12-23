"""Turns a generated panorama into a seamless Zetori sky.

python prepare.py source.png target.jpg [--soft] [--sun longitude height radius]

--sun redraws the sun as a round disc: its place across the finished image from 0 to 1, its height above
the horizon and its radius, both in degrees. --soft joins the two ends with a wide fade instead of a cut,
for skies of light such as an aurora.
"""

import argparse
from pathlib import Path

import numpy as np
from PIL import Image

WIDTH, HEIGHT = 4096, 2048
SEAM = 0.07
FEATHER = 5
STEP = 6
POLE = 0.1
QUALITY = 90
THUMBNAIL = (256, 128)


def to_linear(encoded):
    return np.where(encoded <= 0.04045, encoded / 12.92, ((encoded + 0.055) / 1.055) ** 2.4)


def to_encoded(linear):
    linear = np.clip(linear, 0, 1)
    return np.where(linear <= 0.0031308, linear * 12.92, 1.055 * linear ** (1 / 2.4) - 0.055)


def close_seam(pixels, soft=False):
    """Joins the two ends along the path where they differ least, so no cloud is left half faded."""
    width = pixels.shape[1]
    overlap = int(width * SEAM)
    kept = width - overlap
    start, end = pixels[:, :overlap], pixels[:, kept:]
    if soft:
        blend = np.linspace(0, 1, overlap)[None, :, None]
        blend = blend * blend * (3 - 2 * blend)
    else:
        path = quietest_path(np.square(to_encoded(start) - to_encoded(end)).sum(axis=2))
        blend = np.clip((np.arange(overlap)[None, :] - path[:, None]) / FEATHER + 0.5, 0, 1)[:, :, None]
    result = pixels[:, :kept].copy()
    result[:, :overlap] = end * (1 - blend) + start * blend
    return result


def quietest_path(difference):
    rows, columns = difference.shape
    cost = difference + 1e-4
    cost[:, :FEATHER] = cost[:, columns - FEATHER:] = 1e3
    total = cost.copy()
    for row in range(1, rows):
        above = np.pad(total[row - 1], STEP, constant_values=np.inf)
        total[row] += np.lib.stride_tricks.sliding_window_view(above, 2 * STEP + 1).min(axis=1)
    path = np.empty(rows, dtype=int)
    path[-1] = int(total[-1].argmin())
    for row in range(rows - 2, -1, -1):
        left = max(0, path[row + 1] - STEP)
        path[row] = left + int(total[row, left:path[row + 1] + STEP + 1].argmin())
    return path


def widen(row, radius):
    if radius < 1:
        return row
    width = row.shape[0]
    size = min(width, 2 * radius + 1)
    padded = np.concatenate([row[-size:], row, row[:size]])
    total = np.cumsum(np.concatenate([np.zeros((1, 3)), padded]), axis=0)
    centre = np.arange(width) + size
    half = size // 2
    return (total[centre + half + 1] - total[centre - half]) / (2 * half + 1)


def close_poles(pixels):
    height, width = pixels.shape[:2]
    band = int(height * POLE)
    for index in range(band):
        angle = np.pi * (index + 0.5) / height
        radius = int(min(width / 2, 0.5 * (1 - index / band) ** 2 / np.sin(angle) * width / 100))
        for row in (index, height - 1 - index):
            pixels[row] = widen(pixels[row], radius)
    return pixels


def angle_from(shape, longitude, height):
    rows, columns = shape[:2]
    latitude = (0.5 - (np.arange(rows) + 0.5) / rows)[:, None] * np.pi
    turn = ((np.arange(columns) + 0.5) / columns - longitude)[None, :] * 2 * np.pi
    height = np.radians(height)
    facing = np.sin(latitude) * np.sin(height) + np.cos(latitude) * np.cos(height) * np.cos(turn)
    return np.degrees(np.arccos(np.clip(facing, -1, 1)))


def round_sun(pixels, longitude, height, radius):
    angle = angle_from(pixels.shape, longitude, height)
    disc = np.clip((radius - angle) / (radius * 0.12) + 0.5, 0, 1)[:, :, None]
    return pixels * (1 - disc) + disc


def finish(pixels, target, sun=None):
    pixels = close_poles(pixels)
    if sun:
        pixels = round_sun(pixels, *sun)
    image = Image.fromarray((to_encoded(pixels) * 255 + 0.5).astype(np.uint8))
    image.resize((WIDTH, HEIGHT), Image.LANCZOS).save(target, quality=QUALITY, subsampling=0, optimize=True)
    thumbnails = target.parent / "Thumbs"
    thumbnails.mkdir(exist_ok=True)
    visible = image.crop((0, int(image.height * 0.12), image.width, int(image.height * 0.56)))
    visible.resize(THUMBNAIL, Image.LANCZOS).save(thumbnails / target.name, quality=86)
    print(f"{target.name}: {target.stat().st_size // 1024} KB")


def read(source):
    return to_linear(np.asarray(Image.open(source).convert("RGB"), dtype=np.float32) / 255)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("source")
    parser.add_argument("target", type=Path)
    parser.add_argument("--soft", action="store_true")
    parser.add_argument("--sun", type=float, nargs=3)
    options = parser.parse_args()
    finish(close_seam(read(options.source), options.soft), options.target, options.sun)


if __name__ == "__main__":
    main()
