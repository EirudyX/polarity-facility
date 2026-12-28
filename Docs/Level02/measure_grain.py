"""Measure frame-to-frame variation at fixed points on the three inner-ring steel bands.

Run from the repository root with NumPy and OpenCV installed. Uses the original
960x540 SurfaceFilm JPG frames, before video encoding. No files are modified.
"""
from pathlib import Path

import cv2
import numpy as np


def measure(folder):
    # Sample inside each 4.5 degree sector, away from edge strips and seams.
    radii, angles = np.meshgrid(
        np.linspace(23.35, 26.65, 81),
        np.hstack([np.linspace(k + .5, k + 4, 51) for k in (18, 36, 54)]),
    )
    x = radii * np.sin(np.deg2rad(angles))
    z = radii * np.cos(np.deg2rad(angles))
    c, s = np.cos(np.deg2rad(11)), np.sin(np.deg2rad(11))
    frames = []
    for i in range(60):
        path = folder / f"{180 + i:03}.jpg"
        image = cv2.imdecode(np.fromfile(path, np.uint8), cv2.IMREAD_GRAYSCALE)
        if image is None or image.shape != (540, 960):
            raise ValueError(path)
        heading = np.deg2rad(15 + 50 * i / 59)
        dx, dz = x - 25 * np.sin(heading), z - 25 * np.cos(heading)
        # Invert Frame's orthographic camera at pitch 44, yaw -11, size 7.7.
        u = 479.5 + (c * dx + s * dz) * 270 / 7.7
        v = 269.5 - (-s * dx + c * dz) * np.sin(np.deg2rad(44)) * 270 / 7.7
        valid = (u > 10) & (u < 950) & (v > 10) & (v < 530) & (dx*dx + dz*dz > 16)
        values = cv2.remap(image, u.astype('f'), v.astype('f'), cv2.INTER_LINEAR)
        frames.append(np.where(valid, values.astype(float), np.nan))
    diff = np.abs(np.diff(frames, axis=0))
    print(folder, 'samples', np.isfinite(diff).sum(), 'mean', np.nanmean(diff),
          'p95', np.nanpercentile(diff, 95), 'gt10', np.sum(diff > 10))


if __name__ == "__main__":
    for name in ("slope-before", "surface"):
        measure(Path("Logs") / name)
