"""Render the app's original, offline Redmi Buds 6 Play animation atlas.

Run with Python, NumPy and Pillow. No third-party image files are needed.
"""

import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image


SIZE = 256
FRAMES = 36
COLUMNS = 6


def unit(vector):
    return vector / np.linalg.norm(vector, axis=-1, keepdims=True)


def rounded_box(point, half_size, radius):
    gap = np.abs(point) - np.asarray(half_size, dtype=np.float32) + radius
    return np.linalg.norm(np.maximum(gap, 0), axis=1) + np.minimum(gap.max(axis=1), 0) - radius


def ellipsoid(point, radii):
    return (np.linalg.norm(point / radii, axis=1) - 1) * min(radii)


def blend(first, second, radius):
    share = np.clip(0.5 + (second - first) / (2 * radius), 0, 1)
    return second * (1 - share) + first * share - radius * share * (1 - share)


def scene(point, angle):
    x, y, z = point.T
    body = rounded_box(point - (0, -.33, 0), (1.13, .4, 1.08), .30)
    # The low, glossy charging wells sit inside the matte outer shell.
    tray = rounded_box(point - (0, .055, -.005), (1.071, .074, 1.03), .066)
    wells = np.minimum(
        ellipsoid(point - (-.50, .138, .197), (.438, .238, .57)),
        ellipsoid(point - (.50, .138, .197), (.438, .238, .57)),
    )
    tray = np.maximum(tray, -wells)
    body = np.maximum(body, -wells)

    sine, cosine = math.sin(angle), math.cos(angle)
    dy, dz = y - .105, z + .78
    lid_point = np.column_stack((x, cosine * dy - sine * dz, sine * dy + cosine * dz))
    lid_shell = rounded_box(lid_point - (0, .202, .77), (1.13, .237, 1.075), .222)
    inner = rounded_box(lid_point - (0, .005, .77), (1.002, .328, .943), .175)
    lid = np.maximum(lid_shell, -inner)

    # Each bud has a broad, tapered touch face and a separate inward silicone tip.
    u, v, w = (np.abs(x) - .492), y - .106, z - .187
    bud_point = np.column_stack((.95 * u + .31 * w, v, -.31 * u + .95 * w))
    bud_body = ellipsoid(bud_point, (.354, .222, .385))
    touch = rounded_box(bud_point - (.062, .043, .093), (.244, .145, .253), .118)
    bud = blend(bud_body, touch, .104)
    tip = ellipsoid(bud_point - (-.294, -.03, -.148), (.17, .122, .147))
    port = ellipsoid(bud_point - (.112, .137, .306), (.028, .021, .027))
    bud = np.maximum(bud, -port)

    # The shallow thumb recess and the single white status LED are on the front lip.
    recess = rounded_box(point - (0, .06, 1.068), (.46, .045, .042), .026)
    body = np.maximum(body, -recess)
    tray = np.maximum(tray, -recess)
    led = ellipsoid(point - (0, -.198, 1.073), (.024, .017, .017))
    distances = np.column_stack((body, tray, lid, bud, tip, led))
    return distances.min(axis=1), distances.argmin(axis=1)


def render(angle):
    # Slightly elevated, front-facing studio camera. The case remains planted as the lid rotates.
    camera = np.array([.08, 2.20, 6.9])
    forward = unit(np.array([0, .36, -.085]) - camera)
    right = unit(np.cross(forward, [0, 1, 0]))
    up = np.cross(right, forward)
    grid = (np.arange(SIZE) + .5 - SIZE / 2) * (3.66 / SIZE)
    u, v = np.meshgrid(grid, -grid)
    origins = (camera + u.ravel()[:, None] * right + v.ravel()[:, None] * up).astype(np.float32)
    travel = np.full(len(origins), 4.1, dtype=np.float32)
    active = np.arange(len(origins))
    hits = np.zeros(len(origins), dtype=bool)
    for _ in range(104):
        if not len(active):
            break
        distance, _ = scene(origins[active] + travel[active, None] * forward, angle)
        reached = distance < .001
        hits[active[reached]] = True
        travel[active] += distance * .87
        active = active[(~reached) & (travel[active] < 10.3)]

    pixels = np.zeros((len(origins), 4), dtype=np.uint8)
    where = origins[hits] + travel[hits, None] * forward
    _, materials = scene(where, angle)
    step = np.eye(3) * .0013
    normal = unit(np.column_stack([
        scene(where + axis, angle)[0] - scene(where - axis, angle)[0] for axis in step
    ]))
    key = unit(np.array([-.56, .81, .53]))
    rim = unit(np.array([.64, .31, -.68]))
    fill = unit(np.array([.39, .15, .92]))
    half = unit(key - forward)
    diffuse = np.maximum(normal @ key, 0)
    reflected = np.maximum(normal @ half, 0)
    gloss = np.choose(materials, [30, 25, 30, 42, 23, 25])
    shine = np.choose(materials, [16, 31, 22, 39, 3, 0])
    occlusion = np.ones(len(where))
    for space in (.045, .11, .22):
        nearby = scene(where + space * normal, angle)[0]
        occlusion -= np.clip((space - nearby) / space, 0, 1) * .12
    tone = np.choose(materials, [25, 23, 28, 29, 21, 190])
    value = tone + (39 * diffuse + 34 * np.maximum(normal @ rim, 0) +
                    14 * np.maximum(normal @ fill, 0) + reflected ** gloss * shine) * occlusion
    pixels[hits, :3] = np.clip(value[:, None] * [.97, .99, 1.04], 0, 255)
    pixels[hits, 3] = 255
    return Image.fromarray(pixels.reshape(SIZE, SIZE, 4))


def main():
    target = Path(__file__).resolve().parents[1] / "src/Companion/Artwork"
    if len(sys.argv) == 2:
        render(math.radians(108)).save(sys.argv[1])
        return
    target.mkdir(exist_ok=True)
    atlas = Image.new("RGBA", (COLUMNS * SIZE, math.ceil(FRAMES / COLUMNS) * SIZE))
    for index in range(FRAMES):
        progress = index / (FRAMES - 1)
        ease = progress * progress * (3 - 2 * progress)
        atlas.paste(render(math.radians(108 * ease)), (index % COLUMNS * SIZE, index // COLUMNS * SIZE))
    atlas.save(target / "Buds6PlayOpening.png", optimize=True)


if __name__ == "__main__":
    main()
