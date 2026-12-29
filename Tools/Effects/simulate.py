"""Simulates the campfire or the smoke column in Blender and saves its grid for fire.py and smoke.py.

Run: blender -b --factory-startup -P Tools/Effects/simulate.py -- fire|plume <work folder>
"""

import glob
import math
import sys
from dataclasses import dataclass, field

import bpy
import numpy as np
import openvdb


@dataclass(frozen=True)
class Scene:
    grid: str
    resolution: int
    frames: int
    rate: int
    width: float
    height: float
    ground: bool
    settings: dict = field(default_factory=dict)


SCENES = {
    "fire": Scene("flame", 144, 116, 30, 1.3, 2.2, True, dict(
        vorticity=0.5, alpha=0.3, beta=2.2, burning_rate=0.45, flame_smoke=0.4, flame_vorticity=0.6,
        flame_max_temp=3.0, flame_ignition=1.3, use_dissolve_smoke=True, dissolve_speed=26)),
    "plume": Scene("density", 128, 150, 24, 1.3, 2.6, False, dict(vorticity=0.18, alpha=0.6, beta=0.9, time_scale=0.9)),
}


def add_domain(scene, folder):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, scene.height / 2))
    domain = bpy.context.object
    domain.scale = (scene.width, scene.width, scene.height)
    bpy.ops.object.transform_apply(location=False, scale=True)
    modifier = domain.modifiers.new("fluid", "FLUID")
    modifier.fluid_type = "DOMAIN"
    settings = modifier.domain_settings
    settings.domain_type = "GAS"
    settings.resolution_max = scene.resolution
    settings.cache_directory = f"{folder}/cache"
    settings.cache_type = "ALL"
    settings.cache_frame_start = 1
    settings.cache_frame_end = scene.frames
    settings.use_adaptive_domain = False
    for name, value in scene.settings.items():
        setattr(settings, name, value)
    for side in ("front", "back", "left", "right", "top", "bottom"):
        setattr(settings, f"use_collision_border_{side}", side == "bottom" and scene.ground)
    return domain


def add_source(kind, radius, place, flatness, scene, speed, grain, contrast, drift):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=radius, location=place)
    source = bpy.context.object
    source.scale = (1, 1, flatness)
    modifier = source.modifiers.new("fluid", "FLUID")
    modifier.fluid_type = "FLOW"
    settings = modifier.flow_settings
    settings.flow_type = kind
    settings.flow_behavior = "INFLOW"
    settings.use_initial_velocity = True
    settings.velocity_coord[2] = speed
    texture = bpy.data.textures.new("noise", "CLOUDS")
    texture.noise_scale = grain
    texture.contrast = contrast
    settings.use_texture = True
    settings.noise_texture = texture
    settings.texture_size = 1
    settings.texture_offset = 0
    settings.keyframe_insert("texture_offset", frame=1)
    settings.texture_offset = drift * scene.frames / scene.rate
    settings.keyframe_insert("texture_offset", frame=scene.frames)
    return settings, texture


def add_fire(scene):
    settings, texture = add_source("FIRE", 0.3, (0, 0, 0.1), 0.32, scene, 0.35, 0.2, 2.2, 1.2)
    settings.fuel_amount = 1.6
    settings.temperature = 1.5
    settings.surface_distance = 0.6
    texture.intensity = 0.95
    texture.noise_depth = 2
    for index in range(5):
        add_log(index * 2 * math.pi / 5 + 0.3)


def add_log(angle):
    bpy.ops.mesh.primitive_cylinder_add(radius=0.05, depth=0.62, location=(0.17 * math.cos(angle), 0.17 * math.sin(angle), 0.2))
    log = bpy.context.object
    log.rotation_euler = (0, -math.radians(42), angle)
    modifier = log.modifiers.new("fluid", "FLUID")
    modifier.fluid_type = "EFFECTOR"
    modifier.effector_settings.surface_distance = 0.3


def add_plume(scene):
    settings, _ = add_source("SMOKE", 0.1, (0, 0, 0.12), 0.5, scene, 0.5, 0.12, 1.8, 1.1)
    settings.density = 1
    settings.temperature = 1


def collect(scene, folder):
    across = math.ceil(scene.resolution * scene.width / scene.height)
    frames = []
    for path in sorted(glob.glob(f"{folder}/cache/data/fluid_data_*.vdb")):
        grid = np.zeros((across, across, scene.resolution), np.float32)
        openvdb.read(path, scene.grid).copyToArray(grid)
        frames.append(grid.astype(np.float16))
    np.save(f"{folder}/{scene.grid}.npy", np.stack(frames))


def main():
    name, folder = sys.argv[sys.argv.index("--") + 1:]
    scene = SCENES[name]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    stage = bpy.context.scene
    stage.frame_start, stage.frame_end, stage.render.fps = 1, scene.frames, scene.rate
    domain = add_domain(scene, folder)
    {"fire": add_fire, "plume": add_plume}[name](scene)
    bpy.ops.wm.save_as_mainfile(filepath=f"{folder}/{name}.blend")
    bpy.context.view_layer.objects.active = domain
    domain.select_set(True)
    bpy.ops.fluid.bake_all()
    collect(scene, folder)


main()
