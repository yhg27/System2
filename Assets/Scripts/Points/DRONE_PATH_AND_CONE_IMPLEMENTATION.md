# How path-follow center and light cone are implemented

## What defines what follows the path (the “center”)

1. **Inspector fields (Drone Setup)**
   - **Drone Center Child Name** (default `Body1:102`): the script searches the **drone instance** for a descendant with this name and uses its position as the path-follow point.
   - **Drone Center Offset Local**: only used if **Drone Center Child Name** is empty or the child is **not found**.

2. **When the drone spawns** (`SpawnDroneAt`)
   - The drone prefab is instantiated; its **root** is at the waypoint position.
   - The script looks for a child named `_droneCenterChildName` (e.g. `Body1:102`) with `FindChildWithFallbacks` (recursive + alternate names + `GetComponentsInChildren`).
   - If **found**:  
     `_droneCenterOffsetRuntime = _droneInstance.transform.InverseTransformPoint(centerChild.position)`  
     So the offset is “center child position in **drone root** local space”.
   - If **not found**:  
     `_droneCenterOffsetRuntime = _droneCenterOffsetLocal` (often zero), and a warning is logged with descendant names.

3. **Whenever the drone position is set** (flying, waypoints, pause, record)
   - All position updates use:  
     `_droneInstance.transform.position = GetDroneRootPositionForCenter(desiredPathPosition)`  
   - **GetDroneRootPositionForCenter** does:  
     `return desiredCenterWorld - _droneInstance.transform.rotation * _droneCenterOffsetRuntime`  
   - So the **root** is placed such that the point at `(root + rotation * offset)` in world space equals the path position. That point is the center child when the mesh is rigid, so **that part** (e.g. Body1:102) should follow the path.

4. **If the wrong part follows the path**
   - Either **Drone Center Child Name** is not found (then offset stays zero and the **root** follows the path), or the name in the Hierarchy is different (e.g. `Body1 (102)`). Check the Console for “Path center = '...'” (success) or “Center child '...' not found” (failure and list of names).

---

## Where the light cone is located

1. **Inspector fields (Record Visuals)**
   - **Cone Attach Child Name** (default `Body1:95`): the script searches the drone for a descendant with this name and parents the cone to that transform.
   - **Record Light Stream Local Offset**: used only when **Cone Attach Child Name** is empty or **not found** (cone is parented to drone **root** with this local offset).

2. **When the cone is created** (`SetupRecordLightStream`, called at spawn and when entering Record360)
   - A GameObject `RecordLightCone` is created (mesh + material).
   - The script looks for a child named `_coneAttachChildName` (e.g. `Body1:95`) with `FindChildWithFallbacks`.
   - If **found**: cone is **parented** to that transform with local position `(0,0,0)` → cone is at **Body1:95**.
   - If **not found**: cone is parented to **drone root** with **Record Light Stream Local Offset** → cone is at the root (e.g. propeller).

3. **If the cone appears at the wrong place**
   - Same idea: **Cone Attach Child Name** was not found, so the cone is attached to the **root**. Check the Console for “Light cone attached to '...'” (success) or “Cone attach child '...' not found” (failure and list of names).

---

## Your hierarchy

- Root → **Body1** → **Body1:102** (path center)  
- Root → **Body1** → **Body1:95** (cone attach)

The script searches **all descendants** (recursive + `GetComponentsInChildren`), so it can find **Body1:102** and **Body1:95** under **Body1**. If it still fails, the **names** in Unity likely differ (e.g. `Body1 (102)`). Use the Console list of names and set **Drone Center Child Name** and **Cone Attach Child Name** to the **exact** strings shown in the Hierarchy.

---

## Path-based lookup (default now)

**Drone Center Child Name** and **Cone Attach Child Name** now default to **hierarchy paths**:

- **Drone Center Child Name** = `Body1/Body1:102` (path from drone root → Body1 → Body1:102)
- **Cone Attach Child Name** = `Body1/Body1:95` (path from drone root → Body1 → Body1:95)

The script first tries to resolve these as paths (using `Transform.Find("Body1/Body1:102")`, which Unity supports). If that fails, it falls back to the previous name-based search. Using the path avoids depending on unique names and matches your hierarchy (root → Body1 → Body1:102 and Body1:95).
