"""Turns a generated panorama into a seamless Zetori sky.

python prepare.py source.png target.jpg [longitude height radius]

The optional numbers redraw the sun as a round disc: its place across the finished image from 0 to 1,
its height above the horizon and its radius, both in degrees.
"""

import sys
from pathlib import Path

import numpy as np
from PIL import Image

WIDTH, HEIGHT = 4096, 2048
SEAM = 0.07
POLE = 0.1
QUALITY = 90
THUMBNAIL = (256, 128)


def to_linear(encoded):
    return np.where(encoded <= 0.04045, encoded / 12.92, ((encoded + 0.055) / 1.055) ** 2.4)


def to_encoded(linear):
    linear = np.clip(linear, 0, 1)
    return np.where(linear <= 0.0031308, linear * 12.92, 1.055 * linear ** (1 / 2.4) - 0.055)


def close_seam(pixels):
    width = pixels.shape[1]
    overlap = int(width * SEAM)
    kept = width - overlap
    result = pixels[:, :kept].copy()
    blend = np.linspace(0, 1, overlap)[None, :, None]
    blend = blend * blend * (3 - 2 * blend)
    result[:, :overlap] = pixels[:, kept:] * (1 - blend) + pixels[:, :overlap] * blend
    return result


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


def round_sun(pixels, longitude, height, radius):
    rows, columns = pixels.shape[:2]
    latitude = (0.5 - (np.arange(rows) + 0.5) / rows)[:, None] * np.pi
    turn = ((np.arange(columns) + 0.5) / columns - longitude)[None, :] * 2 * np.pi
    height = np.radians(height)
    facing = np.sin(latitude) * np.sin(height) + np.cos(latitude) * np.cos(height) * np.cos(turn)
    angle = np.degrees(np.arccos(np.clip(facing, -1, 1)))
    disc = np.clip((radius - angle) / (radius * 0.12) + 0.5, 0, 1)[:, :, None]
    return pixels * (1 - disc) + disc


def main():
    source, target = Path(sys.argv[1]), Path(sys.argv[2])
    pixels = to_linear(np.asarray(Image.open(source).convert("RGB"), dtype=np.float32) / 255)
    pixels = close_poles(close_seam(pixels))
    if len(sys.argv) > 3:
        pixels = round_sun(pixels, *map(float, sys.argv[3:6]))
    image = Image.fromarray((to_encoded(pixels) * 255 + 0.5).astype(np.uint8))
    image.resize((WIDTH, HEIGHT), Image.LANCZOS).save(target, quality=QUALITY, subsampling=0, optimize=True)
    thumbnails = target.parent / "Thumbs"
    thumbnails.mkdir(exist_ok=True)
    image.crop((0, int(image.height * 0.12), image.width, int(image.height * 0.56))).resize(THUMBNAIL, Image.LANCZOS).save(thumbnails / target.name, quality=86)
    print(f"{target.name}: {target.stat().st_size // 1024} KB")


if __name__ == "__main__":
    main()
