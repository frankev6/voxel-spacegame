"""Drywake geometry in local metres, Z up. Metal and Unity consume the same polygons.

If the shape you need is missing, make the tool for it. Combine these helpers
or call mesh() directly. Keep the recipe in Python. See ../PREVIZ.md.
"""
from contextlib import contextmanager
from functools import lru_cache
from math import cos, sin, hypot, pi

import numpy as np


class V(np.ndarray):
    """A mutable 3-vector. Ordinary NumPy operators work on it."""
    def __new__(cls, xyz):
        return np.array(xyz, dtype=float).reshape(3).view(cls)

    x = property(lambda v: v[0], lambda v, x: v.__setitem__(0, x))
    y = property(lambda v: v[1], lambda v, y: v.__setitem__(1, y))
    z = property(lambda v: v[2], lambda v, z: v.__setitem__(2, z))

    @property
    def length(self):
        return hypot(*self)

    def normalize(self):
        length = self.length
        if length:
            self /= length

    def normalized(self):
        v = self.copy()
        v.normalize()
        return v

    def lerp(self, other, t):
        return self + (other-self)*t

    def cross(self, other):
        x,y,z = self
        a,b,c = other
        return V((y*c-z*b, z*a-x*c, x*b-y*a))

    def to_track_quat(self, track, up):
        # The shared spring and ring builders only need a rotation operator.
        if up != 'Y' or track not in ('Z','-Z'):
            raise ValueError('Use a Z or -Z track with Y up')
        return _basis(*self, self.length, track == '-Z')


def _basis(x,y,z,length, camera=False):
    """Point Z along a strut or -Z along the view. Keep Y as upright as possible."""
    if not length:
        return np.eye(3)
    k = (-1 if camera else 1)/length
    x,y,z = x*k,y*k,z*k
    h = hypot(x,y)
    if h < 1e-7:
        # Match the existing roll at a vertical axle.
        return np.diag([1 if camera or z < 0 else -1, z if camera else -1, z])
    a,b = x/h,y/h
    return np.array(((-b,-a*z,x),(a,-b*z,y),(0,h,z)))


class Euler(tuple):
    """Apply X, then Y, then Z, in radians."""
    def to_matrix(self):
        a,b,c = self
        x,y,z = cos(a),cos(b),cos(c)
        i,j,k = sin(a),sin(b),sin(c)
        return np.array(((z*y, z*j*i-k*x, z*j*x+k*i),
                         (k*y, k*j*i+z*x, k*j*x-z*i),
                         (-j, y*i, y*x)))


def emit(verts, faces, color, bevel):
    raise RuntimeError('Choose a geometry sink before drawing')


def reset():
    global _origin, _turn, _scale
    _origin, _turn, _scale = np.zeros(3), np.eye(3), 1.


reset()


def point(local):
    return (_origin + (_turn @ np.asarray(local))*_scale).view(V)


def rotation():
    return _turn.copy()


@contextmanager
def at(p=(0,0,0), rot=(0,0,0), scale=1):
    global _origin, _turn, _scale
    saved = _origin, _turn, _scale
    try:
        _origin = np.asarray(point(p))
        _turn = _turn @ Euler(rot).to_matrix()
        _scale *= scale
        yield
    finally:
        _origin, _turn, _scale = saved


def mesh(verts, faces, color, bevel=0):
    xyz = np.asarray(verts, dtype=float)
    emit((xyz @ _turn.T)*_scale + _origin, tuple(faces), color, bevel)


_corners = np.array([(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),
                     (-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)])*.5
_sides = ((3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7))


def box(p, size, color, edge=0, rot=None):
    verts = _corners * np.asarray(size)
    if rot is not None:
        verts = verts @ Euler(rot).to_matrix().T
    mesh(verts + np.asarray(p), _sides, color, edge)


def beam(a,b,w,c,h=None,edge=0):
    a,b = np.asarray(a),np.asarray(b)
    d = b-a
    length = hypot(*d)
    if length:
        verts = (_corners * (w,h or w,length)) @ _basis(*d,length).T
        mesh(verts + (a+b)*.5, _sides, c, edge)


@lru_cache(maxsize=48)
def _cylinder(n):
    if n < 3:
        raise ValueError('A rod needs at least three sides')
    t = np.arange(n)*(2*pi/n)
    faces = (tuple(reversed(range(n))), tuple(range(n,2*n)))
    faces += tuple((i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n))
    return np.column_stack((np.cos(t), np.sin(t))), faces


def rod(a,b,r,color,n=10,end=None):
    a,b = np.asarray(a),np.asarray(b)
    d = b-a
    length = hypot(*d)
    if length:
        circle,faces = _cylinder(n)
        radial = circle @ _basis(*d,length)[:,:2].T
        verts = np.concatenate((a+r*radial, b+(r if end is None else end)*radial))
        mesh(verts, faces, color)
