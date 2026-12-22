"""Render MagicaVoxel OBJ triangles with an orthographic camera for the Unity HUD."""
from pathlib import Path
from zipfile import ZipFile
from io import BytesIO
import sys
import numpy as np
from PIL import Image

OUT = Path(__file__).resolve().parents[1] / "Assets/Resources/Turrets"
SIZE = 192


def render(pack, index):
    base = f"Turrets/Turret(Tower_Defens)-{index}"
    palette = Image.open(BytesIO(pack.read(base + ".png"))).convert("RGB")
    vertices, colors, faces = [], [], []
    for line in pack.read(base + ".obj").decode().splitlines():
        fields = line.split()
        if not fields:
            continue
        if fields[0] == "v":
            vertices.append(list(map(float, fields[1:4])))
        elif fields[0] == "vt":
            colors.append(palette.getpixel((int(float(fields[1])*palette.width), 0)))
        elif fields[0] == "f":
            faces.append([tuple(int(i)-1 for i in f.split("/")) for f in fields[1:]])

    points = np.array(vertices)
    points -= (points.max(0)+points.min(0))/2
    right = np.array([.8, 0, -.6])
    eye = np.array([.48, .6, .64])
    projected = points @ np.stack([right, np.cross(right, eye), eye]).T
    projected[:, :2] *= (SIZE-8)/np.ptp(projected[:, :2], axis=0).max()
    projected[:, :2] += SIZE/2 - (projected[:, :2].max(0)+projected[:, :2].min(0))/2
    depth = np.full((SIZE, SIZE), -np.inf)
    pixels = np.zeros((SIZE, SIZE, 4), dtype=np.uint8)
    for face in faces:
        ids = [f[0] for f in face]
        a, b, c = points[ids]
        normal = np.abs(np.cross(b-a, c-a))
        shade = [.74, 1.12, .93][normal.argmax()]
        rgb = np.minimum(255, np.array(colors[face[0][1]])*shade)
        triangle = projected[ids]
        x0, y0, _ = triangle.min(0).astype(int)
        x1, y1, _ = triangle.max(0).astype(int)
        y, x = np.mgrid[y0:y1+1, x0:x1+1]
        a, b, c = triangle
        u, v = b-a, c-a
        det = u[0]*v[1]-u[1]*v[0]
        if abs(det) < 1e-9:
            continue
        dx, dy = x+.5-a[0], y+.5-a[1]
        s = (dx*v[1]-dy*v[0])/det
        t = (dy*u[0]-dx*u[1])/det
        z = a[2]+s*u[2]+t*v[2]
        visible = (s >= -1e-8) & (t >= -1e-8) & (s+t <= 1.00000001) & (z > depth[y,x])
        where = y[visible], x[visible]
        depth[where] = z[visible]
        pixels[where] = [*rgb, 255]
    Image.fromarray(pixels).save(OUT / f"T{index}.png")


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    with ZipFile(sys.argv[1]) as archive:
        for number in range(9):
            render(archive, number)
