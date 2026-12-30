"""Lists the texture slices Gorilla Tag's maps use and writes Resources/Zfx/surfaces.txt from chosen ones.

    python Tools/Materials/catalogue.py survey <Gorilla Tag_Data folder> <out folder>
    python Tools/Materials/catalogue.py write <Gorilla Tag_Data folder>

Needs UnityPy, numpy and Pillow. Contact sheets hold game pictures: keep them out of the repository.
"""

import base64
import json
import os
import sys
from collections import defaultdict
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
import texture2ddecoder
import UnityPy
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
CHOICES = Path(__file__).with_name("choices.json")
TARGET = ROOT / "Resources" / "Zfx" / "surfaces.txt"
LEVELS = {"level0": "Forest", "level1": "Canyon", "level2": "Beach", "level5": "Mountain", "level6": "Sky Jungle", "level8": "Metropolis", "level9": "Bayou"}
PREFIX = "TexArrayAtlas_"
KINDS = ["None", "Snow", "Rock", "Bark", "Planks", "Stone"]
UPRIGHT = 8
SIDE = 8
FINE = 32
MASK = 64
FORMATS = [("f4", 4), ("f2", 2), ("u1", 1), ("i1", 1), ("u2", 2), ("i2", 2)]
SCALES = {2: 255.0, 3: 127.0, 4: 65535.0, 5: 32767.0}


class Game:
    def __init__(self, data, level=None):
        self.data = Path(data)
        names = ["sharedassets0.assets", "resources.assets", "globalgamemanagers.assets"]
        if level:
            names += [level, level.replace("level", "sharedassets") + ".assets"]
        self.files = {}
        for asset in UnityPy.load(*[str(self.data / name) for name in dict.fromkeys(names) if (self.data / name).exists()]).assets:
            self.files[asset.name.lower()] = asset
        self.trees = {}

    def read(self, asset, pointer):
        if not pointer["m_PathID"]:
            return None, None
        if pointer["m_FileID"]:
            asset = self.files.get(os.path.basename(asset.externals[pointer["m_FileID"] - 1].path).lower())
        if asset is None or pointer["m_PathID"] not in asset.objects:
            return None, None
        key = (asset.name, pointer["m_PathID"])
        if key not in self.trees:
            self.trees[key] = asset.objects[pointer["m_PathID"]].read_typetree()
        return self.trees[key], asset

    def stream(self, info, inline):
        if not info["size"]:
            return bytes(inline)
        with open(self.data / os.path.basename(info["path"]), "rb") as file:
            file.seek(info["offset"])
            return file.read(info["size"])

    def atlases(self):
        for asset in self.files.values():
            for item in asset.objects.values():
                if item.type.name != "Texture2DArray":
                    continue
                tree = item.read_typetree()
                if tree["m_Name"].startswith(PREFIX):
                    yield tree["m_Name"], Atlas(tree, self.stream(tree["m_StreamData"], tree["image data"]))


class Atlas:
    def __init__(self, tree, data):
        self.width, self.height, self.count = tree["m_Width"], tree["m_Height"], tree["m_Depth"]
        self.mips = tree["m_MipCount"]
        self.data = data
        self.each = len(data) // self.count

    def picture(self, index, side):
        start, width, height = index * self.each, self.width, self.height
        while max(width, height) > side:
            start += max(1, (width + 3) // 4) * max(1, (height + 3) // 4) * 16
            width, height = max(1, width // 2), max(1, height // 2)
        size = max(1, (width + 3) // 4) * max(1, (height + 3) // 4) * 16
        pixels = np.frombuffer(texture2ddecoder.decode_bc7(self.data[start:start + size], width, height), np.uint8)
        return pixels.reshape(height, width, 4)[:, :, [2, 1, 0, 3]]

    def print(self, index):
        coarse = self.picture(index, SIDE)[:, :, :3].astype(np.uint8)
        fine = self.picture(index, FINE)[:, :, :3] @ np.array([0.2126, 0.7152, 0.0722])
        cells = fine.reshape(SIDE, FINE // SIDE, SIDE, FINE // SIDE).transpose(0, 2, 1, 3).reshape(SIDE, SIDE, -1)
        spread = np.clip(np.rint(cells.std(axis=2) * 4.0), 0, 255).astype(np.uint8)
        return np.dstack([coarse, spread]).tobytes()


def matrix(tree):
    p, q, s = tree["m_LocalPosition"], tree["m_LocalRotation"], tree["m_LocalScale"]
    x, y, z, w = q["x"], q["y"], q["z"], q["w"]
    turn = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    result = np.eye(4)
    result[:3, :3] = turn * [s["x"], s["y"], s["z"]]
    result[:3, 3] = [p["x"], p["y"], p["z"]]
    return result


def channel(mesh, data, index):
    info = mesh["m_VertexData"]
    count, channels = info["m_VertexCount"], info["m_Channels"]
    wanted = channels[index]
    size = wanted["dimension"] & 15
    if not size or wanted["format"] >= len(FORMATS):
        return None
    strides = defaultdict(int)
    for each in channels:
        if each["dimension"] & 15 and each["format"] < 12:
            width = FORMATS[each["format"]][1] if each["format"] < 6 else [1, 1, 2, 2, 4, 4][each["format"] - 6]
            strides[each["stream"]] = max(strides[each["stream"]], each["offset"] + width * (each["dimension"] & 15))
    start = 0
    for stream in range(wanted["stream"]):
        start = (start + strides[stream] * count + 15) & ~15
    kind, width = FORMATS[wanted["format"]]
    view = np.ndarray((count, size), kind, data, start + wanted["offset"], (strides[wanted["stream"]], width))
    return view.astype(np.float64) / SCALES.get(wanted["format"], 1.0)


def usage(job):
    data, level = job
    game = Game(data, level)
    asset = game.files[level]
    names, places, filters, renderers = {}, {}, {}, {}
    for item in asset.objects.values():
        kind = item.type.name
        if kind == "GameObject":
            names[item.path_id] = item.read_typetree()
        elif kind in ("Transform", "RectTransform"):
            places[item.path_id] = item.read_typetree()
        elif kind in ("MeshFilter", "MeshRenderer"):
            tree = item.read_typetree()
            (filters if kind == "MeshFilter" else renderers)[tree["m_GameObject"]["m_PathID"]] = tree
    owners = {tree["m_GameObject"]["m_PathID"]: key for key, tree in places.items()}
    areas, labels = defaultdict(float), defaultdict(lambda: defaultdict(float))
    uses = {}
    for owner, renderer in renderers.items():
        if not renderer["m_Enabled"] or owner not in filters:
            continue
        world, place = np.eye(4), owners.get(owner)
        while place:
            world = matrix(places[place]) @ world
            place = places[place]["m_Father"]["m_PathID"]
        mesh, _ = game.read(asset, filters[owner]["m_Mesh"])
        if mesh is None or not mesh["m_VertexData"]["m_VertexCount"] or mesh["m_MeshCompression"]:
            continue
        vertices = game.stream(mesh["m_StreamData"], mesh["m_VertexData"]["m_DataSize"])
        points, uvs = channel(mesh, vertices, 0), channel(mesh, vertices, 4)
        if points is None:
            continue
        points = points[:, :3] @ world[:3, :3].T
        indices = np.frombuffer(bytes(mesh["m_IndexBuffer"]), "<u4" if mesh["m_IndexFormat"] else "<u2")
        first = renderer["m_StaticBatchInfo"]["firstSubMesh"] if renderer["m_StaticBatchInfo"]["subMeshCount"] else 0
        for number, pointer in enumerate(renderer["m_Materials"]):
            material, home = game.read(asset, pointer)
            part = first + number
            if material is None or part >= len(mesh["m_SubMeshes"]):
                continue
            saved = material["m_SavedProperties"]
            floats, whole = dict(saved["m_Floats"]), dict(saved["m_Ints"])
            if floats.get("_USE_TEX_ARRAY_ATLAS", 0) < 0.5:
                continue
            bound = dict(saved["m_TexEnvs"]).get("_BaseMap_Atlas")
            atlas = game.read(home, bound["m_Texture"])[0] if bound else None
            if atlas is None:
                continue
            chunk = mesh["m_SubMeshes"][part]
            begin = chunk["firstByte"] // indices.itemsize
            corners = indices[begin:begin + chunk["indexCount"]].astype(np.int64).reshape(-1, 3) + chunk["baseVertex"]
            sides = points[corners]
            area = np.linalg.norm(np.cross(sides[:, 1] - sides[:, 0], sides[:, 2] - sides[:, 0]), axis=1) / 2
            if floats.get("_BaseMap_AtlasSliceSource", 0) > 0.5 and uvs is not None and uvs.shape[1] > 2:
                slices = np.rint(uvs[corners[:, 0], 2]).astype(int)
            else:
                slices = np.full(len(area), int(floats.get("_BaseMap_AtlasSlice", whole.get("_BaseMap_AtlasSlice", 0))))
            tiles = bound["m_Scale"]["x"] * bound["m_Scale"]["y"]
            spread = np.zeros(len(area))
            if uvs is not None:
                flat = uvs[corners][:, :, :2]
                a, b = flat[:, 1] - flat[:, 0], flat[:, 2] - flat[:, 0]
                spread = np.abs(a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]) / 2 * abs(tiles)
            for index in np.unique(slices):
                chosen = slices == index
                key = (atlas["m_Name"], int(index))
                areas[key] += area[chosen].sum()
                uses[key] = uses.get(key, 0.0) + spread[chosen].sum()
                labels[key][material["m_Name"]] += area[chosen].sum()
    return level, {key: (area, uses[key], max(labels[key], key=labels[key].get)) for key, area in areas.items()}


def survey(data, out):
    out = Path(out)
    out.mkdir(parents=True, exist_ok=True)
    total = defaultdict(lambda: [0.0, 0.0, "", []])
    with ProcessPoolExecutor(4) as pool:
        for level, found in pool.map(usage, [(data, level) for level in LEVELS]):
            for key, (area, tiles, name) in found.items():
                entry = total[key]
                entry[0] += area
                entry[1] += tiles
                if not entry[2] or not name.startswith("UnityTemp"):
                    entry[2] = name
                entry[3].append(f"{LEVELS[level]} {area:.0f}")
    atlases = dict(Game(data).atlases())
    ranked = [(key, value) for key, value in sorted(total.items(), key=lambda item: -item[1][0]) if key[0] in atlases and atlases[key[0]].mips > 1]
    lines, tile, across, down = [], 180, 10, 6
    for page in range(0, min(len(ranked), 360), across * down):
        sheet = Image.new("RGB", (across * tile, down * (tile + 26)))
        draw = ImageDraw.Draw(sheet)
        for place, ((name, index), (area, tiles, label, where)) in enumerate(ranked[page:page + across * down]):
            x, y = place % across * tile, place // across * (tile + 26)
            picture = Image.fromarray(atlases[name].picture(index, 256)[::-1, :, :3].copy())
            sheet.paste(picture.resize((tile - 4, tile - 4)), (x, y))
            draw.text((x, y + tile - 4), f"#{page + place} {name[14:].split('x')[0]}{'S' if 'Shared' in name else 'A'} {index}\n{area:.0f} m2", fill="white")
        sheet.save(out / f"sheet{page // (across * down)}.jpg", quality=88)
    for rank, ((name, index), (area, tiles, label, where)) in enumerate(ranked):
        lines.append(f"{rank}\t{name}\t{index}\t{area:.0f} m2\t{(area / max(tiles, 1e-6)) ** 0.5:.2f} m per tile\t{label}\t{', '.join(where)}")
    (out / "slices.txt").write_text("\n".join(lines), encoding="utf-8")
    print(f"{len(ranked)} slices listed in {out}")


def write(data):
    atlases = dict(Game(data).atlases())
    lines = []
    for choice in json.loads(CHOICES.read_text(encoding="utf-8")):
        atlas = atlases[choice["array"]]
        parts = [choice["name"], choice["kind"], f"{choice.get('repeat', 1):g}", base64.b64encode(atlas.print(choice["slice"])).decode()]
        if "areas" in choice:
            mask = np.zeros((MASK, MASK), np.uint8)
            for kind, left, bottom, right, top in choice["areas"]:
                mask[round(bottom * MASK):round(top * MASK), round(left * MASK):round(right * MASK)] = KINDS.index(kind.split()[0]) + (UPRIGHT if kind.endswith(" up") else 0)
            parts.append(base64.b64encode(mask.tobytes()).decode())
        lines.append("\t".join(parts))
    TARGET.parent.mkdir(parents=True, exist_ok=True)
    TARGET.write_text("\n".join(lines) + "\n", encoding="ascii", newline="\n")
    print(f"Wrote {len(lines)} surfaces to {TARGET.relative_to(ROOT)}")


if __name__ == "__main__":
    if len(sys.argv) == 4 and sys.argv[1] == "survey":
        survey(sys.argv[2], sys.argv[3])
    elif len(sys.argv) == 3 and sys.argv[1] == "write":
        write(sys.argv[2])
    else:
        sys.exit(__doc__)
