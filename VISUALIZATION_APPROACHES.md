# Flight Data Visualization Approaches

## 1. VISUALIZATION APPROACHES FOR ACTUAL DRONE FLIGHT DATA

### Approach 1: Continuous Trajectory Line (Simplest)

**What it shows:**
- Single continuous line following the actual flight path
- Color can indicate time (gradient) or speed

**Data needed:**
```json
{
  "trajectory": [
    {"time": 0.0, "position": {"x": -12.127, "y": 1.0, "z": -2.44}},
    {"time": 0.1, "position": {"x": -12.1, "y": 1.05, "z": -2.4}},
    {"time": 0.2, "position": {"x": -11.9, "y": 1.1, "z": -2.35}}
  ]
}
```

**Minimum data:**
- Position samples over time (X, Y, Z in meters)
- Time stamps (seconds from flight start)

**Pros:**
- Simple to implement
- Clear path visualization
- Low data requirements

**Cons:**
- No speed/acceleration info
- No orientation info
- Basic visualization

---

### Approach 2: Time-Based Color Gradient

**What it shows:**
- Trajectory line with color changing over time
- Red = start, Blue = end (or vice versa)

**Data needed:**
```json
{
  "trajectory": [
    {"time": 0.0, "position": {"x": -12.127, "y": 1.0, "z": -2.44}},
    {"time": 5.0, "position": {"x": 0.5, "y": 1.2, "z": -1.0}},
    {"time": 10.0, "position": {"x": 5.0, "y": 2.0, "z": 0.5}}
  ]
}
```

**Minimum data:**
- Position + time (same as Approach 1)

**Pros:**
- Shows flight progression
- Easy to see where drone was at different times
- Same data requirements as Approach 1

**Cons:**
- Requires LineRenderer with color gradient (slightly more complex)

---

### Approach 3: Speed-Based Visualization

**What it shows:**
- Trajectory line colored by speed
- Green = slow, Yellow = medium, Red = fast

**Data needed:**
```json
{
  "trajectory": [
    {
      "time": 0.0,
      "position": {"x": -12.127, "y": 1.0, "z": -2.44},
      "velocity": {"x": 0.0, "y": 0.0, "z": 0.0}
    },
    {
      "time": 0.1,
      "position": {"x": -12.1, "y": 1.05, "z": -2.4},
      "velocity": {"x": 0.27, "y": 0.5, "z": 0.4}
    }
  ]
}
```

**Minimum data:**
- Position + time + velocity (X, Y, Z components in m/s)

**Pros:**
- Shows where drone accelerated/decelerated
- Useful for identifying control issues
- Reveals speed variations

**Cons:**
- Requires velocity data from drone
- More complex rendering (per-segment coloring)

---

### Approach 4: Orientation Visualization (Drone Attitude)

**What it shows:**
- Trajectory line + small drone models showing orientation
- Or arrows showing heading direction

**Data needed:**
```json
{
  "trajectory": [
    {
      "time": 0.0,
      "position": {"x": -12.127, "y": 1.0, "z": -2.44},
      "orientation": {"roll": 0.0, "pitch": 0.0, "yaw": 0.0}
    },
    {
      "time": 0.1,
      "position": {"x": -12.1, "y": 1.05, "z": -2.4},
      "orientation": {"roll": 2.5, "pitch": 1.0, "yaw": 5.0}
    }
  ]
}
```

**Minimum data:**
- Position + time + orientation (roll, pitch, yaw in degrees)

**Pros:**
- Shows drone attitude during flight
- Useful for understanding rotations
- Reveals stability issues

**Cons:**
- Requires orientation data
- More complex rendering (3D models or arrows)
- Higher performance cost

---

### Approach 5: Deviation Heatmap

**What it shows:**
- Trajectory line colored by deviation from planned path
- Green = on track, Red = large deviation

**Data needed:**
```json
{
  "trajectory": [
    {
      "time": 0.0,
      "position": {"x": -12.127, "y": 1.0, "z": -2.44},
      "deviation": 0.0
    },
    {
      "time": 5.0,
      "position": {"x": 0.58, "y": 0.82, "z": -1.30},
      "deviation": 0.15
    }
  ]
}
```

**OR calculate deviation in Unity:**
- Only need position + time
- Calculate deviation by finding nearest point on planned path

**Minimum data:**
- Position + time (deviation can be calculated)
- OR position + time + pre-calculated deviation

**Pros:**
- Directly shows where drone deviated
- Quantitative visualization
- Useful for identifying problem areas

**Cons:**
- Requires planned path data for comparison
- Deviation calculation adds complexity

---

### Approach 6: Animated Playback

**What it shows:**
- Trajectory line that grows over time (playback)
- Or drone model that moves along path

**Data needed:**
```json
{
  "trajectory": [
    {"time": 0.0, "position": {"x": -12.127, "y": 1.0, "z": -2.44}},
    {"time": 0.1, "position": {"x": -12.1, "y": 1.05, "z": -2.4}},
    {"time": 0.2, "position": {"x": -11.9, "y": 1.1, "z": -2.35}}
  ],
  "durationSeconds": 10.0
}
```

**Minimum data:**
- Position + time (same as Approach 1)
- Total duration

**Pros:**
- Engaging visualization
- Shows flight progression
- Good for presentations

**Cons:**
- Requires time slider/playback controls
- More complex implementation
- Real-time rendering

---

### Approach 7: Point Cloud with Density

**What it shows:**
- Individual points (spheres) at each position sample
- Size/opacity indicates time spent at location

**Data needed:**
```json
{
  "trajectory": [
    {"time": 0.0, "position": {"x": -12.127, "y": 1.0, "z": -2.44}},
    {"time": 0.1, "position": {"x": -12.1, "y": 1.05, "z": -2.4}}
  ]
}
```

**Minimum data:**
- Position + time (same as Approach 1)

**Pros:**
- Shows where drone spent more time
- Reveals hovering/stopping points
- Simple data requirements

**Cons:**
- Can be cluttered with many points
- Performance issues with large datasets
- Less clear than continuous line

---

### Approach 8: Hybrid (Recommended for Study 2)

**What it shows:**
- Continuous trajectory line (Approach 1)
- Deviation indicators at waypoints (Approach 5)
- Optional: Time-based coloring (Approach 2)

**Data needed:**
```json
{
  "trajectory": [
    {"time": 0.0, "position": {"x": -12.127, "y": 1.0, "z": -2.44}},
    {"time": 0.1, "position": {"x": -12.1, "y": 1.05, "z": -2.4}}
  ],
  "waypointReached": [
    {
      "waypointId": 1,
      "time": 5.2,
      "position": {"x": 0.58, "y": 0.82, "z": -1.30},
      "deviation": 0.15
    }
  ]
}
```

**Minimum data:**
- Position + time for trajectory
- Waypoint arrival data with deviations (optional but recommended)

**Pros:**
- Balanced functionality
- Clear visualization
- Supports user feedback workflow
- Reasonable data requirements

**Cons:**
- Moderate complexity
- Requires both trajectory and waypoint data

---

## 2. MINIMUM DATA REQUIREMENTS

### Essential (Must Have)
```json
{
  "trajectory": [
    {
      "time": 0.0,                    // Seconds from flight start
      "position": {
        "x": -12.127,                 // Meters (Unity coordinates)
        "y": 1.0,                     // Meters (Unity coordinates)
        "z": -2.44                    // Meters (Unity coordinates)
      }
    }
  ]
}
```

**Minimum:**
- Position samples (X, Y, Z in meters)
- Time stamps (seconds from start)
- Sample rate: 10-50 Hz recommended (0.1-0.02s intervals)

### Recommended (Nice to Have)
```json
{
  "trajectory": [
    {
      "time": 0.0,
      "position": {"x": -12.127, "y": 1.0, "z": -2.44},
      "velocity": {"x": 0.0, "y": 0.0, "z": 0.0}  // m/s
    }
  ],
  "waypointReached": [
    {
      "waypointId": 1,
      "time": 5.2,
      "position": {"x": 0.58, "y": 0.82, "z": -1.30},
      "deviation": 0.15  // Meters from planned waypoint
    }
  ]
}
```

**Additional:**
- Velocity (for speed visualization)
- Waypoint arrival data (for deviation indicators)
- Orientation (for attitude visualization)

### Optional (Advanced)
```json
{
  "trajectory": [
    {
      "time": 0.0,
      "position": {"x": -12.127, "y": 1.0, "z": -2.44},
      "velocity": {"x": 0.0, "y": 0.0, "z": 0.0},
      "orientation": {"roll": 0.0, "pitch": 0.0, "yaw": 0.0},
      "battery": 100.0,
      "signalStrength": 95.0
    }
  ]
}
```

---

## 3. DATA FORMAT RECOMMENDATIONS

### Format 1: Simple (Minimum)
```json
{
  "flightId": "P01_RoomView_Corridor_20251212_132514",
  "durationSeconds": 31.2,
  "trajectory": [
    {"t": 0.0, "p": {"x": -12.127, "y": 1.0, "z": -2.44}},
    {"t": 0.1, "p": {"x": -12.1, "y": 1.05, "z": -2.4}}
  ]
}
```

### Format 2: Standard (Recommended)
```json
{
  "flightId": "P01_RoomView_Corridor_20251212_132514",
  "plannedPathId": "P01_RoomView_Corridor_20251212_132514",
  "timestampStart": "2025-12-12T13:25:14Z",
  "timestampEnd": "2025-12-12T13:25:45Z",
  "durationSeconds": 31.2,
  "success": true,
  "trajectory": [
    {
      "time": 0.0,
      "position": {"x": -12.127, "y": 1.0, "z": -2.44},
      "velocity": {"x": 0.0, "y": 0.0, "z": 0.0}
    }
  ],
  "waypointReached": [
    {
      "waypointId": 1,
      "time": 5.2,
      "position": {"x": 0.58, "y": 0.82, "z": -1.30},
      "deviation": 0.15
    }
  ]
}
```

### Format 3: Complete (Advanced)
```json
{
  "flightId": "P01_RoomView_Corridor_20251212_132514",
  "plannedPathId": "P01_RoomView_Corridor_20251212_132514",
  "timestampStart": "2025-12-12T13:25:14Z",
  "timestampEnd": "2025-12-12T13:25:45Z",
  "durationSeconds": 31.2,
  "success": true,
  "trajectory": [
    {
      "time": 0.0,
      "position": {"x": -12.127, "y": 1.0, "z": -2.44},
      "velocity": {"x": 0.0, "y": 0.0, "z": 0.0},
      "orientation": {"roll": 0.0, "pitch": 0.0, "yaw": 0.0},
      "acceleration": {"x": 0.0, "y": 0.0, "z": 0.0}
    }
  ],
  "waypointReached": [...],
  "collisions": [],
  "errors": []
}
```

---

## 4. SAMPLE RATE RECOMMENDATIONS

- **Minimum:** 10 Hz (0.1s intervals) - Basic visualization
- **Recommended:** 20-50 Hz (0.05-0.02s intervals) - Smooth visualization
- **High Quality:** 100 Hz (0.01s intervals) - Very smooth, larger file size

**Trade-off:**
- Higher sample rate = smoother visualization but larger files
- Lower sample rate = smaller files but choppy visualization

---

## 5. COORDINATE SYSTEM REQUIREMENTS

**Critical:** All positions must be in the same coordinate system as planned path:
- Same origin (0, 0, 0)
- Same axis orientation (X=right, Y=up, Z=forward)
- Same units (meters)
- Same scale (1:1)

**If drone uses different coordinate system:**
- Transform to Unity coordinates before export
- OR provide transformation matrix in JSON
- OR document coordinate system differences

---

## RECOMMENDATION FOR STUDY 2

**Use Approach 8 (Hybrid) with Format 2 (Standard):**

1. **Trajectory line** (continuous, blue color)
2. **Deviation indicators** at waypoints (red lines, color-coded by magnitude)
3. **Optional:** Time-based gradient on trajectory

**Data format:**
- Position + time (essential)
- Waypoint arrival data with deviations (recommended)
- Velocity (optional, for future enhancements)

This provides clear visualization while keeping data requirements reasonable.
