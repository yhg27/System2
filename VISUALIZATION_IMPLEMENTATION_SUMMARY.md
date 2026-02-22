# Flight Data Visualization - Implementation Summary

## Overview

A visualization system has been created to display planned paths and actual flight data for Study 2. This allows users to see deviations and adapt their paths after physical drone execution.

---

## Files Created

### 1. `JSON_FORMAT_SPECIFICATION.md`
**Purpose:** Complete documentation for collaborator in Poland  
**Contents:**
- Coordinate system specification
- Complete JSON structure documentation
- Path extraction algorithms
- Python code examples
- Coordinate transformation guides
- Validation scripts

### 2. `FLIGHT_DATA_VISUALIZATION.md`
**Purpose:** Design document for visualization approach  
**Contents:**
- Visualization requirements
- Multiple visualization approaches
- Recommended implementation
- User workflow
- Technical specifications

### 3. `Assets/Scripts/Experiment/FlightDataVisualizer.cs`
**Purpose:** Unity component for visualizing planned vs actual paths  
**Features:**
- Load planned path from JSON
- Load actual flight data from JSON
- Render both paths with different colors
- Show deviation indicators
- Toggle visibility controls
- Waypoint markers

---

## How to Use FlightDataVisualizer

### Setup

1. **Add Component to Scene:**
   - Create empty GameObject (e.g., "FlightDataVisualizer")
   - Add `FlightDataVisualizer` component

2. **Configure in Inspector:**
   - **Planned Path JSON Path:** Path to planned path JSON file
   - **Actual Flight JSON Path:** Path to actual flight JSON file
   - **Load On Start:** Automatically load files on Start()
   - Adjust colors, line widths, etc.

3. **Load Data:**
   ```csharp
   var visualizer = GetComponent<FlightDataVisualizer>();
   visualizer.LoadPlannedPath("path/to/planned.json");
   visualizer.LoadActualFlight("path/to/actual.json");
   ```

### Visual Controls

- **Toggle Planned Path:** `visualizer.TogglePlannedPath(true/false)`
- **Toggle Actual Path:** `visualizer.ToggleActualPath(true/false)`
- **Toggle Waypoints:** `visualizer.ToggleWaypoints(true/false)`
- **Clear All:** `visualizer.ClearAll()`

---

## Actual Flight Data Format

The system expects actual flight data in this JSON format:

```json
{
  "flightId": "P01_RoomView_Corridor_20251212_132514",
  "plannedPathId": "P01_RoomView_Corridor_20251212_132514",
  "durationSeconds": 31.2,
  "success": true,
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

**Required Fields:**
- `trajectory[]`: Array of position samples over time
- `waypointReached[]`: Array of waypoint arrival data with deviations

**Optional Fields:**
- `flightId`, `plannedPathId`: For tracking
- `durationSeconds`, `success`: For validation

---

## Visualization Features

### Planned Path
- **Color:** Green (configurable)
- **Style:** Line segments between waypoints
- **Markers:** Spheres at waypoints, Start (white), End (black)

### Actual Path
- **Color:** Blue (configurable)
- **Style:** Continuous line through trajectory points
- **Smooth:** Follows actual flight path

### Deviation Indicators
- **Color:** Green (low deviation) to Red (high deviation)
- **Location:** Lines connecting planned to actual waypoint positions
- **Visibility:** Only shown at waypoints where `waypointReached` data exists

---

## Integration with Study 2 Workflow

### Step 1: User Plans Path
- User creates path in VR
- Path exported as JSON (existing system)
- JSON sent to Poland collaborator

### Step 2: Physical Execution
- Collaborator executes path on physical drone
- Flight data logged and exported as JSON
- JSON returned to Cambridge

### Step 3: Visualization
- User loads planned path JSON
- User loads actual flight JSON
- System displays both paths
- User sees deviations visually

### Step 4: User Adaptation
- User identifies problem areas
- User adjusts waypoints in VR
- User re-submits corrected path
- Process repeats

---

## Next Steps

### Immediate
1. Test `FlightDataVisualizer` with sample data
2. Create UI buttons for loading files
3. Add time slider for playback (optional)

### Future Enhancements
1. **Playback System:** Animate actual path over time
2. **Statistics Display:** Show deviation metrics
3. **Export Comparison:** Save comparison data
4. **2D Top-Down View:** For analysis/debugging
5. **Deviation Heatmap:** Color-code path by deviation

---

## Testing

### Test Data Creation

Create a test actual flight JSON:

```json
{
  "flightId": "test",
  "plannedPathId": "test",
  "durationSeconds": 10.0,
  "success": true,
  "trajectory": [
    {"time": 0.0, "position": {"x": -12.127, "y": 1.0, "z": -2.44}, "velocity": {"x": 0, "y": 0, "z": 0}},
    {"time": 0.1, "position": {"x": -12.0, "y": 1.05, "z": -2.4}, "velocity": {"x": 1.27, "y": 0.5, "z": 0.4}},
    {"time": 0.2, "position": {"x": -11.8, "y": 1.1, "z": -2.35}, "velocity": {"x": 2.0, "y": 0.5, "z": 0.5}}
  ],
  "waypointReached": []
}
```

### Test Procedure

1. Load a planned path JSON (from existing experiment data)
2. Create test actual flight JSON with similar coordinates
3. Load both in FlightDataVisualizer
4. Verify both paths render correctly
5. Test toggle controls
6. Verify deviation lines (if waypointReached data provided)

---

## Notes

- The visualization system is designed to be non-intrusive (doesn't interfere with existing path planning)
- Can be enabled/disabled as needed
- Works with existing JSON export format (no changes needed)
- Actual flight JSON format is new and needs to be agreed upon with collaborator

---

**Status:** Basic implementation complete. Ready for testing and refinement.
