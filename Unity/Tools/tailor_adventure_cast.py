"""Tailor the three Adventure meshes from 042687d without re-exporting their rigs.
Usage from repo root: python Unity/Tools/tailor_adventure_cast.py <original GLB folder>
The build consumes only the checked-in GLBs. Requires NumPy and SciPy offline.
"""
import hashlib
import json
from pathlib import Path
import struct
import sys
import numpy as np

EXPECTED = {
    "Joanna": "30ab68b660cb235dd80a7d5732e2700ba6a85ecc5f4a49dc51d0b1b198a97a9e",
    "Piotr": "7c54f4b803d1326c72b26ed6870c34fc0f8f91f9b9b8708a297afe1ed0c46712",
    "Kluska": "8816aa9fd064daa44583591dc65154692615aa6c85018ed83578ef61fa9b8767",
}


def fade(a, b, x):
    t = np.clip((x-a)/(b-a), 0, 1)
    return t*t*(3-2*t)


def fit(p, name):
    x, y, z = p.T
    result = p.copy()
    k = np.arange(len(p))
    if name == "Joanna":
        # Narrow the bodice with the attached lapels, buttons and underlying
        # shirt in one field. Fade before the hands, scarf and knees.
        trunk = fade(.59, .82, y)*fade(1.31, 1.14, y)*fade(.35, .19, abs(x))
        dart = np.exp(-((y-1.012)/.102)**2)
        result[:, 0] *= 1-trunk*(.095+.046*dart)
        result[:, 2] = -.01+(z+.01)*(1-trunk*(.084+.047*dart))
        # Two open 5x11 panels. Ease the abrupt hip-to-knee flare and
        # retain more room at the forward edge when the thigh swings.
        tail = (k >= 15887) & (k < 15997)
        row = ((k[tail]-15887) % 55)//11
        result[tail, 0] = x[tail]*np.take([.874, .931, .948, .85, .948], row)
        result[tail, 2] = -.012+(z[tail]+.012)*np.take([.94, .94, 1.01, .79, .817], row)
        belt = (k >= 15997) & (k < 16041)
        result[belt, 0] = x[belt]*.932
        result[belt, 2] = z[belt]*.917
        result[16085:, 2] = z[16085:]*.917
    elif name == "Piotr":
        # Bring in the shirt above the belt, retaining the breadth of the
        # shoulder line and a small fold where the fabric tucks into trousers.
        trunk = fade(.89, 1.04, y)*fade(1.46, 1.34, y)*fade(.262, .185, abs(x))
        chest = fade(1.12, 1.345, y)
        result[:, 0] *= 1+trunk*(.088*chest-.061)
        result[:, 2] += (z+.018)*trunk*(.089*chest-.052)
        result[:, 2] += .0035*trunk*np.sin(90*y+14*x)*fade(.13, .06, abs(x))*fade(1.17, 1.07, y)
    else:
        # More tuck behind the rib cage, softer ear tips. Protect the eye
        # inserts, nose, feet and tail anchors in the reference model.
        ribs = fade(-.26, -.095, z)*fade(.19, .035, z)*fade(.21, .29, y)
        result[:, 1] += .013*ribs*fade(.43, .30, y)
        result[:, 0] *= 1-.042*ribs
        ear = fade(.53, .61, y)*fade(.715, .68, y)*fade(.21, .28, z)*fade(.4, .36, z)
        tip = np.maximum(0, abs(x)-.085)*ear
        result[:, 1] -= tip*(.41+.12*np.sign(x))
        result[:, 2] += .22*tip
    return result


def close_seams(vertices, normals, triangles, name):
    """Match mutually closest, oppositely wound open edges. Never merge
    indices, UVs, hard creases, the two tails or locked extremities."""
    from scipy.spatial import cKDTree
    count = 15887 if name == "Joanna" else len(vertices)
    pts, inverse = np.unique(vertices[:count], axis=0, return_inverse=True)
    faces = inverse[triangles[(triangles < count).all(axis=1)]]
    x, y, z = pts.T
    if name == "Joanna":
        movable = (y > .602) & (y < 1.295) & (abs(x) < .335)
    elif name == "Kluska":
        movable = (y > .23) & (y < .485) & (abs(z) < .21)
    else:
        movable = (y > .54) & (y < 1.41) & (abs(x) < .32)
    edges = np.vstack([faces[:, [0, 1]], faces[:, [1, 2]], faces[:, [2, 0]]])
    _, ix, counts = np.unique(np.sort(edges, axis=1), axis=0, return_index=True, return_counts=True)
    edges = edges[ix[counts == 1]]
    edges = edges[movable[edges].all(axis=1)]
    pairs = pts[edges].astype(float)
    dist, match = cKDTree(pairs.reshape(-1, 6)).query(pairs[:, ::-1].reshape(-1, 6))
    v = pairs[:, 1]-pairs[:, 0]
    unit = v/np.maximum(np.linalg.norm(v, axis=1)[:, None], 1e-10)
    # Protect short folds even where they meet within the search radius.
    use = (match[match] == np.arange(len(edges))) & (dist < .017) & ((unit*unit[match]).sum(1) < -.89)
    roots = np.arange(len(pts))
    for a, b in zip(edges[use, 0], edges[match[use], 1]):
        if roots[a] != roots[b]:
            roots[roots == roots[b]] = roots[a]
    def average(data):
        sums = np.zeros_like(data, dtype=float)
        np.add.at(sums, roots, data)
        return sums[roots]/np.bincount(roots)[roots, None]
    fitted = average(pts)
    def area(data):
        a, b, c = data[faces].astype(float).transpose(1, 0, 2)
        return np.cross(b-a, c-a)
    old = area(pts)
    # Reject the entire affected group on any fold-over or collapsed face.
    for _ in range(len(edges)+1):
        new = area(fitted)
        reject = ((new*old).sum(1) < .34*(old*old).sum(1))
        far = np.linalg.norm(fitted-pts, axis=1) > .009
        if not (reject.any() or far.any()):
            break
        far[faces[reject]] = True
        bad = np.isin(roots, roots[far])
        fitted[bad] = pts[bad]
        roots[bad] = np.where(bad)[0]
    else:
        raise ValueError(f"{name} has unresolved edge groups")
    attached = roots[inverse]
    changed = np.any(pts[inverse] != fitted[inverse], axis=1)
    vertices[:count] = fitted[inverse]
    # Keep authored hard edges. Blend only compatible split normals.
    sums = np.zeros_like(pts, dtype=float)
    np.add.at(sums, attached, normals[:count])
    direction = sums[attached]/np.maximum(np.linalg.norm(sums[attached], axis=1)[:, None], 1e-9)
    soft = changed & ((direction*normals[:count]).sum(1) > .82)
    normals[:count][soft] = direction[soft]
    print(name, int(changed.sum()), "seam vertices realigned")


def tailor(source, name):
    raw = bytearray((source/(name+".glb")).read_bytes())
    if hashlib.sha256(raw).hexdigest() != EXPECTED[name]:
        raise ValueError(f"{name} requires unmodified 042687d input")
    size = struct.unpack_from("<I", raw, 12)[0]
    doc = json.loads(raw[20:20+size])

    def view(index, dtype, width):
        acc = doc["accessors"][index]
        buf = doc["bufferViews"][acc["bufferView"]]
        start = 28+size+buf.get("byteOffset", 0)+acc.get("byteOffset", 0)
        return np.frombuffer(raw, dtype, acc["count"]*width, start).reshape(-1, width)

    vertices, normals = view(0, "<f4", 3), view(1, "<f4", 3)
    triangles = view(5, "<u2", 1).reshape(-1, 3)
    before = vertices.astype(float)
    after = fit(before, name)
    # Transport authored normals through the inverse transpose of the local
    # deformation. Recompute the curved tails from their actual new panels.
    eps = 1e-5
    jac = np.stack([(fit(before+d, name)-fit(before-d, name))/(2*eps) for d in np.eye(3)*eps], axis=2)
    assert np.min(np.linalg.det(jac)) > .45
    change = np.linalg.norm(after-before, axis=1) > 1e-7
    ns = np.linalg.solve(jac[change].transpose(0, 2, 1), normals[change, :, None])[:, :, 0]
    normals[change] = ns/np.linalg.norm(ns, axis=1)[:, None]
    vertices[change] = after[change]
    if name == "Joanna":
        faces = triangles[((triangles >= 15887) & (triangles < 15997)).all(1)]
        a, b, c = after[faces].transpose(1, 0, 2)
        area = np.cross(b-a, c-a)
        n = np.zeros((110, 3))
        for col in faces.T:
            np.add.at(n, col-15887, area)
        normals[15887:15997] = n/np.linalg.norm(n, axis=1)[:, None]
        assert .46 < np.ptp(vertices[15931:15997, 0][np.isclose(vertices[15931:15997, 1], .555)]) < .47
        assert .30 < np.ptp(vertices[15997:16041, 0]) < .32
    close_seams(vertices, normals, triangles, name)
    assert np.isfinite(vertices).all() and np.allclose(np.linalg.norm(normals, axis=1), 1, atol=.002)
    for axis, key in [(np.min, "min"), (np.max, "max")]:
        doc["accessors"][0][key] = axis(vertices, axis=0).tolist()
    # The old Z bounds included the flared tails. Keep the binary chunks intact.
    header = json.dumps(doc, separators=(",", ":"), ensure_ascii=False).encode()
    header += b" "*(-len(header) % 4)
    data = raw[20+size:]
    raw = struct.pack("<4sIIII", b"glTF", 2, 20+len(header)+len(data), len(header), 0x4e4f534a)+header+data
    print(name, int(change.sum()), "vertices fitted")
    return raw


if __name__ == "__main__":
    assets = {name: tailor(Path(sys.argv[1]), name) for name in EXPECTED}
    for name, data in assets.items():
        Path("Unity/Assets/Resources/AdventureCC0", name+".glb").write_bytes(data)
