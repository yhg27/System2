# Flight Data Visualizer – Files to Send a Collaborator

Send your collaborator the following so they can understand and help fix the flight data visualizer.

---

## 1. Core scripts (required)

| File | Purpose |
|------|--------|
| **FlightDataVisualizer.cs** | Main logic: loads planned/actual path JSON, renders cyan (planned) and red (actual) lines, waypoint markers, deviation lines. Contains simple-format parser `[{x,y,z,t}, ...]` and complex-format support. |
| **LoadActualFlightButton.cs** | UI button: finds `FlightDataVisualizer`, opens file browser or loads from default path / persistent data path. |
| **FlightDataFileBrowser.cs** | File list UI: lists JSON files under `Application.persistentDataPath` (and subfolders), calls `_visualizer.LoadActualFlight(path)` on selection. |
| **FlightDataFileBrowserSetup.cs** | Optional setup: creates file browser panel and wires references (Canvas, list parent, prefab, visualizer, load button). |

**Location:** `Assets/Scripts/Experiment/`

---

## 2. Dependency scripts (for types and APIs)

FlightDataVisualizer uses these types and APIs. The collaborator needs them to compile and to understand “planned path from current session.”

| File | What FlightDataVisualizer uses |
|------|--------------------------------|
| **ExperimentDataManager.cs** | `TrialData`, `PathMetrics`, `WaypointData`, `SegmentData`, `PointType` (for planned path JSON and session loading). |
| **FlightPathManager.cs** (in `Assets/Scripts/Points/`) | `CompletedRoute`, `GetStartPoint()`, `GetEndPoint()`. |
| **PointPlacementManager.cs** (in `Assets/Scripts/Points/`) | `GetPoint(int pointId)`. |
| **StartEndPoint.cs** (in `Assets/Scripts/Points/`) | `StartEndPoint`, `Position`. |
| **PointHandle.cs** (in `Assets/Scripts/Points/`) | `WaypointType` (StopTurnGo, Record360). |
| **FlightPath.cs** (in `Assets/Scripts/Points/`) | `FlightPath` (PointIds, PointCount). |

**Minimal set if you want to limit scope:**  
Send **ExperimentDataManager.cs** (for TrialData, PathMetrics, WaypointData, SegmentData, PointType) and the **Points** scripts above so the project compiles and “load planned from session” behavior is clear.

---

## 3. Documentation (highly recommended)

| File | Purpose |
|------|--------|
| **FLIGHT_VISUALIZATION_TROUBLESHOOTING.md** | Known issues: setup, file path, JSON format, URP/lines not visible, planned path not showing. Use this as the main “what’s wrong” reference. |
| **VISUALIZATION_AND_IMPORT_EXPLAINED.md** | How planned (cyan) vs actual (red) work and why importing actual flight JSON does not overwrite the user’s waypoints. |
| **JSON_FORMAT_SPECIFICATION.md** (repo root or Docs) | Expected JSON structure for export/import and coordinate system (Unity world, Y-up, units). |
| **COLLABORATOR_PACK_FLIGHT_VISUALIZER.md** (this file) | List of relevant scripts and docs. |

---

## 4. Optional (setup / context)

| File | Purpose |
|------|--------|
| **AutoSetupFlightVisualization.cs** | Menu: “Flight Visualization → Setup Everything Automatically” – creates visualizer, button, file browser. |
| **AUTO_SETUP_QUICK_START.md** | How to run auto-setup. |
| **FLIGHT_VISUALIZATION_IMPLEMENTATION.md** | Implementation notes. |

---

## 5. Summary: minimal pack to send

**Minimum for “fix the visualizer” (scripts + docs):**

- `Assets/Scripts/Experiment/FlightDataVisualizer.cs`
- `Assets/Scripts/Experiment/LoadActualFlightButton.cs`
- `Assets/Scripts/Experiment/FlightDataFileBrowser.cs`
- `Assets/Scripts/Experiment/FlightDataFileBrowserSetup.cs`
- `Assets/Scripts/Experiment/ExperimentDataManager.cs`
- `Assets/Scripts/Points/FlightPathManager.cs`
- `Assets/Scripts/Points/PointPlacementManager.cs`
- `Assets/Scripts/Points/StartEndPoint.cs`
- `Assets/Scripts/Points/PointHandle.cs`
- `Assets/Scripts/Points/FlightPath.cs` (if FlightPath type is in a separate file)
- `Assets/Scripts/Experiment/FLIGHT_VISUALIZATION_TROUBLESHOOTING.md`
- `Assets/Scripts/Experiment/VISUALIZATION_AND_IMPORT_EXPLAINED.md`
- `JSON_FORMAT_SPECIFICATION.md` (if present in repo)

**One-line description for the collaborator:**  
“The flight data visualizer should show the user’s planned path (cyan) and the actual flight path from a JSON file (red). It’s not working; see FLIGHT_VISUALIZATION_TROUBLESHOOTING.md for known issues (setup, file path, JSON format, URP lines not visible).”

---

## 6. Where the “issue” might be (quick pointer)

- **Nothing happens on button click** → Setup (visualizer/button not in scene or not wired); see Troubleshooting §1.
- **File not found / empty list** → File path (only `persistentDataPath` and subfolders are used); see §2.
- **Parse error / no trajectory points** → JSON shape or field names (e.g. `x`,`y`,`z`,`t` or `time`); see §3.
- **File loads, log says “Rendered actual path”, but no red line** → Materials/shader (URP); see §4.
- **No cyan planned path** → No completed route in session, or FlightPathManager/PointPlacementManager missing; see §5.
