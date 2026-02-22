# Flight Data File Upload Guide

## Where Users Can Upload/Select JSON Files

There are **three main options** for users to load actual flight JSON files:

---

## Option 1: File Browser UI (Recommended for VR)

A scrollable file browser that lists all available JSON files for selection.

### Setup:

1. **Create File Browser UI**:
   - Create a Canvas or Panel in your wrist menu
   - Add `FlightDataFileBrowser` component
   - Create a ScrollView with:
     - Content area (assign to `File List Parent`)
     - File button prefab (simple button with text)
     - Refresh button
     - Close button
     - Status text (optional)

2. **Connect to Load Button**:
   - In `LoadActualFlightButton` Inspector
   - Assign the `File Browser` reference
   - When user clicks "Load Flight Data", the browser opens

3. **File Locations Searched**:
   - `Application.persistentDataPath/FlightData/`
   - `Application.persistentDataPath/ActualFlights/`
   - `Application.persistentDataPath/` (root)
   - Any folder set in `LoadActualFlightButton.Default Folder`

### User Experience:
1. User clicks "Load Flight Data" button
2. File browser opens showing list of JSON files
3. User selects a file from the list
4. File loads automatically
5. Red path appears alongside cyan planned path

---

## Option 2: Automatic File Detection

The system automatically finds and loads the most recent JSON file.

### Setup:

1. **Transfer Files to Quest 2**:
   ```bash
   # Connect Quest 2 via USB
   adb push example_path1.json /sdcard/Android/data/com.YourCompany.VRTestProject/files/FlightData/
   ```

2. **Configure Button**:
   - In `LoadActualFlightButton` Inspector
   - Set `Default Folder` to: `FlightData` (or leave empty for auto-search)
   - Don't assign `File Browser` (so it uses auto-detection)

3. **User Experience**:
   - User clicks "Load Flight Data" button
   - System automatically finds most recent JSON file
   - File loads immediately
   - No file selection needed

### File Locations (Auto-Searched):
- `Application.persistentDataPath/FlightData/`
- `Application.persistentDataPath/ActualFlights/`
- `Application.persistentDataPath/` (root)

---

## Option 3: Fixed File Path (For Testing)

Set a specific file path in the Inspector.

### Setup:

1. **In Unity Editor**:
   - Set `Default Folder` in `LoadActualFlightButton` to full path:
     - Example: `C:/Users/YourName/Desktop/flight_data/`
   - Or set `Last Loaded Path` programmatically

2. **User Experience**:
   - User clicks "Load Flight Data" button
   - System loads from fixed path
   - Works best for testing in Editor

---

## File Transfer Methods

### Method 1: ADB (Android Debug Bridge) - Quest 2

```bash
# Connect Quest 2 via USB
adb devices

# Create folder (if needed)
adb shell mkdir -p /sdcard/Android/data/com.YourCompany.VRTestProject/files/FlightData

# Transfer file
adb push example_path1.json /sdcard/Android/data/com.YourCompany.VRTestProject/files/FlightData/

# Verify
adb shell ls /sdcard/Android/data/com.YourCompany.VRTestProject/files/FlightData/
```

### Method 2: Quest 2 File Manager (If Available)

1. Enable Developer Mode on Quest 2
2. Use built-in file manager (if available)
3. Copy JSON files to: `Android/data/com.YourCompany.VRTestProject/files/FlightData/`

### Method 3: SideQuest (Third-Party Tool)

1. Install SideQuest on PC
2. Connect Quest 2
3. Use SideQuest file manager to transfer files

---

## Recommended Setup for User Study 2

### For Experimenters:

1. **Use File Browser UI** (Option 1):
   - Most user-friendly
   - Shows all available files
   - Users can see what files are available

2. **Transfer Files Before Session**:
   ```bash
   # Transfer all flight JSON files before participant arrives
   adb push *.json /sdcard/Android/data/com.YourCompany.VRTestProject/files/FlightData/
   ```

3. **File Naming Convention**:
   - Use descriptive names: `P01_Trial1_actual.json`
   - System shows most recent first
   - Easy to identify in file browser

### For Participants:

1. **Simple Workflow**:
   - Plan path → Submit → Wait for collaborator
   - Receive notification that flight data is ready
   - Click "Load Flight Data" button
   - Select file from list (or auto-loads)
   - Compare cyan (planned) vs red (actual) paths
   - Adapt waypoints if needed

---

## Troubleshooting

### "No files found"
- **Check file location**: Files must be in one of the search folders
- **Check file extension**: Must be `.json`
- **Check permissions**: Quest 2 may need file access permissions
- **Refresh list**: Click refresh button in file browser

### "File not loading"
- **Check JSON format**: Must match simple format `[{x, y, z, t}, ...]`
- **Check file size**: Very large files may take time
- **Check console**: Look for error messages in Unity Console

### "File browser not showing"
- **Check UI setup**: Ensure Canvas/ScrollView is properly configured
- **Check prefab**: File button prefab must be assigned
- **Check active state**: Browser GameObject must be active

---

## File Path Reference

### Quest 2 Persistent Data Path:
```
/sdcard/Android/data/com.YourCompany.VRTestProject/files/
```

### Recommended Folder Structure:
```
files/
├── FlightData/          ← Place JSON files here
│   ├── P01_Trial1_actual.json
│   ├── P01_Trial2_actual.json
│   └── ...
├── ActualFlights/       ← Alternative location
│   └── ...
└── ExperimentData/     ← Your experiment JSON exports
    └── ...
```

### Unity Editor Path:
```
C:/Users/[YourName]/AppData/LocalLow/[CompanyName]/[ProjectName]/
```

---

## Quick Setup Checklist

- [ ] Create file browser UI (Option 1) OR use auto-detection (Option 2)
- [ ] Transfer JSON files to Quest 2 via ADB
- [ ] Test file loading in Editor first
- [ ] Verify files appear in file browser
- [ ] Test on Quest 2 device
- [ ] Document file naming convention for collaborator

---

## Example: Complete Workflow

1. **Collaborator sends JSON file** via email/cloud
2. **Experimenter transfers to Quest 2**:
   ```bash
   adb push received_flight.json /sdcard/Android/data/com.YourCompany.VRTestProject/files/FlightData/
   ```
3. **Participant in VR**:
   - Clicks "Load Flight Data" button
   - Sees file browser with `received_flight.json`
   - Selects file
   - Red path appears alongside cyan planned path
4. **Participant compares paths** and adapts if needed
