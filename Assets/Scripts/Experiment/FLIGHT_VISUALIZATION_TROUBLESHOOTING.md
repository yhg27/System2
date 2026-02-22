# Flight Visualization – Potential Problems & Fixes

When "it doesn't work," check these in order.

---

## 1. Setup / scene

- **FlightDataVisualizer missing**  
  - **Symptom:** Console: `[LoadActualFlightButton] FlightDataVisualizer not found!` or button does nothing.  
  - **Fix:** Run **Flight Visualization → Setup Everything Automatically** from the Unity menu, or add an empty GameObject, add the `FlightDataVisualizer` script, and ensure the scene is saved.

- **Button / file browser not wired**  
  - **Symptom:** Button exists but nothing happens on click, or file list is empty.  
  - **Fix:** In the Inspector, assign **FlightDataVisualizer** and (if used) **FlightDataFileBrowser** on `LoadActualFlightButton`. For the file browser panel, assign **File List Parent** and (if used) **File Button Prefab** on `FlightDataFileBrowser`.

- **Wrong canvas**  
  - **Symptom:** File browser or panel doesn’t appear where you expect.  
  - **Fix:** Ensure the file browser panel is under the same Canvas as your wrist UI (e.g. WristUICanvas) and that the Canvas is active when you open the menu.

---

## 2. File path / where JSON is looked for

- **File not found**  
  - **Symptom:** Console: `[FlightDataVisualizer] Actual flight file not found: ...` or "No flight data files found."  
  - **Cause:** The code only looks under `Application.persistentDataPath` (and subfolders like `FlightData`, `ActualFlights`). On PC this is typically `%USERPROFILE%\AppData\LocalLow\<CompanyName>\<ProductName>`.  
  - **Fix:**  
    - Put the actual-flight JSON in one of those folders (e.g. `FlightData` or `ActualFlights`), or  
    - Set **Default Folder** on `LoadActualFlightButton` to a folder that exists and contains your JSON, or  
    - Use a flow that passes the full file path (e.g. from an input field or file browser that can point to any path).  
  - **Quest:** On device, `persistentDataPath` is the app’s data directory; put the JSON there (e.g. via ADB or your own download) so the file browser can list it.

- **File browser list empty**  
  - **Symptom:** File browser opens but shows no files.  
  - **Fix:** Create `FlightData` or `ActualFlights` under `Application.persistentDataPath`, drop a `.json` file there, then click Refresh (or reopen the browser). Check Console for any errors when refreshing.

---

## 3. JSON format (actual flight)

- **Wrong structure**  
  - **Symptom:** Console: `Failed to parse actual flight JSON` or `Error parsing simple format: ...` or "No valid trajectory points found."  
  - **Supported formats:**  
    1. **Simple:** Top-level array of points: `[{"x":1,"y":2,"z":3,"t":0}, ...]`.  
       - Field names must be **exactly** `x`, `y`, `z`, and `t` (or `time` as fallback).  
       - Case-sensitive; `"X"` or `"Time"` won’t match.  
    2. **Complex:** Object with a `trajectory` array:  
       `{"trajectory":[{"time":0,"position":{"x":1,"y":2,"z":3},"velocity":{...}}, ...], ...}`  
  - **Fix:** Align the collaborator’s JSON with one of these. If they use `"time"` instead of `"t"`, the code now accepts both. If they use another wrapper (e.g. `"path": [...]`), either change the JSON or add a small parser for that structure.

- **Empty or single point**  
  - **Symptom:** File loads but no red line.  
  - **Cause:** Red line is drawn only when there are **at least 2** trajectory points.  
  - **Fix:** Ensure the JSON contains at least two points in order.

- **Coordinates in different units or frame**  
  - **Symptom:** Red line appears but in wrong place (e.g. far away or scaled wrong).  
  - **Cause:** JSON might be in different units (e.g. cm vs m) or different axis convention.  
  - **Fix:** Apply scale/offset in code when building trajectory positions, or ask collaborator to export in Unity world space (meters, Y-up).

- **Loading trial JSON: use full path from `dronePlannedMovement`**  
  - **Symptom:** You click "Load flight path data" with a trial JSON and the red path is much shorter than the path you saw in the system, or load fails.  
  - **Cause:** The trial file stores the full planned path in **`dronePlannedMovement.samples`** (start → all waypoints → end, sampled every 0.1 m). Previously, the loader only looked for root-level `trajectory` or root-level `samples`, so it never used `dronePlannedMovement` when loading a full trial file.  
  - **Fix:** The loader now supports full trial JSON: if `trajectory` and root `samples` are empty, it uses **`dronePlannedMovement.samples`**. Load the **full trial JSON** (the file saved when you Submit a trial); you should see the full path. If you only pasted a few waypoint coordinates into a custom JSON, that will still be short—use the full trial file or the output of `scripts/extract_drone_planned_movement.py` (which writes root-level `samples`).

---

## 3b. How `dronePlannedMovement` is collected (why it should be the full path)

- **When:** Built at **trial submit** in `ExperimentDataManager.BuildDronePlannedMovement()`.
- **Source:** All **active segments** (`_segments` where `wasBlocked == false`): Start → waypoint 1 → … → last waypoint → **End**. The segment to the End point is added in `CreateEndSegment()` when you click **Submit**.
- **Sampling:** Each segment is sampled every **0.1 m** along the line (linear interpolation between segment `fromPos` and `toPos`), so you get a dense list of positions from start to end.
- **If the path was shorter:** (1) Only one segment was in the JSON (e.g. only last waypoint→End) because path mode never reported the other segments to ExperimentDataManager — **fixed by backfilling**: at Submit we now rebuild all segments from the completed route so the full path is saved. (2) You loaded a file that didn’t contain the full `dronePlannedMovement`. (3) Trial was saved without submitting (no End segment).

- **Path goes in a different direction / wrong place:** If the JSON had only one segment, the red line is that single segment (e.g. waypoint 4→End) in world coordinates. With **origin at start point** enabled, the first trajectory point is drawn at the scene’s start; if the saved path doesn’t start at the scene start (because only the last segment was saved), the line will appear in the wrong place/direction. After the backfill fix, the full path (Start→…→End) is saved and should match the scene. If you still see offset, adjust **Actual Path Offset** on `FlightDataVisualizer` in the Inspector.

- **`droneFlight.success: false` in JSON even though the drone flew:** Success is set to `true` when the drone **completes** the full route (`OnDroneFlightCompleted`). If you clicked **Submit** before the drone finished, the callback never ran so the JSON had `success: false`. This is **fixed**: if the drone was **started** this trial (`OnDroneFlightStarted` was called) but you submitted before it completed, we now set `success: true` when saving.

---

## 3c. Pink/red line much thicker than cyan, or only a short segment visible

- **Pink line much bigger (thicker) than cyan**
  - **Cause:** **Actual Path Line Width** is set to a value larger than **Path Line Width** in the Inspector.
  - **Fix:** Set **Actual Path Line Width** to **0** so it uses the same width as the planned path. If you want pink slightly thinner, set a value smaller than Path Line Width.

- **Only a short segment of the path is visible (not the full path)**
  - **What to check in Console (logcat on Quest):**
    - `[FlightDataVisualizer] Parsed trial JSON dronePlannedMovement (array): N trajectory points` — **N** should be large (hundreds) for a full path. If N is 0 or very small, the trial parse failed.
    - `[FlightDataVisualizer] Rendered actual path: N points` and `World bounds: min=(...) max=(...)` — if N is small, the loader got few points; if N is large but the path still looks short, check **Assume Actual Path Is Model Local** and **Pathway Origin**.
  - **Fix:** Load the trial JSON so the loader uses `dronePlannedMovement.samples`. Enable **Assume Actual Path Is Model Local** and set **Pathway Origin** to the model root if the path was saved in model-local coordinates.

---

## 4. Lines not visible (red / cyan)

- **URP and default shader**  
  - **Symptom:** No errors but planned (cyan) or actual (red) path doesn’t show.  
  - **Cause:** Project uses **Universal Render Pipeline (URP)**. The fallback material uses `Shader.Find("Sprites/Default")`, which may be missing or wrong in URP, so the line can be invisible.  
  - **Fix:** The code now tries URP shaders as fallback (`Universal Render Pipeline/Unlit` etc.). If lines still don’t show, assign **Planned Path Material** and **Actual Path Material** on `FlightDataVisualizer` in the Inspector to materials that use a URP shader (e.g. Unlit or Simple Lit) and a visible color.

- **Line width / scale**  
  - **Symptom:** Line exists but too thin or too small to see.  
  - **Fix:** Increase **Path Line Width** on `FlightDataVisualizer` (e.g. 0.05 → 0.1). Ensure scene scale is reasonable (e.g. 1 unit = 1 m).

- **Camera / layer**  
  - **Symptom:** Line is behind terrain or not drawn.  
  - **Fix:** Ensure the visualization parent object’s layer is visible to the main camera. Avoid moving the visualization parent far from the scene origin if you’re not adjusting for it.

---

## 5. Planned path (cyan) not showing

- **No completed route in session**  
  - **Symptom:** Only red line appears after loading actual flight; no cyan.  
  - **Cause:** Planned path is loaded from the **current session** (`FlightPathManager.CompletedRoute`). If the user hasn’t placed Start, End, and at least one waypoint and completed the path, there is no completed route.  
  - **Fix:** Complete a path in VR (Start → waypoints → End) so a completed route exists, then load the actual flight. Alternatively, load a planned path from a JSON file via `LoadPlannedPath(path)` if you have that export.

- **FlightPathManager / PointPlacementManager missing**  
  - **Symptom:** Console: `Cannot load planned path: FlightPathManager or PointPlacementManager not found`.  
  - **Fix:** Use the scene that already has path planning (e.g. the one with wrist menu and path mode). Don’t remove `FlightPathManager` or `PointPlacementManager`.

- **pathMetrics null**  
  - **Symptom:** NullReferenceException when drawing waypoint markers.  
  - **Fix:** Code now guards `pathMetrics` before use. If you still see this, ensure a completed route exists so `pathMetrics` is set when building planned path from session.

---

## 6. Quick checklist

| Check | What to do |
|-------|------------|
| Visualizer in scene | Hierarchy has an object with `FlightDataVisualizer` (e.g. from auto-setup). |
| Button target | `LoadActualFlightButton` has **Visualizer** assigned (or leave empty to auto-find). |
| File location | JSON is under `persistentDataPath` or in **Default Folder** (or path is passed in). |
| JSON format | Array `[{x,y,z,t}, ...]` or object with `trajectory` array; ≥2 points. |
| Visibility | Assign URP materials if lines don’t show; increase **Path Line Width** if needed. |
| Planned path | Complete a path in the session (Start → waypoints → End) before comparing. |

---

## 7. Runtime error capture and execution log

The visualizer captures and logs execution errors at each step:
- **Console**: Steps and errors logged with `[FlightDataVisualizer]`. Watch Console when loading.
- **Status text**: Errors appear in Load button status (if `_statusText` assigned).
- **LastLoadResult**: After `LoadActualFlight(path)`, check `LastLoadResult.success` and `LastLoadResult.message`.
- **Dump Execution Log**: Right-click `FlightDataVisualizer` in Inspector, choose **Dump Execution Log**.

---

## 8. Console messages that indicate success

- `[FlightDataVisualizer] SUCCESS: Loaded N trajectory points`
- `[FlightDataVisualizer] Rendered actual path: N points, color: RED`

If you see these but still don’t see the red line, the issue is almost certainly **materials/shader** (section 4) or **camera/layer/scale** (section 4).
