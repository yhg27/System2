# Fix: Script Class Cannot Be Found

## If you're getting: "Can't add script component 'AutoSetupFlightVisualization' because the script class cannot be found"

### Step 1: Check Console for Errors
1. Open **Console** window (Window → General → Console)
2. Look for **RED errors**
3. Fix any errors you see

### Step 2: Force Unity to Recompile
1. **Save all scripts** (Ctrl+S / Cmd+S)
2. Go to **Assets → Refresh** (or press Ctrl+R / Cmd+R)
3. Wait for Unity to finish compiling (check bottom-right corner)
4. Try adding component again

### Step 3: Use Menu Bar Instead (EASIEST!)
**Don't add the component manually!** Use the menu:

1. In Unity menu bar, click: **Flight Visualization → Setup Everything Automatically**
2. Everything will be created automatically!
3. No need to add component manually

### Step 4: If Menu Doesn't Appear
1. Check Console for Editor script errors
2. Make sure `Assets/Editor/AutoSetupFlightVisualizationEditor.cs` exists
3. Restart Unity if needed

### Step 5: Manual Workaround
If nothing works, you can drag the script file directly:

1. In Project window, find: `Assets/Scripts/Experiment/AutoSetupFlightVisualization.cs`
2. **Drag** it onto any GameObject in Hierarchy
3. Unity will add it automatically

---

## Most Common Cause
The script dependencies aren't compiling. All `FindFirstObjectByType` calls have been changed to `FindObjectOfType` for compatibility.

**Solution**: Wait for Unity to finish compiling, then use the **Menu Bar method** (Step 3) - it's the most reliable!
