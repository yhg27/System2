# System2 origin and coordinates

## 0. Origin of the 6.02.2026.glb model

The **6.02.2026.glb** environment model has an **origin** in Unity:

- **Where it is:** The origin is the **root transform** of the model. In the hierarchy the root is usually named **`6.02.2026`** (the filename without `.glb`). The model’s origin in **local space** is **(0, 0, 0)** of that GameObject; in **world space** it is that transform’s **position**.
- **GLB/glTF:** The file’s scene has a root node; Unity’s importer creates a root GameObject for it. That root’s pivot is the model’s origin (often at the scene origin in the original file, or at the mesh bounds center depending on importer settings).
- **Using it for pathways:** You can store path coordinates **relative to this model** so they stay correct if you move the model. When **Pathway Origin** is set to the model root (or left empty so it auto-finds), saved positions are written in that transform’s **local space** and loaded back by converting local → world with the same transform.

**In the hierarchy:** The prefab is **6.02.2026**; the scene instance is often named **"System 2 Model"**. The code auto-finds either **"System 2 Model"** or **"6.02.2026"**. The model’s origin in the scene is that GameObject’s **Transform position** (e.g. (0, 4.52, 0) if the instance is raised on Y). You can assign it manually in **ExperimentDataManager → Pathway Origin** and **FlightDataVisualizer → Pathway Origin** if needed.

---

## 1. What is the origin of the System2 model? Are coordinates relative to it?

- **System2** here is the app/product name (e.g. `com.System2`, filenames like `*_System2_Planned path_*.json`). It is not a single 3D model with its own “origin” in the scene.
- **Path and waypoint coordinates** (in JSON and in code) are in **Unity world space**: same coordinate system as the scene. The world origin is **(0, 0, 0)** in the Unity scene.
- **Environment models** (e.g. staircase, corridor) are placed in that same world space. Their **pivot/origin** is whatever the 3D asset uses (e.g. “27.11.2025 staircase” or “staircase with elevator 2”). ViewModeManager can use an **Environment Center** transform for view setup; that is a reference point (e.g. center of the environment), not the origin of all coordinates.
- So: **coordinates are not “from the origin of a System2 model”** — they are **world-space coordinates**. Start/end/waypoint positions in JSON and in `pathMetrics` / `trajectory` are in the same space as the VR player and the environment.

To **inspect the effective “origin”** used for visualization:
- Use **FlightDataVisualizer** → right-click in Inspector → **Debug: Log System2 / coordinate origin**. This logs visualization origin and, if present, environment center.

---

## 2. Console debug tests

### Drone light (too far from drone)

- **Where the light is attached**  
  The record light cone is created in **DronePathFollower.SetupRecordLightStream()** and parented to **`_droneInstance.transform`** (the DroneRig) at **local position (0,0,0)**. So the cone apex is at the **rig origin**, which is the path-follow point. The visible drone model is a **child** of the rig with a local offset (`_droneModelLocalPositionUnderRig`), so if the model’s visual “front” is offset from the rig, the cone can look like it’s in the wrong place.

- **How to debug**
  - Right-click **DronePathFollower** in the Inspector → **Debug: Log drone light attachment**. This logs:
    - Drone rig and cone world positions
    - Drone model (child) world position
    - Distances (rig–cone, model–cone)
    - Parent chain of the cone
  - When the light is turned on (Record 360°), the code logs **“Light triggered at …”** and any exception. Watch the Console when the drone enters a Record360 waypoint.

### Planned / loaded flight path (only small distance shown)

- **Why distance might look small**
  - **Planned path from JSON**: `pathMetrics.totalLength3D` and `segmentCount` come from the **saved trial**. If only one segment was saved (e.g. last waypoint → end), that one segment’s length is what’s in the file; the visualizer now draws the **full** path (start → all waypoints → end) from waypoints, but the **stored** metric is still that one segment.
  - **Actual path (loaded flight data)**: The red path is built from **trajectory** points. There is no “distance” field in the simple array format; distance is just the sum of segment lengths between consecutive points. If only a subset of points is parsed (e.g. first point failed before the fix), the line would be shorter.

- **How to debug**
  - After loading a file: use **FlightDataVisualizer** → right-click → **Debug: Log loaded path stats**. This logs:
    - **Actual path**: point count, first/last position, **computed total length** (sum of segment lengths), bounding box.
    - **Planned path** (if any): `pathMetrics.totalLength3D`, `segmentCount`, waypoint count, and a **computed full path length** (start → waypoints → end).
  - So you can compare “stored length” vs “computed length” and see if the data or the display is wrong.

---

## 3. Quick reference: where to run the tests

| Test | Where |
|------|--------|
| System2 / coordinate origin | FlightDataVisualizer → Context menu → **Debug: Log System2 / coordinate origin** |
| Drone light attachment & errors when triggered | DronePathFollower → Context menu → **Debug: Log drone light attachment** |
| Loaded path distance & points | FlightDataVisualizer → Context menu → **Debug: Log loaded path stats** |

Run these in the Unity Editor with the Console open (Window → General → Console). After loading a flight file, run **Debug: Log loaded path stats** to see why the shown distance might be small.
