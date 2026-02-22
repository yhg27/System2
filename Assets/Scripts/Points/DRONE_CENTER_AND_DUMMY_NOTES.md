# Drone center on path & dummy rotation – potential mistakes

The dummy (DroneRig) is the parent of the drone model. **Only the dummy is moved/rotated**; the path should pass through the **exact middle** of the drone, and the drone should **rotate around that same middle**.

---

## Recommended settings (path = exact middle)

- **Use Bounds Center:** Keep **on** (default). Path-follow point is the bounding-box center of the whole drone (true middle, regardless of OBJ pivot).
- **Drone Offset:** Keep **(0,0,0)** so the drone center sits exactly on the blue path.
- **Drone Root Path:** Leave **empty** when using Use Bounds Center.

---

## Potential mistakes (why center might be wrong)

1. **Wrong “center” part**
   - The point that follows the path is set by **Drone Center Child Name** (e.g. `Body1:102`) or **Drone Center Offset Local**.
   - If that part is **not** the geometric center of the drone (e.g. Body1:102 is one mesh part off to the side), the path will not go through the visual middle.
   - **Fix:** Use the part that is the true center, or use **Drone Center Offset Local** to offset from the root to the real middle (and leave **Drone Center Child Name** empty to use that offset).

2. **Model scale not accounted for**
   - The model has a scale (e.g. **Drone Scale** = 0.15). If we only used `localPosition = -offset` without scaling the offset, the point that ends up at the rig would be wrong.
   - **Fix (implemented):** We use `localPosition = -Vector3.Scale(offset, modelScale)` so the center stays at the dummy’s position even when the model is scaled.

3. **Drone Root Path used**
   - If **Drone Root Path** is set (e.g. to Body1:95), a **part** of the model becomes the “root” we reparent under the dummy. The “center” is then computed from that part. That center may not be the full drone’s middle.
   - **Fix:** For “path = exact middle of drone”, leave **Drone Root Path** empty and use **Drone Center Child Name** or **Drone Center Offset Local** from the full model root.

4. **OBJ / prefab pivot not at center**
   - The imported drone root pivot might be at a corner or the nose, not the center. Then “center” from a child (e.g. Body1:102) or a manual offset might still be off.
   - **Fix:** In the 3D tool, center the pivot and re-export, or tune **Drone Center Offset Local** so the path goes through the visual middle.

5. **Center child not found**
   - If **Drone Center Child Name** doesn’t match the hierarchy (e.g. typo or different naming like `Body1 (102)`), the script falls back to **Drone Center Offset Local** (often 0,0,0), so the **root** follows the path, not the middle.
   - **Fix:** Check the Console for “Path center = '...'” or “Center child '...' not found” and use the exact name from the Hierarchy (or the listed names in the warning).

6. **Drone Offset non-zero**
   - **Drone Offset** shifts the whole flight relative to the waypoints. If it’s not (0,0,0), the path the drone follows is offset from the drawn blue path.
   - **Fix:** Keep **Drone Offset** at (0,0,0). Default is (0,0,0).

---

## Rotation around the middle

- We only set **position** and **rotation** on the **dummy** (DroneRig). The drone model is a **child** with a fixed local position/rotation.
- So the dummy’s position is the **center**, and the dummy’s rotation is the **orientation**. Unity rotates the parent around its own origin, so the drone rotates around the dummy’s position = the center.
- If the center is wrong (see list above), the rotation pivot will be wrong too. Fixing the center fixes the rotation pivot.

---

## Summary

- **Center on path:** Use the correct center part or offset, leave **Drone Root Path** empty and **Drone Offset** at zero, and ensure the center child name matches the hierarchy. Scale is now handled so the center stays at the dummy.
- **Rotate on middle:** Same dummy is used for position and rotation, so fixing the center fixes the rotation pivot.
