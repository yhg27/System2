# Origin Transformation Options

## Overview

Options for moving the coordinate system origin (e.g., to Start Point) for easier coordinate handling and visualization.

---

## 1. OPTION 1: Transform at Export (JSON Level)

**Approach:** Transform coordinates when exporting JSON, keeping Unity scene unchanged.

### Implementation

Add transformation to `ExperimentDataManager.cs` before JSON export:

```csharp
private Vector3 TransformToStartPointOrigin(Vector3 worldPos, Vector3 startPos)
{
    return worldPos - startPos;  // Subtract start position
}

// In SaveTrialData():
var startPos = pathMetrics.startPosition;
var transformedWaypoints = _waypoints.Select(w => new WaypointData
{
    id = w.id,
    position = TransformToStartPointOrigin(w.position, startPos),
    type = w.type,
    yaw = w.yaw,
    timestamp = w.timestamp,
    wasDeleted = w.wasDeleted
}).ToList();
```

### Pros
- Unity scene stays unchanged
- Easy to implement
- No impact on existing systems
- Can export both formats (original + transformed)

### Cons
- Requires maintaining two coordinate systems
- Need to document which format is used
- Import system needs to know which format

### Use Case
- If collaborator prefers origin at Start Point
- If you want to keep Unity scene as-is
- If you need both formats

---

## 2. OPTION 2: Transform at Import (Visualization Level)

**Approach:** Transform coordinates when loading JSON for visualization, keeping export unchanged.

### Implementation

In `FlightDataVisualizer.cs`:

```csharp
private Vector3 TransformFromStartPointOrigin(Vector3 relativePos, Vector3 startPos)
{
    return relativePos + startPos;  // Add start position back
}

// When loading planned path:
if (useStartPointOrigin)
{
    var startPos = _plannedPath.pathMetrics.startPosition;
    foreach (var waypoint in _plannedPath.detailedWaypoints)
    {
        waypoint.position = TransformFromStartPointOrigin(waypoint.position, startPos);
    }
}
```

### Pros
- Export format stays standard (Unity world coordinates)
- Visualization can use any origin
- No changes to existing export system
- Flexible (can transform to any origin)

### Cons
- Transformation happens at visualization time
- Need to store original start position
- Slightly more complex visualization code

### Use Case
- If you want standard export but flexible visualization
- If different visualizations need different origins
- If you want to keep export format consistent

---

## 3. OPTION 3: Transform Scene Objects (Unity Level)

**Approach:** Move all scene objects so Start Point is at (0, 0, 0) in Unity.

### Implementation

1. **Get Start Point position:**
   ```csharp
   var startPoint = FindObjectOfType<StartEndPoint>();
   Vector3 startPos = startPoint.Position;
   ```

2. **Move all objects:**
   ```csharp
   // Move all waypoints
   foreach (var waypoint in allWaypoints)
   {
       waypoint.transform.position -= startPos;
   }
   
   // Move environment
   environment.transform.position -= startPos;
   
   // Move Start/End points
   startPoint.transform.position -= startPos;
   endPoint.transform.position -= startPos;
   ```

### Pros
- Unity origin IS the Start Point
- No transformation needed anywhere
- Simplest for collaborator (origin = Start Point)
- All coordinates relative to Start Point

### Cons
- **Major change** to Unity scene
- Need to move all objects
- Risk of breaking existing systems
- Hard to revert

### Use Case
- If you want permanent change
- If Start Point origin is preferred long-term
- If you're willing to modify scene structure

---

## 4. OPTION 4: Virtual Origin (Transform Wrapper)

**Approach:** Create a wrapper transform that acts as new origin, without moving objects.

### Implementation

```csharp
public class OriginTransform : MonoBehaviour
{
    [SerializeField] private Transform _virtualOrigin;
    [SerializeField] private Vector3 _originOffset;
    
    public Vector3 ToWorldSpace(Vector3 localPos)
    {
        return localPos + _originOffset;
    }
    
    public Vector3 ToLocalSpace(Vector3 worldPos)
    {
        return worldPos - _originOffset;
    }
    
    public void SetOriginToStartPoint()
    {
        var startPoint = FindObjectOfType<StartEndPoint>();
        if (startPoint != null)
        {
            _originOffset = startPoint.Position;
        }
    }
}
```

### Pros
- No scene changes
- Flexible (can change origin anytime)
- Easy to toggle
- Works with existing systems

### Cons
- Requires wrapper code everywhere
- More complex coordinate handling
- Need to remember to use wrapper

### Use Case
- If you want flexible origin without scene changes
- If you need to switch origins dynamically
- If you want to keep scene intact

---

## 5. OPTION 5: Coordinate System Documentation + Transformation Guide

**Approach:** Keep Unity origin as-is, provide transformation functions in documentation.

### Implementation

In `JSON_FORMAT_SPECIFICATION.md`, add:

```python
def unity_to_start_origin(unity_pos, start_pos):
    """Convert Unity coordinates to Start Point origin."""
    return {
        "x": unity_pos["x"] - start_pos["x"],
        "y": unity_pos["y"] - start_pos["y"],
        "z": unity_pos["z"] - start_pos["z"]
    }

def start_origin_to_unity(relative_pos, start_pos):
    """Convert Start Point origin coordinates to Unity."""
    return {
        "x": relative_pos["x"] + start_pos["x"],
        "y": relative_pos["y"] + start_pos["y"],
        "z": relative_pos["z"] + start_pos["z"]
    }
```

### Pros
- No code changes needed
- Flexible (collaborator can choose)
- Well-documented
- No risk of breaking systems

### Cons
- Collaborator must implement transformation
- Two coordinate systems to manage
- Potential for errors

### Use Case
- If you want maximum flexibility
- If collaborator prefers different origin
- If you want to avoid code changes

---

## RECOMMENDATION

### For Study 2: **Option 2 (Transform at Import/Visualization)**

**Why:**
1. **Keeps export standard** - JSON files remain in Unity world coordinates
2. **Flexible visualization** - Can visualize with any origin
3. **No scene changes** - Unity scene stays as-is
4. **Easy to implement** - Simple transformation in visualization code
5. **Reversible** - Can easily switch between origins

### Implementation Steps

1. **Add origin selection to FlightDataVisualizer:**
   ```csharp
   [Header("Origin Settings")]
   [SerializeField] private bool _useStartPointOrigin = false;
   [SerializeField] private Vector3 _customOrigin = Vector3.zero;
   ```

2. **Transform coordinates when loading:**
   ```csharp
   private Vector3 ApplyOriginTransform(Vector3 position)
   {
       if (_useStartPointOrigin && _plannedPath != null)
       {
           return position - _plannedPath.pathMetrics.startPosition;
       }
       else if (_useCustomOrigin)
       {
           return position - _customOrigin;
       }
       return position;  // Use Unity origin
   }
   ```

3. **Apply to all positions:**
   - Waypoints
   - Trajectory points
   - Start/End points

### Alternative: Option 5 (Documentation Only)

If you prefer no code changes, provide transformation functions in the JSON specification document. Collaborator can transform coordinates on their end.

---

## COMPARISON TABLE

| Option | Code Changes | Scene Changes | Flexibility | Complexity | Risk |
|--------|-------------|---------------|-------------|------------|------|
| 1. Transform at Export | Medium | None | Low | Low | Low |
| 2. Transform at Import | Low | None | High | Low | Low |
| 3. Transform Scene | High | Major | Low | Medium | High |
| 4. Virtual Origin | Medium | None | High | Medium | Medium |
| 5. Documentation Only | None | None | High | Low | None |

---

## QUICK IMPLEMENTATION (Option 2)

Add this to `FlightDataVisualizer.cs`:

```csharp
[Header("Origin Settings")]
[SerializeField] private bool _useStartPointAsOrigin = false;

private Vector3 TransformPosition(Vector3 worldPos)
{
    if (_useStartPointAsOrigin && _plannedPath != null)
    {
        Vector3 startPos = _plannedPath.pathMetrics.startPosition;
        return worldPos - startPos;  // Relative to start point
    }
    return worldPos;  // Unity world coordinates
}
```

Then apply `TransformPosition()` to all positions before rendering.

---

**Recommendation:** Use Option 2 for flexibility with minimal risk.
