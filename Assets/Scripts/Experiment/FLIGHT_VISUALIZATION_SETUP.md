# Flight Path Visualization Setup Guide

## Overview
This system allows users to compare their **planned path** (cyan) with the **actual flight path** (red) from a real drone execution. This is used in User Study 2 for iterative path refinement.

## Workflow

1. **User plans path in VR** → Cyan pathway is automatically displayed
2. **User submits path** → Coordinates exported to JSON
3. **Collaborator executes with real drone** → Returns actual flight JSON
4. **User loads actual flight JSON** → Red pathway appears alongside cyan
5. **User compares and adapts** → Can modify waypoints and re-submit

## Setup Instructions

### 1. Add FlightDataVisualizer to Scene

1. In **Hierarchy**, create an empty GameObject: `Right-click → Create Empty`
2. Rename it to **`FlightVisualizer`**
3. Add the component: **`FlightDataVisualizer`**
4. Configure in Inspector:
   - **Load Planned From Current Session**: ✅ `true` (auto-loads current path)
   - **Planned Path Color**: `(0, 0.7, 0.7)` - Cyan (matches existing path renderer)
   - **Actual Path Color**: `(1, 0, 0)` - Red
   - **Path Line Width**: `0.05` (adjust as needed)
   - **Show Planned Path**: ✅ `true`
   - **Show Actual Path**: ✅ `true`

### 2. Add Load Button to Wrist Menu

1. Open your wrist menu prefab/GameObject
2. Add a new button called **`LoadFlightDataButton`**
3. Style it like your other buttons (same size, colors, etc.)
4. Add the **`LoadActualFlightButton`** component to the button GameObject
5. In Inspector:
   - **Visualizer**: Drag `FlightVisualizer` GameObject
   - **Default Folder**: Leave empty or set path to flight data folder
   - **File Extension**: `*.json`
   - **Status Text**: (Optional) Assign a TextMeshProUGUI for feedback

### 3. File Loading Options

#### Option A: Fixed File Path (Recommended for VR)
1. Set the file path in the Inspector:
   - In `LoadActualFlightButton`, set **Default Folder** to the folder containing flight JSON files
   - The system will automatically load the most recent JSON file

#### Option B: Persistent Data Path (Quest 2)
The system automatically searches:
- `Application.persistentDataPath/FlightData/`
- `Application.persistentDataPath/ActualFlights/`

Place your flight JSON files in one of these folders on the Quest 2.

#### Option C: Manual Path Input (Advanced)
Create a UI input field and connect it to `LoadActualFlightButton.SetFilePath()` method.

## JSON Format Support

### Simple Format (From Collaborator)
The system supports the simple array format:
```json
[
  {"x": 2.2262, "y": 0.7883, "z": 0.0983, "t": 0.0},
  {"x": 2.2371, "y": 0.6897, "z": 0.1107, "t": 0.1},
  ...
]
```

### Complex Format (Future)
Also supports more detailed format with waypoint matching:
```json
{
  "flightId": "...",
  "trajectory": [
    {"time": 0.0, "position": {"x": 2.2262, "y": 0.7883, "z": 0.0983}, "velocity": {...}},
    ...
  ],
  "waypointReached": [...]
}
```

## Visual Features

### Planned Path (Cyan)
- Automatically loaded from current session
- Shows all waypoints and segments
- Color: `(0, 0.7, 0.7)` - Cyan
- Persists when actual path is loaded

### Actual Path (Red)
- Loaded from JSON file
- Shows complete trajectory as continuous line
- Color: `(1, 0, 0)` - Red
- Rendered alongside planned path

### Waypoint Markers
- Start point: White marker
- Waypoints: Yellow markers
- End point: Black marker

## Usage

### During Experiment

1. **Plan your path** → Cyan pathway appears automatically
2. **Submit path** → JSON exported with coordinates
3. **Wait for collaborator** → Real drone executes path
4. **Receive flight JSON** → Place file in accessible location
5. **Press "Load Flight Data" button** → Red pathway appears
6. **Compare paths** → See deviations between planned and actual
7. **Adapt if needed** → Modify waypoints and re-submit

### Testing in Editor

1. Create a test JSON file with the simple format (see example above)
2. Place it in `Assets/` or set path in Inspector
3. Press Play
4. Plan a path (cyan appears)
5. Press "Load Flight Data" button
6. Red path should appear alongside cyan

## Troubleshooting

### Planned Path Not Showing
- Check `Load Planned From Current Session` is `true`
- Ensure you have a completed route in `FlightPathManager`
- Check Console for errors

### Actual Path Not Loading
- Verify JSON file exists at specified path
- Check JSON format matches expected structure
- Look for parsing errors in Console
- Ensure file is readable (not locked by another process)

### Paths Overlapping/Confusing
- Adjust `Path Line Width` to make paths more distinct
- Use `Toggle Planned Path` / `Toggle Actual Path` to hide/show individually
- Adjust colors in Inspector if needed

### File Not Found on Quest 2
- Use `adb push` to transfer JSON files:
  ```bash
  adb push example_path1.json /sdcard/Android/data/com.YourCompany.VRTestProject/files/FlightData/
  ```
- Or use the persistent data path folders

## API Reference

### FlightDataVisualizer Methods

```csharp
// Load planned path from JSON file
visualizer.LoadPlannedPath(string jsonPath);

// Load planned path from current session (automatic)
visualizer.LoadPlannedPathFromCurrentSession();

// Load actual flight from JSON file
visualizer.LoadActualFlight(string jsonPath);

// Toggle visibility
visualizer.TogglePlannedPath(bool show);
visualizer.ToggleActualPath(bool show);
visualizer.ToggleWaypoints(bool show);

// Clear all visualizations
visualizer.ClearAll();
```

### LoadActualFlightButton Methods

```csharp
// Load from specific path
button.LoadFlightDataFromPath(string filePath);

// Set file path (for UI input field)
button.SetFilePath(string filePath);
```

## Integration with Experiment System

The visualization system works alongside `ExperimentDataManager`:
- Planned path is automatically extracted from current `FlightPathManager` route
- No need to manually export/import planned path JSON
- Actual path is loaded separately from collaborator's JSON

## Notes

- **Coordinate System**: Both paths use Unity's coordinate system (1 unit = 1 meter)
- **Origin Alignment**: Ensure collaborator uses same origin as VR scene
- **Time Synchronization**: Time values (`t`) in JSON are used for trajectory ordering, not visualization timing
- **Performance**: Large trajectory files (>1000 points) may impact performance; consider downsampling
