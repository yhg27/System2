# 🚀 Automatic Setup - Quick Start

## One-Click Setup!

Everything is now set up automatically. Just follow these 2 steps:

### Step 1: Add Setup Script
1. In Unity, **right-click in Hierarchy** → **Create Empty**
2. Rename it to **"AutoSetup"** (or any name)
3. **Add Component** → Search for **`AutoSetupFlightVisualization`**
4. In Inspector, check ✅ **"Setup On Start"**

### Step 2: Enter Play Mode
1. Press **Play** ▶️
2. Everything will be created automatically!
3. Check Console for setup messages

---

## What Gets Created Automatically

✅ **FlightDataVisualizer** - Visualizes planned (cyan) and actual (red) paths  
✅ **Load Flight Data Button** - Button in wrist menu to load files  
✅ **File Browser UI** - Scrollable list of JSON files  
✅ **All Connections** - Everything linked together automatically  

---

## After Setup

### Test It:
1. **Plan a path** in VR → Cyan path appears automatically
2. **Click "Load Flight Data"** button → File browser opens
3. **Select a JSON file** → Red path appears alongside cyan

### Transfer Files to Quest 2:
```bash
adb push example_path1.json /sdcard/Android/data/com.YourCompany.VRTestProject/files/FlightData/
```

---

## Troubleshooting

### Nothing Created?
- ✅ Check Console for error messages
- ✅ Make sure "Setup On Start" is checked
- ✅ Try right-clicking component → "Setup Everything"

### Button Not Visible?
- ✅ Check if WristUICanvas exists in scene
- ✅ Button is created at bottom of canvas
- ✅ May need to adjust position in Inspector

### File Browser Not Opening?
- ✅ Check Console for connection messages
- ✅ Verify LoadActualFlightButton component exists
- ✅ Check file browser panel is assigned

---

## Manual Override

If automatic setup doesn't work:
1. Right-click **AutoSetupFlightVisualization** component
2. Click **"Setup Everything"**
3. Check Console for detailed messages

---

## That's It!

Everything is now ready. The system will:
- ✅ Auto-load planned path from current session (cyan)
- ✅ Show file browser when "Load Flight Data" is clicked
- ✅ Display actual flight path (red) when file is selected
- ✅ Show both paths simultaneously for comparison

No manual configuration needed! 🎉
