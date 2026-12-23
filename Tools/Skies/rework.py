"""Paints further skies from two generated panoramas: python rework.py source_folder Resources/Skies

source_folder holds the untouched noon.png and sunset.png.
"""

import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parent))
from prepare import angle_from, close_seam, finish, read, to_encoded, to_linear

NOON_SUN = 0.537
LAVA_TURN = 0.3
CANDY_TURN = 0.35
CANDY_SUN = 1 - NOON_SUN + CANDY_TURN


def load(folder, name):
    return to_encoded(close_seam(read(folder / f"{name}.png"))).astype(np.float32)


def recolour(pixels, pairs):
    """Moves each source colour to its target and everything between them smoothly."""
    source = np.array([pair[0] for pair in pairs], dtype=np.float64)
    shift = np.array([pair[1] for pair in pairs], dtype=np.float64) - source
    distance = np.linalg.norm(source[:, None] - source[None], axis=2)
    count = len(pairs)
    system = np.zeros((count + 4, count + 4))
    system[:count, :count] = distance + np.eye(count) * 0.02
    system[:count, count] = 1
    system[:count, count + 1:] = source
    system[count:, :count] = system[:count, count:].T
    system[count + 1:, count + 1:] = -np.eye(3) * 0.15
    weights = np.linalg.solve(system, np.concatenate([shift, np.zeros((4, 3))]))
    flat = pixels.reshape(-1, 3).astype(np.float64)
    moved = flat + weights[count] + flat @ weights[count + 1:]
    for index in range(count):
        moved += np.linalg.norm(flat - source[index], axis=1)[:, None] * weights[index]
    return np.clip(moved, 0, 1).reshape(pixels.shape).astype(np.float32)


def stretch(pixels, amount):
    """Makes everything above the horizon taller, keeping the horizon in place."""
    height = pixels.shape[0]
    half = height // 2
    rows = np.arange(half, dtype=np.float32)
    sampled = half - (half - rows) / amount
    low = np.clip(np.floor(sampled).astype(int), 0, half - 1)
    high = np.clip(low + 1, 0, half - 1)
    blend = (sampled - low)[:, None, None]
    result = pixels.copy()
    result[:half] = pixels[low] * (1 - blend) + pixels[high] * blend
    return result


def hide_sun(pixels, longitude, height, radius):
    """Fills the sun and its halo with the sky beside it."""
    rows, columns = pixels.shape[:2]
    centre = int(longitude * columns)
    middle = int((0.5 - height / 180) * rows)
    reach = int(radius / 180 * rows)
    top, bottom = max(0, middle - reach), min(rows, middle + reach)
    left, right = centre - reach, centre + reach
    span = np.linspace(0, 1, right - left)[None, :, None]
    fill = pixels[top:bottom, left - 1:left] * (1 - span) + pixels[top:bottom, right:right + 1] * span
    y = (np.arange(top, bottom) - middle)[:, None] / reach
    x = (np.arange(left, right) - centre)[None, :] / reach
    mask = np.clip((1 - np.sqrt(x * x + y * y)) * 4, 0, 1)[:, :, None]
    result = pixels.copy()
    result[top:bottom, left:right] = pixels[top:bottom, left:right] * (1 - mask) + fill * mask
    return result


def shade(pixels, stops):
    """Paints by brightness alone, for skies that should hold a single family of colours."""
    light = luminance(pixels)[:, :, 0]
    places = [stop[0] for stop in stops]
    return np.stack([np.interp(light, places, [stop[1][channel] for stop in stops]) for channel in range(3)], axis=2).astype(np.float32)


def clear_top(pixels, colour, start, end):
    """Fades to one colour towards the top, where a panorama pinches together."""
    rows = np.arange(pixels.shape[0], dtype=np.float32) / pixels.shape[0]
    fade = np.clip((end - rows) / (end - start), 0, 1)[:, None, None]
    fade = fade * fade * (3 - 2 * fade)
    return pixels * (1 - fade) + np.array(colour, dtype=np.float32) * fade


def glow(pixels, longitude, height, reach, colour):
    fall = np.exp(-(angle_from(pixels.shape, longitude, height) / reach) ** 1.3)[:, :, None].astype(np.float32)
    return pixels + (np.array(colour, dtype=np.float32) - pixels) * fall


def striped_sun(pixels, longitude, height, radius, top, bottom, skyline):
    angle = angle_from(pixels.shape, longitude, height)
    rows = pixels.shape[0]
    latitude = (90 - (np.arange(rows) + 0.5) / rows * 180)[:, None]
    place = np.clip((latitude - height + radius) / (2 * radius), 0, 1)
    gap = np.clip(0.62 - place, 0, 1) * 1.25
    stripe = np.clip((np.abs((place * 11) % 1 - 0.5) * 2 - gap) * 9 + 0.5, 0, 1)
    disc = np.clip((radius - angle) * 5 + 0.5, 0, 1) * np.where(place < 0.62, stripe, 1)
    disc = (disc * np.clip((latitude - skyline) * 3, 0, 1))[:, :, None].astype(np.float32)
    colour = np.array(bottom, dtype=np.float32) + (np.array(top, dtype=np.float32) - np.array(bottom, dtype=np.float32)) * place[:, :, None]
    return pixels * (1 - disc) + colour * disc


def lightning(pixels, longitude, start, end, seed):
    """Draws one forked bolt, brightest at its core, between two heights in degrees."""
    rows, columns = pixels.shape[:2]
    chance = np.random.default_rng(seed)
    canvas = Image.new("L", (columns, rows))
    pen = ImageDraw.Draw(canvas)

    def fork(x, y, bottom, width, lean):
        while y < bottom:
            step = chance.uniform(10, 26)
            ahead = x + chance.normal(lean, 13)
            pen.line((x, y, ahead, y + step), fill=255, width=max(1, round(width)))
            x, y = ahead, y + step
            if width > 2 and chance.random() < 0.16:
                fork(x, y, y + chance.uniform(0.2, 0.5) * (bottom - y), width * 0.45, chance.choice((-11, 11)))

    fork(longitude * columns, (0.5 - start / 180) * rows, (0.5 - end / 180) * rows, 5, chance.normal(0, 3))
    core = np.asarray(canvas.filter(ImageFilter.GaussianBlur(1.1)), dtype=np.float32)[:, :, None] / 255
    halo = np.asarray(canvas.filter(ImageFilter.GaussianBlur(16)), dtype=np.float32)[:, :, None] / 255
    lit = pixels + np.array([0.55, 0.55, 1.0], dtype=np.float32) * np.clip(halo * 2.2, 0, 0.6)
    return lit * (1 - core) + np.array([0.96, 0.95, 1.0], dtype=np.float32) * core


def lit_within(pixels, longitude, height, reach, colour, strength):
    """Brightens cloud from inside, leaving open sky dark."""
    fall = np.exp(-(angle_from(pixels.shape, longitude, height) / reach) ** 2)[:, :, None].astype(np.float32)
    cloud = np.clip((luminance(pixels) - 0.13) * 5, 0, 1)
    return pixels + np.array(colour, dtype=np.float32) * fall * cloud * strength


def luminance(pixels):
    return (pixels @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32))[:, :, None]


def dawn(noon, sunset):
    return recolour(sunset[:, ::-1], [
        ((0.99, 0.95, 0.56), (1.0, 0.99, 0.95)), ((1.0, 0.83, 0.26), (1.0, 0.95, 0.86)), ((1.0, 0.86, 0.45), (1.0, 0.95, 0.87)), ((0.98, 0.6, 0.3), (1.0, 0.74, 0.7)), ((0.8, 0.45, 0.4), (0.93, 0.62, 0.68)),
        ((0.5, 0.35, 0.45), (0.66, 0.56, 0.74)), ((0.1, 0.33, 0.45), (0.5, 0.71, 0.9)), ((0.12, 0.45, 0.52), (0.68, 0.83, 0.92)),
        ((0.75, 0.5, 0.22), (0.98, 0.8, 0.72)), ((0.35, 0.25, 0.25), (0.62, 0.54, 0.66)), ((0.99, 0.74, 0.23), (1.0, 0.93, 0.8)), ((0.99, 0.64, 0.25), (1.0, 0.85, 0.74)), ((0.97, 0.49, 0.27), (0.99, 0.73, 0.68)), ((0.86, 0.45, 0.28), (0.95, 0.66, 0.66)), ((0.65, 0.4, 0.3), (0.82, 0.6, 0.68))])


def candy(noon, sunset):
    clear = hide_sun(noon, NOON_SUN, 40.6, 20)
    painted = recolour(np.roll(clear[:, ::-1], int(noon.shape[1] * CANDY_TURN), axis=1), [
        ((1.0, 1.0, 1.0), (1.0, 0.93, 0.96)), ((0.72, 0.85, 0.97), (0.95, 0.7, 0.88)), ((0.45, 0.68, 0.92), (0.78, 0.66, 0.95)),
        ((0.05, 0.42, 0.8), (0.46, 0.84, 0.86)), ((0.1, 0.5, 0.88), (0.6, 0.9, 0.88)), ((0.35, 0.62, 0.72), (0.98, 0.78, 0.87)),
        ((0.12, 0.38, 0.38), (0.88, 0.62, 0.8)), ((0.06, 0.28, 0.35), (0.66, 0.5, 0.74))])
    return glow(painted, CANDY_SUN, 40.6, 9, (1.0, 0.97, 0.9))


def storm(noon, sunset):
    calm = stretch(hide_sun(noon, NOON_SUN, 40.6, 20), 1.75)
    front = np.roll(calm[:, ::-1], int(noon.shape[1] * 0.31), axis=1)
    cloud = np.clip((luminance(front) - 0.42) * 3.2, 0, 1) * np.clip((front[:, :, :1] - 0.3) * 3, 0, 1)
    layered = calm * (1 - cloud) + front * cloud
    painted = shade(layered, [
        (0.2, (0.04, 0.05, 0.07)), (0.34, (0.07, 0.08, 0.12)), (0.42, (0.085, 0.095, 0.15)), (0.55, (0.12, 0.13, 0.2)),
        (0.7, (0.17, 0.19, 0.27)), (0.84, (0.24, 0.27, 0.36)), (0.95, (0.36, 0.39, 0.49)), (1.0, (0.45, 0.48, 0.58))])
    painted = clear_top(painted, (0.08, 0.09, 0.14), 0.03, 0.2)
    for longitude, height, reach, strength in ((0.27, 26, 17, 0.9), (0.5, 24, 15, 0.7), (0.8, 30, 19, 1.0), (0.93, 14, 10, 0.5)):
        painted = lit_within(painted, longitude, height, reach, (0.5, 0.44, 0.85), strength)
    for longitude, start, seed in ((0.285, 17, 5), (0.785, 19, 11)):
        painted = lightning(painted, longitude, start, 1.5, seed)
    return painted


def lava(noon, sunset):
    painted = recolour(np.roll(stretch(sunset, 1.55), int(sunset.shape[1] * LAVA_TURN), axis=1), [
        ((1.0, 0.86, 0.45), (1.0, 0.8, 0.3)), ((0.98, 0.6, 0.3), (0.98, 0.36, 0.07)), ((0.8, 0.45, 0.4), (0.62, 0.13, 0.05)),
        ((0.5, 0.35, 0.45), (0.2, 0.06, 0.06)), ((0.1, 0.33, 0.45), (0.09, 0.03, 0.04)), ((0.12, 0.45, 0.52), (0.18, 0.05, 0.04)),
        ((0.75, 0.5, 0.22), (0.86, 0.25, 0.05)), ((0.35, 0.25, 0.25), (0.22, 0.05, 0.04)), ((1.0, 0.72, 0.12), (1.0, 0.62, 0.14)), ((0.98, 0.62, 0.12), (1.0, 0.46, 0.08)), ((0.97, 0.55, 0.15), (0.97, 0.34, 0.06))])
    return clear_top(painted, (0.1, 0.03, 0.04), 0.02, 0.17)


def neon(noon, sunset):
    painted = recolour(hide_sun(sunset, NOON_SUN, 2.8, 7), [
        ((1.0, 0.86, 0.45), (1.0, 0.86, 0.6)), ((0.98, 0.6, 0.3), (1.0, 0.3, 0.66)), ((0.8, 0.45, 0.4), (0.72, 0.2, 0.74)),
        ((0.5, 0.35, 0.45), (0.3, 0.14, 0.52)), ((0.1, 0.33, 0.45), (0.06, 0.05, 0.24)), ((0.12, 0.45, 0.52), (0.16, 0.1, 0.42)),
        ((0.75, 0.5, 0.22), (0.62, 0.12, 0.56)), ((0.35, 0.25, 0.25), (0.11, 0.05, 0.22)), ((1.0, 0.72, 0.12), (1.0, 0.62, 0.6)), ((0.98, 0.62, 0.12), (1.0, 0.45, 0.62)), ((0.97, 0.55, 0.15), (1.0, 0.34, 0.64))])
    painted = glow(painted, NOON_SUN, 8, 14, (1.0, 0.3, 0.66))
    return striped_sun(painted, NOON_SUN, 8, 9.5, (1.0, 0.84, 0.42), (1.0, 0.2, 0.62), 1.2)


def kingdom(noon, sunset):
    result = stretch(hide_sun(noon, NOON_SUN, 40.6, 20), 1.35)
    half = noon.shape[0] // 2
    depth = np.linspace(0, 1, half, dtype=np.float32)[:, None, None]
    far = np.array([0.93, 0.95, 1.0], dtype=np.float32)
    near = np.array([0.6, 0.7, 0.88], dtype=np.float32)
    result[half:] = far + (near - far) * depth ** 0.8
    rise = int(half * 0.05)
    fade = np.linspace(0, 1, rise, dtype=np.float32)[:, None, None] ** 2
    result[half - rise:half] = result[half - rise:half] * (1 - fade) + far * fade
    painted = recolour(result, [
        ((1.0, 1.0, 1.0), (1.0, 0.97, 0.88)), ((0.93, 0.95, 1.0), (1.0, 0.92, 0.8)), ((0.72, 0.85, 0.97), (0.86, 0.78, 0.9)),
        ((0.45, 0.68, 0.92), (0.62, 0.6, 0.88)), ((0.05, 0.42, 0.8), (0.12, 0.38, 0.74)), ((0.6, 0.7, 0.88), (0.74, 0.66, 0.84))])
    return glow(painted, NOON_SUN, 54.8, 10, (1.0, 0.94, 0.78))


def main():
    source, target = Path(sys.argv[1]), Path(sys.argv[2])
    noon, sunset = load(source, "noon"), load(source, "sunset")
    suns = {dawn: (1 - NOON_SUN, 2.5, 2.8), candy: (CANDY_SUN, 40.6, 1.9), kingdom: (NOON_SUN, 54.8, 1.9)}
    for paint in (dawn, candy, storm, lava, neon, kingdom):
        finish(to_linear(np.clip(paint(noon, sunset), 0, 1)), target / f"{paint.__name__}.jpg", suns.get(paint))


if __name__ == "__main__":
    main()
