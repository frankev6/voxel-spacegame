# Drywake on Windows

## Play a Windows x64 ZIP you received

You only need the Windows build, a keyboard and a mouse. You can skip Unity, Git and Blender.

1. Right-click the **Windows player ZIP** in File Explorer and choose **Extract All**. GitHub’s **Download ZIP** contains project source.
2. Open the extracted `Drywake` folder and double-click **Drywake.exe**. Keep `Drywake_Data`, `UnityPlayer.dll`, `MonoBleedingEdge` and the other files together.
3. Look for the Diver standing above the vehicles in the Switchyard. Move with **WASD**, look with the mouse and drop down to **Keel**, the blue 4×4 with red guards.
4. Face the driver’s seat and press **F**. Drive through the arch, steer, switch camera with **V** and press **F** again to get out. Hold **Space** on foot to fire the jetpack.

That confirms the game rendered, accepted input and handled a seat change on this PC. A successful Windows build on another machine only confirms packaging.

To try the Convergence Lance, take **Splinter** through the right gate. Press **T** in open ground, aim with the mouse and tap **left click**. Press **T** again to recall the patrol. **G** then **3** repairs your ride. [Full controls and workshop guide](https://github.com/frankev6/voxel-spacegame#first-drive)

## Find the three expeditions

Hold **Tab** for bearings. **Crossing** starts over the high bridge in the west. Wait between the red bumpers for the moving street and brake once all four tyres are aboard. **Spillway** marks the bottom of a rising ramp. Follow the lamps up and turn right at the rim for the spiral. **Ribs** leads east through the bowl, then north under white arches.

Press **F** to get out. On foot, hold **Space** for short flights and release on a ledge to recharge. Tap **X** once to cut a surface. Leave build mode with **B** first if needed. Hold **Tab** on foot near an inscription to read it. Press **R** on foot to return home while keeping changes. **G**, **5**, **Enter** resets the whole playground.

## Pull and play in Unity

Close Unity before updating an existing copy. In PowerShell at the repository root, check `git status` first. For a clean checkout already on `main`, run the following and continue with step 2. If you have local edits, a different branch or a diverged history, keep that checkout and follow step 1 in another folder.

```powershell
git lfs install
git pull --ff-only origin main
git lfs pull --include="Assets/**"
```

A pull supplies the Unity project. The standalone ZIP is a separate handoff. No Blender installation or model export is needed.

1. Install Git for Windows with Git LFS. In PowerShell, start in a folder where you want the new project and run these commands one at a time.

   ```powershell
   git lfs install
   git clone --branch main https://github.com/frankev6/voxel-spacegame.git Drywake
   Set-Location Drywake
   git lfs pull
   ```

2. Install **Unity 6000.6.5f1** through Unity Hub and sign in. Add the cloned `Drywake` folder containing `Assets`, `Packages` and `ProjectSettings`. Let the first import and compilation finish.
3. Open `Assets/Game/Scenes/Drywake.unity`, press **Play** and click the Game view. The valley appears when Play starts. Try the same drive above.

**Optional checks.** Stop Play and open **Window → General → Test Runner → PlayMode**. Run `DrywakeBootTests` and `DrywakeWardenInputTests` for startup and controls. The separate Metal timing benchmark requires a Mac.

**Build your own copy.** After stopping Play, choose **Game → Drywake → Build Windows x64**. The output is `Builds/Unity/Windows/Drywake.exe`. To share, run `py -3 tools/package-windows.py` from the project root with Python 3.9 or newer. It creates `Builds/Unity/Drywake-Windows-x64.zip` and omits Unity’s debug and backup folders. Move an older ZIP first. If you want to play locally, simply open the built executable.

## If it won't open

- **Missing DLL or data folder** — Extract the complete Windows ZIP again into a fresh folder.
- **Missing art, fonts or a bake version error in Unity** — Close Unity. From the clone root, run `git lfs install` and `git lfs pull`. Check that `Assets/Game/App/Drywake/Art.bytes` is several megabytes. A tiny text file starting with `version https://git-lfs.github.com/spec/v1` means the download is incomplete. Resolve any Git LFS errors before reopening.
- **Crash, blank window or pink materials** — Before relaunching, copy the log. Paste `%USERPROFILE%\AppData\LocalLow\Koala Studios\Drywake` into File Explorer for `Player.log`. For Unity Editor use `%LOCALAPPDATA%\Unity\Editor\Editor.log`. Include the ZIP name or Git revision, GPU model, a screenshot if possible and the last step that worked.
