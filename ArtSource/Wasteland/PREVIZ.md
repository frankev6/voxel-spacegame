# Drywake internal modeling and preview spec

**WLD-031 · Design only.** The goal is a useful first image and a cheap revision. Keep the art in ordinary Python files in this directory. Use Blender’s Python environment and existing helpers today. The C++/Metal preview is an optional experiment.

## What the author needs to see

Keep this advice in the [drawing module](render.py) and [local guide](README.md). Include it in the preview command’s short help when implemented.

> **If the shape you need is missing, make the tool for it.** Write a local Python function, combine primitives or emit vertices and faces directly. Use Blender directly when that helps. Keep the design you intended. Share a helper when it saves work on another model.

Copy the closest working shot. Read just the helpers you need. Keep dimensions, colours, pose and seed together. Trying a new silhouette should take one file edit, with no C++ rebuild or part registration.

### Mix levels freely

In an existing Blender shot that has loaded [studio.py](r2/studio.py), this adds a triangular indicator to a stock hub. Change one argument to revise the mark. Both pieces inherit the same transform.

```python
from studio import accent, at, mesh, wheel

def marked_wheel(tip=0.026):
    with at((0, 0, 0.75)):
        wheel(detail=False)
        mesh([(0.313, -0.015, -0.012), (0.313, 0.015, -0.012),
              (0.313, 0, tip)], [(0, 1, 2)], accent)
```

- For a finished part, call the existing recipe. See [wheel and trim](r2/geometry.py) and [the custom rim](r2/garage_fleet.py).
- For a new shape, use [at, box, beam, rod and mesh](render.py). Keep `mesh(verts, faces, color, bevel=0)` available in the same scope, with local metres, Z up and zero-based polygon indices. Keep arbitrary surfaces alongside [voxel terrain](r2/strata.py). A wing membrane need not be a solid grid.
- For unusual modifiers, materials or lights, use `bpy` in the shot. The fast path may be approximate. If it drops a requested feature, say which one and use Blender for that view. Never silently omit geometry.

## Smallest useful change

1. **One recipe, two possible outputs.** Keep the existing Blender runner. For the first pilot add a switch to one working shot runner to send its evaluated geometry, camera and colours to the private C++ preview. Compile the renderer once when its source changes. Keep this optional so a checkout without the binary can still produce a Blender draft.
2. **Reuse work within a run.** Build the subject and stage once for related views. Change the camera or swap one fitting. If changing one plant is slow, keep the ground and surrounding growth separate from that plant before batching by material. Rebuild affected pieces and their dependents. When unsure, rebuild the scene. A fresh run must reproduce the edited view.
3. **Keep the response short.** Default to one small still. Print the output path, actual renderer and elapsed time. On failure show the relevant error and log path. Use the [preview budgets](../../docs/08-tools.md#preview-budgets). Check the lit Blender view when judging atmosphere, glow or finish.

Stop there. No separate editor, daemon, plugin system, saved scene format, Unity importer or new scheduling service. Keep the existing Blender GPU route on the 3060. The experimental C++ path has only been tested on Mac. Consider more native code only for measured, repeated work that still costs time after reuse.

## Check whether it helps the author

For the pilot, try the same fresh shape and one revision with both workflows. Start from equivalent files, model, reasoning effort, framing and quality. Count time and tokens for any new helper. Separate the one-time setup cost from each edit.

| Record once per route | Include |
|---|---|
| Time | Brief to first useful image, then revision request to inspected result. Include reading, coding, debugging, rendering and retries. |
| Tokens and difficulty | Record reported input tokens, the cached portion and output tokens. Mark missing counts unknown. Note extra files read, failed attempts, manual fixes and rebuilds. |
| Quality | Check proportions, joints, material separation and the intended light. Count any necessary fallback and rework. |

Keep a shortcut for the jobs where it saves overall time or tokens without making edits harder or degrading the decision. If a tiny shape change requires C++ work, simplify the Python side first. A short note in the existing task log is enough.
