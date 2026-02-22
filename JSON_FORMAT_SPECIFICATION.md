# JSON Format Specification for VR Drone Path Planning System

**Version:** 1.0  
**Date:** 2026-01-14  
**Project:** System2 - VR Drone Path Planning  
**Purpose:** Coordinate handover from VR system to physical drone execution

---

## 1. EXECUTIVE SUMMARY

This document specifies the JSON file format exported by the VR path planning system. The JSON contains all information needed to execute a planned flight path on a physical drone, including waypoint positions, path geometry, and execution metadata.

**Critical Requirement:** VR and physical drone systems must share the same coordinate origin, axis orientation, and scale (1 unit = 1 meter) for accurate path execution.

---

## 2. COORDINATE SYSTEM SPECIFICATION

### 2.1 Coordinate System Definition

**Coordinate System:** Unity World Space (Right-handed, Y-up)

- **Origin:** `(0, 0, 0)` - Unity world origin
- **X-Axis:** Right (positive = right, negative = left)
- **Y-Axis:** Up (positive = up, negative = down)
- **Z-Axis:** Forward (positive = forward, negative = backward)
- **Units:** Meters (1 Unity unit = 1 meter)

### 2.2 Reference Points

**Start Point:**
- Typically located at: `(-12.127, 1.0, -2.44)` (example from current scene)
- Defined in: `pathMetrics.startPosition`
- **Purpose:** Physical drone takeoff position

**End Point:**
- Typically located at: `(-17.31, 4.27, 1.364)` (example from current scene)
- Defined in: `pathMetrics.endPosition`
- **Purpose:** Physical drone landing position

**Important:** Actual Start/End positions are provided in each JSON file. Do not hardcode these values.

### 2.3 Coordinate Transformation Requirements

**If your physical drone uses a different coordinate system:**

1. **Origin Offset:** If your physical origin differs from Unity's (0,0,0), calculate offset:
   ```
   physical_x = vr_x + origin_offset_x
   physical_y = vr_y + origin_offset_y
   physical_z = vr_z + origin_offset_z
   ```

2. **Axis Rotation:** If axes differ (e.g., NED frame), apply rotation matrix:
   - Unity: X=Right, Y=Up, Z=Forward
   - NED: X=North, Y=Down, Z=East
   - Typical transformation: Unity Z → NED X, Unity -Y → NED Y, Unity X → NED Z

3. **Scale:** Verify 1:1 mapping (1 meter = 1 meter). No scaling should be needed.

**Calibration:** Use Start/End point positions to validate coordinate alignment between systems.

---

## 3. JSON FILE STRUCTURE

### 3.1 Top-Level Structure

```json
{
  "metadata": { ... },
  "waypointMetrics": { ... },
  "pathMetrics": { ... },
  "errorMetrics": { ... },
  "participantMovement": { ... },
  "droneFlight": { ... },
  "detailedWaypoints": [ ... ],
  "detailedSegments": [ ... ],
  "eventLog": [ ... ]
}
```

### 3.2 File Naming Convention

**Format:** `{ParticipantID}_{TaskVariant}_{Timestamp}.json`

**Examples:**
- `P01_RoomView_Corridor_20251212_132514.json`
- `P15_BirdsEye_Corridor_20251212_132514.json`

**Fields:**
- `ParticipantID`: P01-P16 (participant identifier)
- `TaskVariant`: RoomView_Corridor, RoomView_Staircase, BirdsEye_Corridor, BirdsEye_Staircase
- `Timestamp`: yyyyMMdd_HHmmss (ISO format)

---

## 4. DATA SECTIONS DETAILED

### 4.1 Metadata (`metadata`)

**Purpose:** Trial identification and timing information

```json
{
  "participantId": "P01",
  "taskVariant": "RoomView_Corridor",
  "viewMode": "RoomView",
  "environment": "Corridor",
  "unityVersion": "6000.0.58f1",
  "timestampStart": "2025-11-18T15:21:15.7402310+00:00",
  "timestampEnd": "2025-11-18T15:21:33.6335400+00:00",
  "durationSeconds": 17.64346694946289
}
```

**Fields:**
- `participantId` (string): Participant identifier (P01-P16)
- `taskVariant` (string): Experimental condition
- `viewMode` (string): "RoomView" or "BirdsEyeView"
- `environment` (string): "Corridor" or "Staircase"
- `unityVersion` (string): Unity engine version (for debugging)
- `timestampStart` (string): ISO 8601 timestamp when trial started
- `timestampEnd` (string): ISO 8601 timestamp when trial ended
- `durationSeconds` (float): Total trial duration in seconds

**Usage:** Use for data organization and filtering. Not required for drone execution.

---

### 4.2 Waypoint Metrics (`waypointMetrics`)

**Purpose:** Summary statistics about waypoint placement

```json
{
  "totalPlaced": 6,
  "totalDeleted": 2,
  "finalCount": 4,
  "byType": {
    "FlyThrough": 2,
    "StopRotate": 1,
    "Record360": 1
  }
}
```

**Fields:**
- `totalPlaced` (int): Total waypoints placed during trial (including deleted)
- `totalDeleted` (int): Waypoints deleted during trial
- `finalCount` (int): Final number of waypoints in submitted path
- `byType.FlyThrough` (int): Count of FlyThrough waypoints
- `byType.StopRotate` (int): Count of StopAndRotate waypoints
- `byType.Record360` (int): Count of Record360 waypoints

**Usage:** Quality metrics. Not required for execution, but useful for path analysis.

---

### 4.3 Path Metrics (`pathMetrics`)

**Purpose:** Geometric properties of the planned path

```json
{
  "startPosition": {
    "x": -12.127,
    "y": 1.0,
    "z": -2.44
  },
  "endPosition": {
    "x": -17.31,
    "y": 4.27,
    "z": 1.364
  },
  "totalLength3D": 5.518035888671875,
  "totalLengthHorizontal2D": 5.504550933837891,
  "totalVerticalChange": 0.22670215368270875,
  "segmentCount": 3,
  "avgSegmentLength": 1.8393452167510987,
  "stdSegmentLength": 0.9327418208122253,
  "avgAngularChangeDeg": 58.97114944458008,
  "stdAngularChangeDeg": 31.68421745300293,
  "maxAngularChangeDeg": 90.65536499023438
}
```

**Fields:**
- `startPosition` (Vector3): **CRITICAL** - Physical drone takeoff position
- `endPosition` (Vector3): **CRITICAL** - Physical drone landing position
- `totalLength3D` (float): Total path length in 3D space (meters)
- `totalLengthHorizontal2D` (float): Total path length projected to horizontal plane (meters)
- `totalVerticalChange` (float): Total vertical displacement (meters)
- `segmentCount` (int): Number of path segments (waypoints - 1)
- `avgSegmentLength` (float): Average segment length (meters)
- `stdSegmentLength` (float): Standard deviation of segment lengths (meters)
- `avgAngularChangeDeg` (float): Average angle change between segments (degrees)
- `stdAngularChangeDeg` (float): Standard deviation of angular changes (degrees)
- `maxAngularChangeDeg` (float): Maximum angle change between segments (degrees)

**Usage:**
- **`startPosition` and `endPosition` are REQUIRED for drone execution**
- Other metrics are for analysis/validation only

---

### 4.4 Error Metrics (`errorMetrics`)

**Purpose:** Quality indicators for path planning

```json
{
  "placementBlockedCount": 0,
  "segmentBlockedCount": 0,
  "submittedWithGaps": false,
  "droneCollisions": 0,
  "droneFlightFailed": true
}
```

**Fields:**
- `placementBlockedCount` (int): Number of times waypoint placement was blocked (no-fly zone)
- `segmentBlockedCount` (int): Number of times segment creation was blocked (no-fly zone)
- `submittedWithGaps` (bool): Whether path has disconnected segments
- `droneCollisions` (int): Collisions during VR simulation (currently always 0)
- `droneFlightFailed` (bool): Whether VR simulation flight failed

**Usage:** Quality validation. Paths with `submittedWithGaps: true` should be flagged for review.

---

### 4.5 Detailed Waypoints (`detailedWaypoints`)

**Purpose:** Complete waypoint data for path execution

```json
{
  "detailedWaypoints": [
    {
      "id": 1,
      "position": {
        "x": 0.6102844476699829,
        "y": 0.8356389403343201,
        "z": -1.317866325378418
      },
      "type": 0,
      "yaw": 352.0307312011719,
      "timestamp": 1.2352747917175294,
      "wasDeleted": false
    },
    {
      "id": 4,
      "position": {
        "x": 1.7411017417907715,
        "y": 1.2,
        "z": -0.5
      },
      "type": 1,
      "yaw": 45.5,
      "timestamp": 3.5,
      "wasDeleted": false
    }
  ]
}
```

**Fields:**
- `id` (int): Unique waypoint identifier (sequential, may have gaps if waypoints deleted)
- `position` (Vector3): **CRITICAL** - Waypoint position in world coordinates (meters)
  - `x` (float): Right/left position
  - `y` (float): Up/down position (height)
  - `z` (float): Forward/backward position
- `type` (int): Waypoint behavior type
  - `0` = FlyThrough (pass through without stopping)
  - `1` = StopAndRotate (stop, rotate to yaw, then continue)
  - `2` = Record360 (stop, perform 360° rotation for recording)
- `yaw` (float): Desired heading angle in degrees (0-360, where 0 = forward/Z+)
- `timestamp` (float): Time when waypoint was placed (seconds from trial start)
- `wasDeleted` (bool): Whether waypoint was deleted (should be `false` for submitted paths)

**Usage:**
- **Filter:** Only use waypoints where `wasDeleted: false`
- **Order:** Waypoints are in placement order, but use `detailedSegments` for actual path order
- **Position:** Directly usable for drone waypoint commands (after coordinate transformation if needed)
- **Type:** Determines drone behavior at each waypoint

**Important:** Waypoint IDs may not be sequential (e.g., 1, 4, 7) if intermediate waypoints were deleted. Use `detailedSegments` to determine actual path sequence.

---

### 4.6 Detailed Segments (`detailedSegments`)

**Purpose:** Path segments connecting waypoints (defines actual flight path order)

```json
{
  "detailedSegments": [
    {
      "fromId": -1,
      "toId": 1,
      "fromPos": {
        "x": -12.127,
        "y": 1.0,
        "z": -2.44
      },
      "toPos": {
        "x": 0.6102844476699829,
        "y": 0.8356389403343201,
        "z": -1.317866325378418
      },
      "length3D": 12.5,
      "lengthHorizontal": 12.3,
      "verticalChange": 0.164,
      "angularChangeDeg": 0.0,
      "wasBlocked": false,
      "timestamp": 1.2
    },
    {
      "fromId": 1,
      "toId": 4,
      "fromPos": { ... },
      "toPos": { ... },
      "length3D": 2.1,
      "lengthHorizontal": 2.0,
      "verticalChange": 0.364,
      "angularChangeDeg": 45.5,
      "wasBlocked": false,
      "timestamp": 3.5
    },
    {
      "fromId": 4,
      "toId": -2,
      "fromPos": { ... },
      "toPos": {
        "x": -17.31,
        "y": 4.27,
        "z": 1.364
      },
      "length3D": 3.2,
      "lengthHorizontal": 3.0,
      "verticalChange": 3.07,
      "angularChangeDeg": 30.0,
      "wasBlocked": false,
      "timestamp": 5.8
    }
  ]
}
```

**Fields:**
- `fromId` (int): Source waypoint ID
  - `-1` = Start Point (use `pathMetrics.startPosition`)
  - Positive integer = Waypoint ID from `detailedWaypoints`
  - `-2` = End Point (use `pathMetrics.endPosition`)
- `toId` (int): Destination waypoint ID (same ID system as `fromId`)
- `fromPos` (Vector3): Source position (world coordinates, meters)
- `toPos` (Vector3): Destination position (world coordinates, meters)
- `length3D` (float): Segment length in 3D space (meters)
- `lengthHorizontal` (float): Segment length projected to horizontal plane (meters)
- `verticalChange` (float): Vertical displacement (meters, positive = upward)
- `angularChangeDeg` (float): Angle change from previous segment (degrees, 0-180)
- `wasBlocked` (bool): Whether segment was blocked during planning (should be `false` for submitted paths)
- `timestamp` (float): Time when segment was created (seconds from trial start)

**Usage:**
- **Path Reconstruction:** Use segments to determine waypoint execution order
- **Path Order:** Segments define the complete path: Start → Waypoint 1 → Waypoint 4 → End
- **Validation:** Segments with `wasBlocked: true` should not be executed
- **Geometry:** Use `length3D`, `verticalChange`, `angularChangeDeg` for path smoothing/validation

**Critical:** The segment list defines the **actual flight path order**. Always use segments to determine waypoint sequence, not the order in `detailedWaypoints`.

---

### 4.7 Participant Movement (`participantMovement`)

**Purpose:** VR user head movement during planning (for analysis only)

```json
{
  "participantMovement": {
    "totalDistanceMoved": 24.51677894592285,
    "samples": [
      {
        "time": 0.1104283332824707,
        "position": {
          "x": -0.01906365156173706,
          "y": 1.2839610576629639,
          "z": -2.908015012741089
        }
      },
      {
        "time": 0.2151803970336914,
        "position": {
          "x": -0.01913684606552124,
          "y": 1.2833584547042847,
          "z": -2.9076943397521974
        }
      }
    ]
  }
}
```

**Fields:**
- `totalDistanceMoved` (float): Total distance VR user moved (meters)
- `samples` (array): Head position samples at ~10Hz
  - `time` (float): Time from trial start (seconds)
  - `position` (Vector3): VR head position (world coordinates, meters)

**Usage:** Analysis only. Not required for drone execution. Useful for understanding user behavior during planning.

---

### 4.8 Drone Flight Data (`droneFlight`)

**Purpose:** VR simulation flight results (for validation)

```json
{
  "droneFlight": {
    "durationSeconds": 15.5,
    "success": true
  }
}
```

**Fields:**
- `durationSeconds` (float): Estimated flight duration in VR simulation (seconds)
- `success` (bool): Whether VR simulation completed successfully

**Usage:** Validation/quality check. Not required for physical drone execution.

---

### 4.9 Event Log (`eventLog`)

**Purpose:** Chronological log of system events during planning

```json
{
  "eventLog": [
    {
      "time": 0.5,
      "eventName": "WaypointPlaced",
      "details": "Id=1 Type=FlyThrough"
    },
    {
      "time": 1.2,
      "eventName": "SegmentCreated",
      "details": "From=-1 To=1"
    },
    {
      "time": 2.1,
      "eventName": "PlacementBlocked",
      "details": "NoFlyZone"
    }
  ]
}
```

**Fields:**
- `time` (float): Time from trial start (seconds)
- `eventName` (string): Event type (e.g., "WaypointPlaced", "SegmentCreated", "PlacementBlocked")
- `details` (string): Event-specific information

**Usage:** Debugging and analysis. Not required for drone execution.

---

## 5. PATH EXTRACTION ALGORITHM

### 5.1 Step-by-Step Path Extraction

**Goal:** Extract ordered waypoint list for drone execution

**Algorithm:**

1. **Get Start Position:**
   ```python
   start_pos = data["pathMetrics"]["startPosition"]
   ```

2. **Get End Position:**
   ```python
   end_pos = data["pathMetrics"]["endPosition"]
   ```

3. **Filter Valid Waypoints:**
   ```python
   valid_waypoints = [w for w in data["detailedWaypoints"] if not w["wasDeleted"]]
   waypoint_dict = {w["id"]: w for w in valid_waypoints}
   ```

4. **Filter Valid Segments:**
   ```python
   valid_segments = [s for s in data["detailedSegments"] if not s["wasBlocked"]]
   ```

5. **Build Path Order:**
   ```python
   path = [start_pos]  # Start with Start Point
   
   # Follow segments to build ordered waypoint list
   current_id = -1  # Start at Start Point
   while current_id != -2:  # Until we reach End Point
       # Find segment starting from current_id
       segment = next((s for s in valid_segments if s["fromId"] == current_id), None)
       if segment is None:
           break
       
       # Add destination to path
       if segment["toId"] == -2:
           path.append(end_pos)  # End Point
           break
       elif segment["toId"] in waypoint_dict:
           waypoint = waypoint_dict[segment["toId"]]
           path.append(waypoint["position"])
           current_id = segment["toId"]
       else:
           break
   ```

6. **Result:** Ordered list of positions: `[start_pos, waypoint_1_pos, waypoint_4_pos, end_pos]`

### 5.2 Python Example

```python
import json

def extract_path(json_file_path):
    """Extract ordered waypoint path from JSON file."""
    with open(json_file_path, 'r') as f:
        data = json.load(f)
    
    # Get start/end positions
    start_pos = data["pathMetrics"]["startPosition"]
    end_pos = data["pathMetrics"]["endPosition"]
    
    # Build waypoint dictionary
    valid_waypoints = {w["id"]: w for w in data["detailedWaypoints"] 
                       if not w["wasDeleted"]}
    
    # Get valid segments
    valid_segments = [s for s in data["detailedSegments"] 
                     if not s["wasBlocked"]]
    
    # Build path
    path = []
    path.append(start_pos)
    
    current_id = -1
    while current_id != -2:
        segment = next((s for s in valid_segments 
                       if s["fromId"] == current_id), None)
        if segment is None:
            break
        
        if segment["toId"] == -2:
            path.append(end_pos)
            break
        elif segment["toId"] in valid_waypoints:
            waypoint = valid_waypoints[segment["toId"]]
            path.append(waypoint["position"])
            current_id = segment["toId"]
        else:
            break
    
    return path

# Usage
path = extract_path("P01_RoomView_Corridor_20251212_132514.json")
for i, pos in enumerate(path):
    print(f"Waypoint {i}: ({pos['x']:.3f}, {pos['y']:.3f}, {pos['z']:.3f})")
```

---

## 6. COORDINATE SYSTEM VALIDATION

### 6.1 Calibration Checklist

Before executing paths on physical drone:

- [ ] **Origin Alignment:** Verify physical origin matches Unity origin (0, 0, 0)
- [ ] **Axis Orientation:** Verify X/Y/Z axes match Unity convention
- [ ] **Scale Verification:** Verify 1 meter = 1 meter (no scaling)
- [ ] **Start Point Test:** Place physical drone at `pathMetrics.startPosition`, verify location
- [ ] **End Point Test:** Verify `pathMetrics.endPosition` is accessible
- [ ] **Waypoint Validation:** Test first waypoint position matches expected location

### 6.2 Coordinate Transformation Example

**If your system uses NED (North-East-Down) frame:**

```python
def unity_to_ned(unity_pos):
    """Convert Unity coordinates to NED frame."""
    ned_x = unity_pos["z"]   # Unity Z (forward) → NED X (North)
    ned_y = unity_pos["x"]   # Unity X (right) → NED Y (East)
    ned_z = -unity_pos["y"]  # Unity Y (up) → NED Z (Down, negated)
    return {"x": ned_x, "y": ned_y, "z": ned_z}

# Transform entire path
path_ned = [unity_to_ned(pos) for pos in path]
```

**If your system needs origin offset:**

```python
def apply_origin_offset(pos, offset):
    """Apply origin offset to position."""
    return {
        "x": pos["x"] + offset["x"],
        "y": pos["y"] + offset["y"],
        "z": pos["z"] + offset["z"]
    }

# Example: If physical origin is at Unity position (10, 0, 5)
offset = {"x": 10, "y": 0, "z": 5}
path_offset = [apply_origin_offset(pos, offset) for pos in path]
```

---

## 7. WAYPOINT TYPE BEHAVIOR

### 7.1 Type Definitions

| Type ID | Name | Behavior | Parameters |
|---------|-------|----------|------------|
| 0 | FlyThrough | Pass through waypoint without stopping | Speed maintained |
| 1 | StopAndRotate | Stop, rotate to `yaw` angle, then continue | Hold time: ~2 seconds |
| 2 | Record360 | Stop, perform 360° rotation, then continue | Hold time: ~15 seconds |

### 7.2 Implementation Notes

- **FlyThrough (0):** Drone should maintain speed, passing within acceptance radius (typically 0.25m)
- **StopAndRotate (1):** Drone stops, rotates to `yaw` heading, holds for ~2 seconds, then continues
- **Record360 (2):** Drone stops, performs full 360° rotation around vertical axis, holds for ~15 seconds, then continues

**Yaw Angle:**
- Range: 0-360 degrees
- 0° = Forward (Unity Z+ direction)
- 90° = Right (Unity X+ direction)
- 180° = Backward (Unity Z- direction)
- 270° = Left (Unity X- direction)

---

## 8. DATA VALIDATION

### 8.1 Required Fields Check

Before executing path, verify:

- [ ] `pathMetrics.startPosition` exists and is valid
- [ ] `pathMetrics.endPosition` exists and is valid
- [ ] `detailedWaypoints` contains at least one waypoint
- [ ] `detailedSegments` contains at least one segment
- [ ] All segments have `wasBlocked: false`
- [ ] All waypoints in path have `wasDeleted: false`
- [ ] Path connects Start → Waypoints → End (no gaps)

### 8.2 Quality Checks

**Flag for review if:**
- `errorMetrics.submittedWithGaps: true` (path has disconnected segments)
- `errorMetrics.placementBlockedCount > 0` (user had placement issues)
- `errorMetrics.segmentBlockedCount > 0` (user had segment issues)
- `pathMetrics.segmentCount == 0` (no waypoints placed)

**Acceptable paths:**
- `submittedWithGaps: false`
- `segmentCount >= 1` (at least Start → End, or Start → Waypoint → End)
- All segments `wasBlocked: false`

---

## 9. EXAMPLE: COMPLETE PATH EXTRACTION

### 9.1 Input JSON Structure

```json
{
  "pathMetrics": {
    "startPosition": {"x": -12.127, "y": 1.0, "z": -2.44},
    "endPosition": {"x": -17.31, "y": 4.27, "z": 1.364}
  },
  "detailedWaypoints": [
    {"id": 1, "position": {"x": 0.61, "y": 0.84, "z": -1.32}, "type": 0, "yaw": 352.0, "wasDeleted": false},
    {"id": 4, "position": {"x": 1.74, "y": 1.2, "z": -0.5}, "type": 1, "yaw": 45.5, "wasDeleted": false}
  ],
  "detailedSegments": [
    {"fromId": -1, "toId": 1, "fromPos": {...}, "toPos": {...}, "wasBlocked": false},
    {"fromId": 1, "toId": 4, "fromPos": {...}, "toPos": {...}, "wasBlocked": false},
    {"fromId": 4, "toId": -2, "fromPos": {...}, "toPos": {...}, "wasBlocked": false}
  ]
}
```

### 9.2 Extracted Path

**Ordered waypoint list:**
1. Start: `(-12.127, 1.0, -2.44)`
2. Waypoint 1: `(0.61, 0.84, -1.32)` - Type: FlyThrough, Yaw: 352°
3. Waypoint 4: `(1.74, 1.2, -0.5)` - Type: StopAndRotate, Yaw: 45.5°
4. End: `(-17.31, 4.27, 1.364)`

**Drone execution sequence:**
1. Take off at Start position
2. Fly to Waypoint 1 (pass through, maintain speed)
3. Fly to Waypoint 4 (stop, rotate to 45.5°, hold 2s, continue)
4. Fly to End position
5. Land at End position

---

## 10. TROUBLESHOOTING

### 10.1 Common Issues

**Issue:** Path has gaps (`submittedWithGaps: true`)
- **Solution:** Do not execute. Request corrected path from VR user.

**Issue:** Waypoint IDs don't match segments
- **Solution:** Use `detailedSegments` to determine path order, not waypoint IDs.

**Issue:** Coordinate system mismatch
- **Solution:** Verify origin, axes, and scale. Use Start/End points for calibration.

**Issue:** Missing Start/End positions
- **Solution:** Check `pathMetrics.startPosition` and `pathMetrics.endPosition`. If missing, path is invalid.

### 10.2 Validation Script

```python
def validate_path(json_file_path):
    """Validate path data before execution."""
    with open(json_file_path, 'r') as f:
        data = json.load(f)
    
    errors = []
    
    # Check required fields
    if "pathMetrics" not in data:
        errors.append("Missing pathMetrics")
    else:
        if "startPosition" not in data["pathMetrics"]:
            errors.append("Missing startPosition")
        if "endPosition" not in data["pathMetrics"]:
            errors.append("Missing endPosition")
    
    # Check waypoints
    if "detailedWaypoints" not in data:
        errors.append("Missing detailedWaypoints")
    elif len(data["detailedWaypoints"]) == 0:
        errors.append("No waypoints in path")
    
    # Check segments
    if "detailedSegments" not in data:
        errors.append("Missing detailedSegments")
    elif len(data["detailedSegments"]) == 0:
        errors.append("No segments in path")
    
    # Check for gaps
    if "errorMetrics" in data:
        if data["errorMetrics"].get("submittedWithGaps", False):
            errors.append("Path has gaps (submittedWithGaps: true)")
    
    # Check for blocked segments
    if "detailedSegments" in data:
        blocked = [s for s in data["detailedSegments"] if s.get("wasBlocked", False)]
        if blocked:
            errors.append(f"Found {len(blocked)} blocked segments")
    
    return errors

# Usage
errors = validate_path("path.json")
if errors:
    print("Validation errors:")
    for error in errors:
        print(f"  - {error}")
else:
    print("Path is valid for execution")
```

---

## 11. CONTACT & SUPPORT

### 11.1 Questions

For questions about this format specification, contact the VR system development team.

### 12.2 Version History

- **v1.0** (2026-01-14): Initial specification for Study 2 coordinate handover

---

## APPENDIX A: COMPLETE JSON SCHEMA

See attached JSON schema file (if provided) for machine-readable validation.

## APPENDIX B: COORDINATE SYSTEM DIAGRAM

```
Unity Coordinate System (Right-handed, Y-up)

        Y (Up)
        |
        |
        |____ X (Right)
       /
      /
     Z (Forward)

Origin: (0, 0, 0)
Units: Meters
```

---

**Document End**

---

*This specification is critical for accurate path execution. Please verify coordinate system alignment before executing paths on physical drone.*
