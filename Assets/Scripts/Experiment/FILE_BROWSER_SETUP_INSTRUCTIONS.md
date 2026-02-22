# File Browser UI Setup Instructions

## Quick Setup (Automatic)

### Step 1: Add Setup Script to WristUICanvas

1. In Unity, select **WristUICanvas** in the Hierarchy
2. Add Component → Search for **`FlightDataFileBrowserSetup`**
3. In Inspector:
   - ✅ Check **"Setup On Start"** if you want it to create automatically when scene starts
   - OR click **"Setup File Browser UI"** in the context menu (right-click component)

### Step 2: Verify Setup

1. Enter Play mode
2. The file browser UI will be created automatically
3. It will be hidden by default
4. When you click "Load Flight Data" button, the browser will open

---

## Manual Setup (If Automatic Doesn't Work)

### Step 1: Create File Browser Panel

1. Select **WristUICanvas** in Hierarchy
2. Right-click → **UI → Panel**
3. Rename to **"FileBrowserPanel"**
4. Set RectTransform:
   - Anchor: Stretch-Stretch (full screen)
   - Position: (0, 0, 0)
   - Size: Full screen

### Step 2: Create ScrollView

1. Right-click **FileBrowserPanel** → **UI → Scroll View**
2. Rename to **"ScrollView"**
3. Set RectTransform:
   - Anchor Min: (0.1, 0.2)
   - Anchor Max: (0.9, 0.75)
   - Position: (0, 0, 0)

### Step 3: Create File Button Prefab

1. In Project window, create folder: **Assets/Prefabs/UI/**
2. Right-click → **Create → UI → Button**
3. Rename to **"FileButtonPrefab"**
4. Select button → In Inspector:
   - Remove "Text" child (we'll add TextMeshPro)
   - Add **TextMeshPro - Text (UI)** as child
   - Set TextMeshPro:
     - Text: "File Name"
     - Font Size: 18
     - Alignment: Left
     - Color: White
     - Margin: (10, 0, 10, 0)
5. Set Button RectTransform:
   - Height: 50
   - Width: Auto (controlled by layout)

### Step 4: Add FlightDataFileBrowser Component

1. Select **FileBrowserPanel**
2. Add Component → **FlightDataFileBrowser**
3. In Inspector, assign:
   - **File List Parent**: Drag **ScrollView/Viewport/Content**
   - **File Button Prefab**: Drag **FileButtonPrefab**
   - **Status Text**: Create TextMeshPro child (see below)
   - **Current Path Text**: Create TextMeshPro child (see below)
   - **Refresh Button**: Create button (see below)
   - **Close Button**: Create button (see below)

### Step 5: Create Status Text

1. Right-click **FileBrowserPanel** → **UI → Text - TextMeshPro**
2. Rename to **"StatusText"**
3. Set RectTransform:
   - Anchor: Center
   - Position: (0, -200, 0) [adjust as needed]
   - Size: (400, 30)
4. Set TextMeshPro:
   - Font Size: 16
   - Alignment: Center
   - Color: Green
   - Text: (empty)

### Step 6: Create Path Text

1. Right-click **FileBrowserPanel** → **UI → Text - TextMeshPro**
2. Rename to **"PathText"**
3. Set RectTransform:
   - Anchor: Center
   - Position: (0, -250, 0) [adjust as needed]
   - Size: (600, 40)
4. Set TextMeshPro:
   - Font Size: 12
   - Alignment: Center
   - Color: Gray
   - Text: (empty)

### Step 7: Create Buttons

#### Refresh Button:
1. Right-click **FileBrowserPanel** → **UI → Button**
2. Rename to **"RefreshButton"**
3. Set RectTransform:
   - Anchor: (0.25, 0.1)
   - Position: (0, 0, 0)
   - Size: (120, 40)
4. Set Button Text: "Refresh"

#### Close Button:
1. Right-click **FileBrowserPanel** → **UI → Button**
2. Rename to **"CloseButton"**
3. Set RectTransform:
   - Anchor: (0.75, 0.1)
   - Position: (0, 0, 0)
   - Size: (120, 40)
4. Set Button Text: "Close"

### Step 8: Connect to Load Button

1. Find your **"Load Flight Data"** button in the scene
2. Select it → **LoadActualFlightButton** component
3. In Inspector, assign:
   - **File Browser**: Drag **FileBrowserPanel**

### Step 9: Hide Panel Initially

1. Select **FileBrowserPanel**
2. In Inspector, uncheck the **active checkbox** (top-left)
3. The panel will be shown when user clicks "Load Flight Data"

---

## Testing

### Test in Editor:

1. **Create test JSON file**:
   - Create folder: `Assets/TestFlightData/`
   - Place your `example_path1.json` there
   - OR set path in `LoadActualFlightButton.Default Folder`

2. **Enter Play mode**

3. **Click "Load Flight Data" button**
   - File browser should open
   - Should show list of JSON files
   - Click a file → Should load and show red path

### Test on Quest 2:

1. **Transfer files via ADB**:
   ```bash
   adb push example_path1.json /sdcard/Android/data/com.YourCompany.VRTestProject/files/FlightData/
   ```

2. **Build and deploy to Quest 2**

3. **In VR**:
   - Click "Load Flight Data" button
   - File browser opens
   - Select file from list
   - Red path appears

---

## Troubleshooting

### File Browser Doesn't Open
- ✅ Check `FileBrowserPanel` is assigned to `LoadActualFlightButton.File Browser`
- ✅ Check `FileBrowserPanel` has `FlightDataFileBrowser` component
- ✅ Check all UI references are assigned in Inspector

### No Files Showing
- ✅ Check files are in correct location (see FILE_UPLOAD_GUIDE.md)
- ✅ Check file extension is `.json`
- ✅ Click "Refresh" button
- ✅ Check Console for errors

### Buttons Not Working
- ✅ Check EventSystem exists in scene (should be auto-created)
- ✅ Check Canvas has GraphicRaycaster component
- ✅ Check buttons have Button component
- ✅ Check buttons are not blocked by other UI elements

### UI Not Visible in VR
- ✅ Check Canvas Render Mode is "World Space" or "Screen Space - Overlay"
- ✅ Check Canvas Scale is appropriate (0.01 for world space)
- ✅ Check Canvas is active and enabled
- ✅ Check Canvas is child of correct parent (usually WristUICanvas)

---

## Layout Recommendations

### Suggested Layout:
```
FileBrowserPanel (Full screen, dark background)
├── Title: "Select Flight Data File" (Top center)
├── ScrollView (Middle, 60% of height)
│   └── Content (Vertical Layout Group)
│       └── File Buttons (dynamically created)
├── Status Text (Below scroll view)
├── Path Text (Below status)
└── Buttons Row (Bottom)
    ├── Refresh Button (Left)
    └── Close Button (Right)
```

### Sizing:
- **Panel**: Full screen (stretch-stretch)
- **ScrollView**: 80% width, 55% height, centered
- **File Buttons**: Full width, 50px height
- **Status Text**: 400px width, 30px height
- **Buttons**: 120px width, 40px height

---

## Next Steps

After setup:
1. ✅ Test file loading in Editor
2. ✅ Transfer test files to Quest 2
3. ✅ Test in VR
4. ✅ Adjust UI sizing/positioning as needed
5. ✅ Document file naming convention for collaborator
