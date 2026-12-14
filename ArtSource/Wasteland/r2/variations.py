"""Small, paired experiments. No eval, file edits or Cartesian product."""
import math


def pairs(assignments):
    columns = {}
    for arg in assignments:
        name, _, values = arg.partition('=')
        if not name.isidentifier() or name in columns:
            raise ValueError(f'expected a unique control name in {arg!r}')
        try:
            numbers = [float(value) for value in values.split(',')]
        except ValueError:
            raise ValueError(f'expected {name}=number[,number,...]') from None
        if len(numbers) > 3 or not all(map(math.isfinite, numbers)):
            raise ValueError('use up to three finite values per control')
        columns[name] = numbers
    count = max(map(len, columns.values()), default=1)
    if any(len(v) not in (1, count) for v in columns.values()):
        raise ValueError('pair equal-length lists or supply one value to share')
    return [{k: v[i % len(v)] for k, v in columns.items()} for i in range(count)]


def apply(design, values):
    for name, value in values.items():
        if name not in design:
            raise ValueError(f'unknown {name}, available controls: {", ".join(design) or "none"}')
        kind = type(design[name])
        if kind not in (float, int) or (kind is int and not value.is_integer()):
            raise ValueError(f'{name} needs a numeric control of type {kind.__name__}')
        design[name] = kind(value)
