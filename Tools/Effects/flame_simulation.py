"""Simulates a campfire in Blender and saves its flame grids.

Run: blender -b --factory-startup -P Tools/Effects/flame_simulation.py -- <work folder>
"""

import glob
import sys

import bpy
import numpy as np
import openvdb

FRAMES = 92
RESOLUTION = 160
SIZE = (1.5, 1.5, 2.4)
WIDTH = 100
BURNERS = [
    ((0, 0), 0.17, 0.5, 1.25), ((-0.2, 0.05), 0.11, 0.42, 1.1), ((0.19, -0.06), 0.12, 0.45, 1.15), ((0.05, 0.19), 0.1, 0.4, 1.0),
    ((-0.07, -0.19), 0.09, 0.4, 1.0), ((0.3, 0.1), 0.05, 0.35, 0.9), ((-0.31, -0.08), 0.05, 0.35, 0.9),
]


def add_domain(folder):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, SIZE[2] / 2))
    domain = bpy.context.object
    domain.scale = SIZE
    bpy.ops.object.transform_apply(location=False, scale=True)
    modifier = domain.modifiers.new("fluid", "FLUID")
    modifier.fluid_type = "DOMAIN"
    settings = modifier.domain_settings
    settings.domain_type = "GAS"
    settings.resolution_max = RESOLUTION
    settings.cache_directory = folder
    settings.cache_type = "ALL"
    settings.cache_frame_start = 1
    settings.cache_frame_end = FRAMES
    settings.use_adaptive_domain = False
    settings.vorticity = 0.25
    settings.alpha = 0.6
    settings.beta = 2.0
    settings.burning_rate = 0.85
    settings.flame_smoke = 0.6
    settings.flame_vorticity = 0.55
    settings.flame_max_temp = 2.6
    settings.flame_ignition = 1.4
    settings.use_dissolve_smoke = True
    settings.dissolve_speed = 22
    for side in ("front", "back", "left", "right", "top", "bottom"):
        setattr(settings, f"use_collision_border_{side}", False)
    return domain


def add_burner(index, place, radius, speed, fuel):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=radius, location=(*place, 0.16))
    burner = bpy.context.object
    burner.scale = (1, 1, 0.5)
    modifier = burner.modifiers.new("fluid", "FLUID")
    modifier.fluid_type = "FLOW"
    settings = modifier.flow_settings
    settings.flow_type = "FIRE"
    settings.flow_behavior = "INFLOW"
    settings.fuel_amount = fuel
    settings.temperature = 1.5
    settings.use_initial_velocity = True
    settings.velocity_coord[2] = speed
    texture = bpy.data.textures.new(f"noise {index}", "CLOUDS")
    texture.noise_scale = 0.13
    texture.contrast = 1.6
    settings.use_texture = True
    settings.noise_texture = texture
    settings.texture_size = 0.5
    settings.texture_offset = index * 3
    settings.keyframe_insert("texture_offset", frame=1)
    settings.texture_offset = index * 3 + FRAMES / 7
    settings.keyframe_insert("texture_offset", frame=FRAMES)


def collect(folder):
    frames = []
    for path in sorted(glob.glob(f"{folder}/data/fluid_data_*.vdb")):
        grid = np.zeros((WIDTH, WIDTH, RESOLUTION), np.float32)
        openvdb.read(path, "flame").copyToArray(grid)
        frames.append(grid.sum(1))
    np.save(f"{folder}/flame.npy", np.stack(frames))


def main():
    folder = sys.argv[sys.argv.index("--") + 1]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.frame_start, scene.frame_end, scene.render.fps = 1, FRAMES, 30
    domain = add_domain(folder)
    for index, burner in enumerate(BURNERS):
        add_burner(index, *burner)
    bpy.ops.wm.save_as_mainfile(filepath=f"{folder}/flame.blend")
    bpy.context.view_layer.objects.active = domain
    domain.select_set(True)
    bpy.ops.fluid.bake_all()
    collect(folder)


main()
