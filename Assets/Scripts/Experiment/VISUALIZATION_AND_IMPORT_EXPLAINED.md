# How Pathway Visualization Works (Planned vs Actual)

## Summary

- **Planned pathway** = what the user sent (waypoints + segments). Shown as **cyan**.
- **Actual pathway** = coordinates from the collaborator’s JSON (drone trajectory). Shown as **red**.
- They are **separate data** and **separate visuals**. Importing the actual-flight JSON **only** adds/updates the red path; it **never** deletes or overwrites the planned path or waypoints.

---

## 1. How the Two Pathways Are Visualized

### Planned pathway (what the user already sent)

- **Source**: Either the **current session** (from `FlightPathManager` / scene waypoints) or a planned-path JSON file.
- **What we store**: `_plannedPath` (start/end, waypoints, segments).
- **How we draw it**:
  - **Cyan line segments** between: Start → WP1 → WP2 → … → End.
  - **Waypoint markers**: small spheres at each planned waypoint (yellow), plus Start (white) and End (black).
- **Rendered by**: `RenderPlannedPath()` → creates/updates only objects in `_plannedPathLines` and `_waypointMarkers`.

So the “planned pathway” the user already sent is just this cyan line + markers. It is **not** re-read from the actual-flight JSON.

### Actual pathway (from collaborator’s JSON)

- **Source**: **Only** the actual-flight JSON file (e.g. `example_path1.json`) with trajectory points `[{x, y, z, t}, ...]`.
- **What we store**: `_actualFlight` (list of trajectory points).
- **How we draw it**:
  - **Red continuous line** through all trajectory points in order.
- **Rendered by**: `RenderActualPath()` → creates/updates only objects in `_actualPathLines`.

So the “actual pathway” is only the red line from the JSON; it does not replace or clear the planned path.

### Comparison on screen

- **Cyan** = planned path (user’s submitted route).
- **Red** = actual path (drone’s flown route).
- Both are visible at the same time so the user can compare them.

---

## 2. Why the Planned Path Is Not Lost When You Import Actual Data

We keep planned and actual in **separate variables** and **separate renderers**:

| What                | Stored in           | Drawn with              | When it changes                    |
|---------------------|---------------------|--------------------------|------------------------------------|
| Planned path        | `_plannedPath`      | `_plannedPathLines` + markers | When loading from session or planned JSON |
| Actual path        | `_actualFlight`     | `_actualPathLines`       | When you load actual-flight JSON   |

When you import the actual-flight JSON:

1. We **only**:
   - read the file,
   - parse it into `_actualFlight`,
   - call `RenderActualPath()`.
2. `RenderActualPath()` **only**:
   - clears **actual** path visuals (`ClearActualPath()` → only `_actualPathLines`),
   - then draws the **red** line from `_actualFlight`.
3. We **do not**:
   - clear `_plannedPath`,
   - clear `_plannedPathLines`,
   - clear waypoint markers,
   - or touch the scene’s waypoints/route.

So: **importing the actual pathway does not remove or overwrite the planned pathway or the waypoints the user already sent.**

---

## 3. Step-by-Step Flow (No Loss of Planned Path)

1. **User plans and submits**
   - User places waypoints and submits.
   - Planned path is either:
     - taken from the **current session** (e.g. `LoadPlannedPathFromCurrentSession()`), or
     - loaded from a **planned-path JSON** (e.g. `LoadPlannedPath(jsonPath)`).
   - We set `_plannedPath` and call `RenderPlannedPath()` → **cyan** line + markers.

2. **Collaborator flies and sends JSON**
   - You receive a JSON file with actual trajectory: `[{x, y, z, t}, ...]`.

3. **You import the actual-flight JSON**
   - User (or you) triggers “Load Flight Data” and selects that JSON.
   - Code calls `LoadActualFlight(jsonPath)`:
     - Parses file → fills `_actualFlight` only.
     - Calls `RenderActualPath()`:
       - `ClearActualPath()` → removes only the **red** line(s).
       - Draws new **red** line from `_actualFlight.trajectory`.
   - **No** call to `ClearPlannedPath()` or `ClearWaypoints()`.
   - **No** overwrite of `_plannedPath` or scene waypoints.

4. **Result**
   - **Cyan** = planned pathway (unchanged).
   - **Red** = actual pathway from JSON.
   - Both visible for comparison; planned path and waypoints are preserved.

---

## 4. Where This Is Enforced in Code

- **LoadActualFlight()**  
  - Only assigns `_actualFlight` and calls `RenderActualPath()` (and optionally deviation lines).  
  - It does **not** call `RenderPlannedPath()` or any clear that affects the planned path.

- **RenderActualPath()**  
  - First line: `ClearActualPath();`  
  - Comment in code: “Only clear actual path, keep planned path”.  
  - So only the red line is cleared and redrawn.

- **RenderPlannedPath()**  
  - Only clears and redraws `_plannedPathLines` (and waypoint markers if needed).  
  - It does **not** touch `_actualPathLines` or `_actualFlight`.

So the separation is explicit: actual import only ever touches actual-path data and actual-path visuals.

---

## 5. Optional: Loading Planned Path From a File Instead of Session

If you want the planned path to come from a **saved JSON** (e.g. the one you sent to the collaborator) instead of the current session:

- Call `LoadPlannedPath(plannedPathJsonPath)` with that file.
- That sets `_plannedPath` from the file and calls `RenderPlannedPath()`.
- Later, when you load the actual-flight JSON, we still **only** update `_actualFlight` and the red line; the planned path (now from file) stays as-is.

So “import actual pathway without losing planned pathway” holds whether the planned path came from the session or from a planned-path JSON file.

---

## 6. Short Answer to Your Question

- **How we visualize the actual pathway for comparison**:  
  As a **red continuous line** through all trajectory points in the actual-flight JSON, drawn in the same 3D space as the **cyan** planned path and waypoint markers.

- **How we avoid losing the planned pathway/waypoints when importing**:  
  By keeping planned and actual in **separate data** (`_plannedPath` vs `_actualFlight`) and **separate renderers** (`_plannedPathLines` vs `_actualPathLines`). Importing the actual-flight JSON only updates the actual-path data and redraws the red line; it never clears or overwrites the planned path or the waypoints the user already sent.
