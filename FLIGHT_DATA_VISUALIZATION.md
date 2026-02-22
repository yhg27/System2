# Flight Data Visualization - Design Document

**Purpose:** Visualize actual drone flight data alongside planned path for comparison and user feedback

---

## 1. VISUALIZATION REQUIREMENTS

### 1.1 Core Requirements

1. **Display Planned Path** (from JSON)
   - Waypoints as spheres/markers
   - Path segments as lines
   - Start/End points clearly marked

2. **Display Actual Flight Path** (from returned data)
   - Trajectory as continuous line
   - Position samples as points
   - Time-based coloring (optional)

3. **Comparison Visualization**
   - Overlay both paths
   - Deviation indicators
   - Distance measurements

4. **Interactive Features**
   - Toggle planned vs actual
   - Playback with time slider
   - Zoom/pan controls

---

## 2. VISUALIZATION APPROACHES

### 2.1 Approach 1: Line Renderer Overlay (Recommended)

**Implementation:**
- Use Unity's `LineRenderer` components
- Planned path: Green/yellow line
- Actual path: Blue/red line
- Waypoints: Colored spheres

**Pros:**
- Simple to implement
- Good performance
- Clear visual distinction

**Cons:**
- Limited interactivity
- Basic deviation visualization

### 2.2 Approach 2: 3D Trail System

**Implementation:**
- Use particle system or trail renderer
- Color-coded by time or deviation
- Animated playback

**Pros:**
- Dynamic, engaging visualization
- Time-based coloring shows flight progression
- Good for presentations

**Cons:**
- More complex implementation
- Higher performance cost

### 2.3 Approach 3: Deviation Heatmap

**Implementation:**
- Calculate deviation at each point
- Color-code by deviation magnitude
- Show deviation vectors

**Pros:**
- Quantitative deviation visualization
- Easy to identify problem areas
- Good for analysis

**Cons:**
- Requires deviation calculation
- More complex rendering

### 2.4 Approach 4: Hybrid (Recommended for Study 2)

**Implementation:**
- Line renderers for paths
- Deviation indicators at key points
- Time slider for playback
- Toggle visibility

**Pros:**
- Balanced functionality
- Good for user feedback
- Supports iteration workflow

**Cons:**
- Moderate complexity

---

## 3. RECOMMENDED IMPLEMENTATION

### 3.1 Component Structure

```
FlightPathVisualizer (GameObject)
├── PlannedPathRenderer (LineRenderer)
│   └── WaypointMarkers (GameObject[])
├── ActualPathRenderer (LineRenderer)
│   └── PositionSamples (GameObject[])
├── DeviationIndicators (GameObject[])
└── UI Controls
    ├── Toggle Planned Path
    ├── Toggle Actual Path
    ├── Time Slider
    └── Deviation Display
```

### 3.2 Visual Design

**Planned Path:**
- Color: Green (`#00FF00`) or Yellow (`#FFFF00`)
- Line width: 0.05m
- Waypoints: Spheres, 0.2m radius
- Start: White sphere
- End: Black sphere

**Actual Path:**
- Color: Blue (`#0080FF`) or Red (`#FF0000`)
- Line width: 0.03m
- Position samples: Small spheres, 0.1m radius
- Time-based: Gradient from start (light) to end (dark)

**Deviation Indicators:**
- Lines connecting planned to actual at waypoints
- Color: Red (high deviation) to Green (low deviation)
- Length proportional to deviation

### 3.3 Data Structure for Actual Flight

**JSON Format (returned from Poland):**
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
  ],
  "collisions": [],
  "errors": []
}
```

---

## 4. IMPLEMENTATION PLAN

### Phase 1: Basic Visualization
1. Load planned path from JSON
2. Render planned path with LineRenderer
3. Display waypoints as spheres
4. Basic UI toggles

### Phase 2: Actual Path Import
1. JSON import system for actual flight data
2. Render actual path with LineRenderer
3. Display position samples
4. Overlay both paths

### Phase 3: Comparison Features
1. Deviation calculation
2. Deviation indicators
3. Distance measurements
4. Statistics display

### Phase 4: Interactive Features
1. Time slider for playback
2. Toggle visibility
3. Zoom/pan controls
4. Export comparison data

---

## 5. USER WORKFLOW (Study 2)

### Step 1: User Plans Path in VR
- User creates path
- Path exported as JSON
- JSON sent to Poland

### Step 2: Physical Drone Execution
- Collaborator executes path
- Actual flight data logged
- Flight data returned as JSON

### Step 3: Visualization in VR
- User loads planned path JSON
- User loads actual flight JSON
- System displays both paths
- User sees deviations

### Step 4: User Adaptation
- User identifies problem areas
- User adjusts waypoints
- User re-submits corrected path
- Process repeats

---

## 6. TECHNICAL SPECIFICATIONS

### 6.1 Performance Targets
- 60+ FPS in VR
- Support 1000+ trajectory points
- Smooth line rendering
- Minimal memory overhead

### 6.2 Data Limits
- Max trajectory points: 10,000
- Max waypoints: 100
- Update rate: Real-time or playback

### 6.3 VR Considerations
- Large enough markers for visibility
- Clear color contrast
- Smooth animations
- Comfortable viewing distance

---

## 7. ALTERNATIVE: 2D TOP-DOWN VIEW

For analysis/debugging, consider 2D top-down view:
- XZ plane projection
- Clearer deviation visualization
- Easier to see path geometry
- Can be displayed on UI panel

---

**Next Steps:**
1. Implement basic planned path visualization
2. Add actual path import system
3. Create comparison visualization
4. Add interactive controls
