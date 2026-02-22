Drone_VR – Setup for scene and flying drone
==========================================

- Size: Model import scale is set so the drone is clearly visible (~3 m span).
- Record 360°: The light cone appears at Record waypoints automatically (same as old drone). Ensure "Show Record Light Stream" is checked on DronePathFollower.

For full step-by-step instructions, open: DRONE_VR_SETUP_STEPS.md

Short version:
1. Tools → Drone VR → Create Drone_VR Prefab  (creates/updates Drone_VR.prefab here)
2. Drag Drone_VR prefab into Hierarchy or Scene
3. On the object with DronePathFollower, set "Drone Prefab" to Drone_VR
