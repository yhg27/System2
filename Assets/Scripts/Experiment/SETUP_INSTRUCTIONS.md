# Setup Instructions - If Component Not Found

## Problem: Can't Find "AutoSetupFlightVisualization" in Add Component Menu

If you can't find the component when searching, try these solutions:

---

## Solution 1: Use Menu Bar (Easiest!)

1. In Unity, go to the **Menu Bar** at the top
2. Click **"Flight Visualization"** → **"Setup Everything Automatically"**
3. Done! Everything will be created automatically

**OR**

1. Select any GameObject in Hierarchy
2. Menu: **"Flight Visualization"** → **"Setup (Add to Selected Object)"**
3. Done!

---

## Solution 2: Wait for Unity to Compile

1. **Check Console** for any compilation errors (red errors)
2. If there are errors, fix them first
3. Wait a few seconds for Unity to finish compiling
4. Try searching again: **"AutoSetup"** or **"Flight"**

---

## Solution 3: Force Reimport

1. In Project window, find: `Assets/Scripts/Experiment/AutoSetupFlightVisualization.cs`
2. Right-click → **Reimport**
3. Wait for compilation
4. Try adding component again

---

## Solution 4: Manual Script Reference

1. In Hierarchy, select any GameObject (or create empty one)
2. In Inspector, click **"Add Component"**
3. At the bottom, click **"Add Component"** button
4. Type: **"AutoSetupFlightVisualization"** (exact name, no spaces in search)
5. Or scroll down to find it in the list

---

## Solution 5: Drag Script Directly

1. In Project window, find: `Assets/Scripts/Experiment/AutoSetupFlightVisualization.cs`
2. **Drag** the script file onto a GameObject in Hierarchy
3. Done!

---

## Quick Test

After setup, check Console for messages like:
- `[AutoSetup] Starting automatic setup...`
- `[AutoSetup] ✓ FlightDataVisualizer created`
- `[AutoSetup] Setup complete!`

If you see these, setup worked! ✅

---

## Still Not Working?

1. **Check Console** for errors
2. Make sure all scripts are saved
3. Try **Assets → Refresh** (or Ctrl+R)
4. Restart Unity if needed

The menu bar method (Solution 1) is the most reliable! 🚀
