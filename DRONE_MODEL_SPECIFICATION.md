# Drone Model Replacement - Technical Specification Document

**Version:** 1.0  
**Date:** 2026-01-14  
**Project:** System2 - VR Drone Path Planning System  
**Unity Version:** (Check ProjectSettings/ProjectVersion.txt)

---

## 1. EXECUTIVE SUMMARY

This document specifies the technical requirements for replacing the current drone 3D model in the Unity VR application. The replacement model must maintain compatibility with existing collision detection, animation systems, and visual rendering pipelines.

**Current Model Source:** Unity Asset Store - "Simple Drone" (Product ID: 190684)  
**Target Location:** `Assets/Drone/Art/model/drone.fbx`

---

## 2. FILE FORMAT SPECIFICATIONS

### 2.1 Primary Format
- **Format:** FBX (Autodesk FBX)
- **Version:** FBX 2014 or later (compatible with Unity 2021.3+)
- **Alternative Formats:** OBJ (acceptable but not preferred)

### 2.2 Export Settings
- **Units:** Meters (1 Unity unit = 1 meter)
- **Scale:** 1:1 (no scaling applied during export)
- **Coordinate System:** 
  - **Up Axis:** Y-up (Unity standard)
  - **Forward Axis:** Z-forward
  - **Right Axis:** X-right
- **Axis Conversion:** None (model should already be in Unity's coordinate system)

### 2.3 File Naming
- **Primary File:** `drone.fbx`
- **Location:** `Assets/Drone/Art/model/drone.fbx`
- **Case Sensitivity:** Lowercase (Unity is case-sensitive on some platforms)

---

## 3. PHYSICAL DIMENSIONS

### 3.1 Critical Dimensions
- **Total Diameter:** 0.8 meters (80 cm) - **MUST MATCH EXACTLY**
- **Collision Radius:** 0.45 meters (45 cm) - used by collision detection system
- **Height:** Variable (should be proportional to 0.8m diameter)

### 3.2 Scale Reference
The collision detection system uses a hardcoded radius of **0.45m** (45 cm) for:
- Waypoint placement validation
- Path segment collision checking
- Obstacle avoidance calculations

**Code Reference:** `Assets/Scripts/Points/PointPlacementManager.cs:57`
```csharp
[SerializeField] private float _droneRadius = 0.45f; // 45 cm safety buffer (0.8m drone diameter / 2 + safety margin)
```

**Important:** If the new model has a different diameter, the `_droneRadius` value in `PointPlacementManager.cs` must be updated accordingly.

### 3.3 Pivot Point
- **Recommended:** Center of mass or geometric center
- **Alternative:** Bottom-center (for landing reference)
- **Position:** (0, 0, 0) in model space

---

## 4. MODEL STRUCTURE & HIERARCHY

### 4.1 Required Hierarchy

The model must be structured as a hierarchical FBX with the following organization:

```
drone (Root GameObject)
├── drone (Main Body Mesh)
│   └── [MeshFilter + MeshRenderer with 2 materials]
├── Propeller_1 (Child GameObject)
│   ├── [MeshFilter + MeshRenderer]
│   └── [Animator Component - Optional]
├── Propeller_2 (Child GameObject)
│   ├── [MeshFilter + MeshRenderer]
│   └── [Animator Component - Optional]
├── Propeller_3 (Child GameObject)
│   ├── [MeshFilter + MeshRenderer]
│   └── [Animator Component - Optional]
├── Propeller_4 (Child GameObject)
│   ├── [MeshFilter + MeshRenderer]
│   └── [Animator Component - Optional]
└── stand (Landing Gear - Optional)
    └── [MeshFilter + MeshRenderer]
```

### 4.2 GameObject Naming Conventions
- **Root:** `drone` (lowercase)
- **Main Body:** `drone` (same as root)
- **Propellers:** `Propeller_1`, `Propeller_2`, `Propeller_3`, `Propeller_4` (or similar naming)
- **Stand:** `stand` (lowercase)

**Note:** Unity will preserve hierarchy names from the FBX file. Exact naming is not critical, but consistency helps.

### 4.3 Transform Requirements
- **Root Transform:**
  - Position: (0, 0, 0)
  - Rotation: (0, 0, 0, 1) - Quaternion identity
  - Scale: (1, 1, 1)

- **Child Transforms:**
  - All children should be positioned relative to root
  - No rotation on child meshes unless required for animation
  - Uniform scale (1, 1, 1) preferred

---

## 5. MESH SPECIFICATIONS

### 5.1 Geometry Requirements
- **Polygon Type:** Triangles (quads will be triangulated)
- **Vertex Weld:** Enabled (welded vertices preferred)
- **Normal Calculation:** Smooth normals (60° smoothing angle)
- **UV Mapping:** Required (at least one UV channel)
- **Tangents:** Calculated automatically by Unity (Tangent Space mode)

### 5.2 Mesh Optimization
- **Compression:** None (meshCompression: 0)
- **Read/Write Enabled:** No (isReadable: 0) - for performance
- **Index Format:** Auto (16-bit or 32-bit based on vertex count)
- **Blend Shapes:** Not required
- **Skinning:** Not required (static mesh)

### 5.3 Polygon Count Guidelines
- **Target:** Low to medium poly (optimized for real-time VR)
- **Main Body:** 500-2000 triangles recommended
- **Per Propeller:** 100-500 triangles recommended
- **Total:** < 5000 triangles for entire model

### 5.4 Mesh Quality
- **Clean Geometry:** No non-manifold edges, no duplicate vertices
- **Proper Topology:** Quads preferred in source, will be triangulated
- **No Overlapping Faces:** Ensure no z-fighting issues
- **Closed Geometry:** All meshes should be watertight (no holes)

---

## 6. MATERIAL SPECIFICATIONS

### 6.1 Material Import Settings
- **Import Mode:** Standard (MaterialName)
- **Material Naming:** Based on texture name (MaterialName)
- **Material Search:** Local Material Folder
- **Material Location:** Use External Materials (Unity will create .mat files)

### 6.2 Material Requirements
- **Main Body:** 2 material slots (multi-material support)
- **Propellers:** 1 material slot each
- **Stand:** 1 material slot

### 6.3 Material Properties
- **Shader:** Standard Unity shaders (URP/Lit compatible)
- **Albedo/Diffuse:** Required texture or color
- **Normal Maps:** Optional but recommended
- **Metallic/Smoothness:** Optional
- **Emission:** Optional (for lights/indicators)

### 6.4 Texture Requirements
- **Format:** PNG, TGA, or JPG
- **Resolution:** 512x512 to 2048x2048 (power of 2)
- **Color Space:** sRGB for albedo, Linear for normal/metallic
- **Compression:** Unity will handle compression automatically

### 6.5 Material Naming
Materials will be auto-generated by Unity. If you want specific names:
- `drone_body.mat` (main body)
- `drone_propeller.mat` (propellers)
- `drone_stand.mat` (landing gear)

---

## 7. ANIMATION SPECIFICATIONS (OPTIONAL)

### 7.1 Propeller Animation
The current model supports propeller rotation animation. If you want to include this:

- **Animation Type:** Generic (not Humanoid)
- **Animation Clip:** "Fan Rotation"
- **Rotation Axis:** Local Z-axis (propeller spins around its forward axis)
- **Animation:** Continuous rotation (360° loop)
- **Controller:** Unity will create an Animator Controller automatically

### 7.2 Animation Import Settings
- **Import Animation:** Yes (if animations included)
- **Bake Animations:** No
- **Resample Curves:** Yes
- **Compression:** Optimal
- **Rotation Error:** 0.5
- **Position Error:** 0.5
- **Scale Error:** 0.5

### 7.3 Animation Requirements
- **Bones/Joints:** Not required (simple rotation transforms)
- **Root Motion:** Not required
- **Constraints:** Not required

**Note:** Animation is optional. The system works with or without animated propellers.

---

## 8. UNITY IMPORT SETTINGS

### 8.1 Model Import Settings (Reference)

These are the current import settings. The new model should import correctly with these defaults:

```yaml
ModelImporter:
  globalScale: 1
  useFileUnits: 1          # Use file's original units
  useFileScale: 1          # Preserve original scale
  meshCompression: 0       # No compression
  addColliders: 0          # Don't add colliders (handled separately)
  useSRGBMaterialColor: 1
  sortHierarchyByName: 0
  importVisibility: 0
  importBlendShapes: 0
  importCameras: 0
  importLights: 0
  weldVertices: 1         # Weld duplicate vertices
  keepQuads: 0            # Triangulate quads
  preserveHierarchy: 0    # Flatten if possible
```

### 8.2 Mesh Import Settings
```yaml
meshes:
  lODScreenPercentages: []    # No LOD levels
  globalScale: 1
  meshCompression: 0
  addColliders: 0
  useSRGBMaterialColor: 1
  sortHierarchyByName: 0
  importVisibility: 0
  importBlendShapes: 0
  useFileUnits: 1
  keepQuads: 0
  weldVertices: 1
  preserveHierarchy: 0
```

### 8.3 Tangent Space Settings
```yaml
tangentSpace:
  normalSmoothAngle: 60        # 60-degree smoothing
  normalImportMode: 0          # Calculate normals
  tangentImportMode: 3         # Calculate tangents
  normalCalculationMode: 4     # Area and angle weighted
```

---

## 9. RENDERING SPECIFICATIONS

### 9.1 Renderer Components
Each mesh requires:
- **MeshFilter:** References the mesh asset
- **MeshRenderer:** Handles rendering with materials

### 9.2 Renderer Settings
- **Cast Shadows:** Yes (m_CastShadows: 1)
- **Receive Shadows:** Yes (m_ReceiveShadows: 1)
- **Light Probes:** Blend Probes (m_LightProbeUsage: 1)
- **Reflection Probes:** Blend Probes (m_ReflectionProbeUsage: 1)
- **Motion Vectors:** Per Object Motion
- **Dynamic Occlusion:** Enabled

### 9.3 Lighting
- **Global Illumination:** Receive Global Illumination (Light Probes)
- **Contribute GI:** No (not a static object)
- **Scale in Lightmap:** 1.0
- **Auto UV:** Enabled (max distance: 0.5, max angle: 89°)

---

## 10. COLLISION DETECTION INTEGRATION

### 10.1 Collision System
The drone model does NOT require built-in colliders. Collision detection is handled programmatically:

- **Placement Validation:** Uses sphere overlap checks (0.45m radius)
- **Path Validation:** Uses capsule checks along flight paths
- **Obstacle Detection:** Physics.OverlapSphere and Physics.CheckCapsule

### 10.2 Collision Radius
**Critical Value:** 0.45 meters (45 cm)

This value is used in:
- `PointPlacementManager.cs` - Waypoint placement validation
- `PathModeController.cs` - Segment collision checking
- `ObstacleHighlighter.cs` - Visual feedback for blocked areas

**If your model has a different size, update:**
```csharp
// In Assets/Scripts/Points/PointPlacementManager.cs
[SerializeField] private float _droneRadius = 0.45f; // Update this value
```

### 10.3 Collision Layer
- **Layer:** Default (Layer 0)
- **Layer Mask:** Environment layer (configurable in PointPlacementManager)

---

## 11. PREFAB STRUCTURE

### 11.1 Prefab Requirements
After import, the model will be used to create prefab variants:
- Base prefab: `Assets/Drone/prefab/drone.prefab`
- Color variants: `drone blue.prefab`, `drone Black.prefab`, etc.

### 11.2 Prefab Components
The prefab structure includes:
- Root GameObject with Transform
- Child GameObjects for each mesh part
- MeshFilter components (one per mesh)
- MeshRenderer components (one per mesh)
- Optional Animator components (for propellers)

### 11.3 Material Variants
The system supports multiple color variants. Materials are stored in:
- `Assets/Drone/Art/material/blue.mat`
- `Assets/Drone/Art/material/black.mat`
- `Assets/Drone/Art/material/green.mat`
- etc.

These are applied via prefab variants, not model changes.

---

## 12. TESTING & VALIDATION CHECKLIST

### 12.1 Import Validation
- [ ] Model imports without errors
- [ ] Scale is correct (0.8m diameter when measured in Unity)
- [ ] Hierarchy is preserved correctly
- [ ] All meshes are visible
- [ ] Materials are assigned correctly
- [ ] No missing texture warnings

### 12.2 Visual Validation
- [ ] Model appears correctly in Scene view
- [ ] Model appears correctly in Game view
- [ ] Shadows cast correctly
- [ ] Model receives lighting properly
- [ ] Materials render with correct colors/textures

### 12.3 Functional Validation
- [ ] Drone spawns correctly in VR scene
- [ ] Collision detection works (try placing waypoints near obstacles)
- [ ] Path following works (drone follows waypoint path)
- [ ] Propeller animation works (if included)
- [ ] Model scales correctly if `_droneScale` is modified

### 12.4 Performance Validation
- [ ] Frame rate remains stable with new model
- [ ] No performance warnings in Unity Profiler
- [ ] Model renders efficiently in VR (90+ FPS target)

---

## 13. DELIVERABLES

### 13.1 Required Files
1. **Primary Model:** `drone.fbx` (or `drone.obj` if FBX unavailable)
2. **Textures:** All texture files referenced by materials
3. **Documentation:** Any special notes about the model

### 13.2 Optional Files
1. **Source Files:** Original modeling software files (.blend, .max, .ma, etc.)
2. **Reference Images:** Orthographic views or renders
3. **Animation Files:** Separate animation files if not embedded in FBX

### 13.3 File Organization
```
Assets/Drone/Art/
├── model/
│   └── drone.fbx          # Main model file
├── material/
│   ├── drone_body.mat     # Materials (auto-generated or provided)
│   ├── drone_propeller.mat
│   └── drone_stand.mat
└── [textures if separate]
    ├── drone_diffuse.png
    ├── drone_normal.png
    └── ...
```

---

## 14. KNOWN ISSUES & TROUBLESHOOTING

### 14.1 Common Import Issues

**Issue:** Model appears too large/small in Unity
- **Solution:** Check that model is exported at 1:1 scale in meters. Verify `useFileUnits: 1` and `useFileScale: 1` in import settings.

**Issue:** Model is rotated incorrectly
- **Solution:** Ensure model uses Y-up coordinate system. Check axis conversion settings in FBX export.

**Issue:** Materials are missing or incorrect
- **Solution:** Verify material import mode is set to "Standard (MaterialName)" and materials are in the correct location.

**Issue:** Hierarchy is flattened
- **Solution:** Check `preserveHierarchy: 0` setting. If hierarchy is needed, set to 1 or ensure proper grouping in source file.

### 14.2 Collision Detection Issues

**Issue:** Waypoints can be placed inside obstacles
- **Solution:** Verify `_droneRadius` in `PointPlacementManager.cs` matches actual model size.

**Issue:** Path segments are incorrectly blocked
- **Solution:** Check that collision radius accounts for model's largest dimension (including propellers).

---

## 15. CODE INTEGRATION NOTES

### 15.1 Files That Reference the Drone Model

1. **`Assets/Scripts/Points/DronePathFollower.cs`**
   - References: `_dronePrefab` (GameObject)
   - Uses: `_droneScale` for size adjustment
   - Uses: `_droneOffset` for position adjustment

2. **`Assets/Scripts/Points/PointPlacementManager.cs`**
   - References: `_droneRadius` for collision detection
   - **Action Required:** Update if model size changes

3. **`Assets/Scenes/SampleScene.unity`**
   - Contains scene-specific drone prefab references
   - May need updating if prefab structure changes

### 15.2 No Code Changes Required If...
- Model maintains 0.8m diameter
- Hierarchy structure is similar
- Material slots match (or fewer)

### 15.3 Code Changes Required If...
- Model has different diameter → Update `_droneRadius`
- Model structure is significantly different → May need prefab adjustments
- Material count changes → Update material assignments

---

## 16. CONTACT & SUPPORT

### 16.1 Technical Questions
For questions about this specification, contact the development team.

### 16.2 Model Delivery
Deliver the model file(s) to:
- **Location:** `Assets/Drone/Art/model/`
- **Format:** FBX preferred, OBJ acceptable
- **Naming:** `drone.fbx`

### 16.3 Testing Support
After delivery, coordinate with the development team for:
- Import testing
- Visual validation
- Functional testing in VR environment
- Performance profiling

---

## APPENDIX A: CURRENT MODEL REFERENCE

### A.1 Current Model Details
- **Source:** Unity Asset Store
- **Package:** "Simple Drone"
- **Product ID:** 190684
- **Version:** 1.0
- **Upload ID:** 429130

### A.2 Current Model Structure
- **Root:** "drone" GameObject
- **Children:** 4 propellers, 1 stand
- **Materials:** 2 materials on main body, 1 per propeller
- **Animation:** Propeller rotation (optional)

### A.3 Current Import Settings
See Section 8 for detailed import settings reference.

---

## APPENDIX B: UNITY VERSION COMPATIBILITY

### B.1 Tested Unity Versions
- Unity 2021.3 LTS (recommended)
- Unity 2022.x (should work)
- Unity 2023.x (should work)

### B.2 Render Pipeline
- **Current:** Universal Render Pipeline (URP)
- **Materials:** Must be URP-compatible
- **Shaders:** URP/Lit shader family

---

## APPENDIX C: VR PLATFORM CONSIDERATIONS

### C.1 Target Platforms
- **Primary:** Meta Quest 2/3 (Android/OpenGL ES)
- **Secondary:** PC VR (Windows/OpenXR)

### C.2 Performance Targets
- **Frame Rate:** 90 FPS (Quest 2/3)
- **Draw Calls:** Minimize (batching preferred)
- **Poly Count:** < 5000 triangles total
- **Texture Memory:** < 10 MB total

### C.3 Optimization Recommendations
- Use texture atlasing if possible
- Keep polygon count low
- Avoid complex shaders
- Test on target hardware

---

**Document End**

---

*This specification is subject to updates. Please check for the latest version before beginning work.*
