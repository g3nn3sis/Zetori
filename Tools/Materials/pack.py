"""Packs Poly Haven textures into the detail layers ZFX draws on snow, rock, bark and planks.

    python Tools/Materials/pack.py <folder with the 1k PNG files>

Needs numpy, Pillow and SciPy. Red and green hold the normal, blue the shade around an average of one half, alpha the smoothness.
"""

import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

TARGET = Path(__file__).resolve().parents[1] / "Shaders" / "Assets" / "Zetori" / "Materials"
LAYERS = {
    "snow": ("snow_02", 24, 0.25, False),
    "rock": ("rock_face_03", 128, 1.0, False),
    "bark": ("bark_brown_02", 128, 1.0, False),
    "planks": ("weathered_brown_planks", 64, 2.2, True),
}


def load(folder, name, kind):
    picture = Image.open(folder / f"{name}_{kind}.png")
    pixels = np.asarray(picture, dtype=np.float64)
    pixels /= 65535.0 if pixels.max() > 255 else 255.0
    return pixels[:, :, :3] if pixels.ndim == 3 else np.repeat(pixels[:, :, None], 3, axis=2)


def blurred(values, size):
    return gaussian_filter(values, size, mode="wrap")


def without_seams(values):
    rows = values - values.mean(axis=1, keepdims=True)
    spread = rows.std(axis=1, keepdims=True)
    return rows * np.minimum(1.0, np.median(spread) * 1.3 / np.maximum(spread, 1e-6))


def pack(folder, name, reach, contrast, seams):
    normal = load(folder, name, "nor_dx") * 2.0 - 1.0
    across, along = normal[:, :, 0], -normal[:, :, 1]
    brightness = load(folder, name, "Diffuse") @ np.array([0.2126, 0.7152, 0.0722])
    shade = np.log(np.maximum(brightness, 0.01)) - blurred(np.log(np.maximum(brightness, 0.01)), reach)
    shade += np.log(np.maximum(load(folder, name, "AO")[:, :, 0], 0.05))
    across, along = across - blurred(across, reach), along - blurred(along, reach)
    if seams:
        across, along, shade = without_seams(across), without_seams(along), without_seams(shade)
    shade = np.exp(np.clip(shade * contrast, -1.2, 0.6))
    for _ in range(8):
        shade = np.clip(shade / shade.mean(), 0.0, 2.0)
    if abs(shade.mean() / 2.0 - 0.5) > 0.01:
        sys.exit(f"{name} would change how bright the game's surfaces are.")
    smooth = np.maximum(1.0 - load(folder, name, "Rough")[:, :, 0], 1.0 / 255.0)
    layers = [np.clip(across, -0.9, 0.9) * 0.5 + 0.5, np.clip(along, -0.9, 0.9) * 0.5 + 0.5, shade / 2.0, smooth]
    return Image.fromarray(np.rint(np.dstack(layers) * 255.0).astype(np.uint8), "RGBA")


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    TARGET.mkdir(parents=True, exist_ok=True)
    for layer, (name, reach, contrast, seams) in LAYERS.items():
        pack(Path(sys.argv[1]), name, reach, contrast, seams).save(TARGET / f"{layer}.png", optimize=True)
        print(f"Wrote {layer}.png")


if __name__ == "__main__":
    main()
