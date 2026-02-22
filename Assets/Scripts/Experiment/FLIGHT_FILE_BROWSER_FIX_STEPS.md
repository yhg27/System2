# Flight Data File Browser – Step-by-Step Fix Instructions

This guide fixes the three main reasons the Load Flight Data / file browser interface may not work: **missing Inspector references**, **Mac path on Quest**, and **JSON files not on the device**. Follow the steps in order.

---

## 1. Fix the Inspector References

The file list will not show or work until the **FlightDataFileBrowser** component has its UI connections assigned. Even if JSON files exist, the UI must know where to draw the list and what button to use for each row.

### 1.1 Find the FlightDataFileBrowser component

1. Open your scene in Unity (the one you use for VR/Quest).
2. In the **Hierarchy**, locate the **File Browser** panel.
   - It is often under **WristUICanvas** or the main VR canvas.
   - Its name may be **FileBrowserPanel** (or similar).
3. Click that GameObject to select it.
4. In the **Inspector**, find the **Flight Data File Browser (Script)** component.

### 1.2 Assign _fileListParent (Scroll View Content)

This is the **Content** transform of the Scroll View where file rows are listed.

1. In the **Flight Data File Browser** component, find the field **File List Parent** (script variable: `_fileListParent`).
2. In the **Hierarchy**, expand the file browser panel so you see:
   - **FileBrowserPanel**
     - **ScrollView**
       - **Viewport**
         - **Content**  ← this is the one you need
3. From the Hierarchy, **drag** the **Content** object (under ScrollView → Viewport) into the **File List Parent** slot in the Inspector.
4. If you don’t see ScrollView/Viewport/Content:
   - Run **Flight Visualization → Setup Everything Automatically** from the Unity menu, then look again for **Content** under the new panel.
   - Or create a UI Scroll View under the panel and use that Scroll View’s **Content** (the child of Viewport).

### 1.3 Assign _fileButtonPrefab (file row button template)

This is the **prefab or template** used for each file row (one button per JSON file).

1. In the **Flight Data File Browser** component, find **File Button Prefab** (`_fileButtonPrefab`).
2. **Option A – Auto-setup already created one:**
   - After “Setup Everything Automatically,” the setup script creates a file-row button and assigns it by code at runtime. If the scene was saved **after** running setup with the panel active, that reference might be saved.
   - If **File Button Prefab** is still empty in the Inspector:
     - Run **Flight Visualization → Setup Everything Automatically** once in Play mode (or with the scene open), then **stop Play** and see if the panel and its references are saved; if not, use Option B.
3. **Option B – Assign an existing prefab or scene object:**
   - Create a simple UI Button (e.g. GameObject → UI → Button - TextMeshPro, or Button).
   - Resize it to act as one row (e.g. width 260, height 28).
   - Add it to the **Content** of the file browser’s Scroll View (or duplicate an existing row button).
   - If you use a scene object as the “prefab,” drag that **GameObject** into **File Button Prefab** (the script will Instantiate it).  
   - Or create a **Prefab** from that button (drag it into the Project window), then assign the **prefab asset** to **File Button Prefab**.

### 1.4 Other optional Inspector fields

- **Status Text**: Optional TextMeshProUGUI for “Found X file(s)” or errors.
- **Current Path Text**: Optional text that shows the search path.
- **Refresh Button** / **Close Button**: If the script or setup assigns these at runtime, they may already be set; otherwise assign the Refresh and Close buttons on the panel.
- **Visualizer** / **Load Button**: Usually found at runtime; assign in Inspector if the list loads but “Load” does nothing.

### 1.5 Verify

- Enter **Play** mode, tap **Load Flight Data** on the wrist UI, and open the file browser.
- If **File List Parent** and **File Button Prefab** are set correctly, you should see either a list of JSON files or an empty list with status text. If you see “NOT WORKING: File list not shown” in the Console, re-check **File List Parent** and **File Button Prefab**.

---

## 2. Fix the “Mac Path” Error (Code – Already Implemented)

The error **“'/Users/hany/...' does not exist on the device”** happens because the app was trying to use your Mac folder path on the Quest (Android). The script has been updated so that:

- **In the Unity Editor**: It uses **Editor Search Folder** (e.g. `/Users/hany/Drone Project/System2_repo`) so you can test with files on your Mac.
- **On Quest/Android**: It **does not** use the Mac path. It uses **Application.persistentDataPath** plus a subfolder (default **FlightData**). That folder is created automatically on the device if it doesn’t exist.

You do **not** need to change code for this; only ensure:

1. In the **Flight Data File Browser** component:
   - **Editor Search Folder**: Your Mac repo path (e.g. `/Users/hany/Drone Project/System2_repo`) for testing in the Editor.
   - **Device Search Folder**: `FlightData` (default). This is the subfolder under the app’s persistent data path where the app (and adb) will look for JSON on the Quest.

2. Rebuild and deploy the app to the Quest so this logic is in the build.

---

## 3. Deploy JSON Files to the Quest (ADB Push)

The Quest cannot see your Mac’s folders. You must **push** your `.json` files to the device so the app can find them.

### 3.1 Prerequisites

- **ADB** installed and in your PATH (Android SDK platform-tools).
- **Quest**: USB-connected to your Mac, **Developer Mode** enabled, and when prompted on the headset, allow **USB debugging**.
- Your app’s **Package Name** (e.g. `com.System2`). Find it in Unity: **Edit → Project Settings → Player → Other Settings → Package Name**.

### 3.2 Path on the device

On Android, **Application.persistentDataPath** for your app is usually:

```text
/storage/emulated/0/Android/data/<PackageName>/files/
```

With **Device Search Folder** = `FlightData`, the app looks in:

```text
/storage/emulated/0/Android/data/com.System2/files/FlightData/
```

(Replace `com.System2` with your actual Package Name if different.)

### 3.3 Create the folder on the device (optional)

The script creates `FlightData` automatically at runtime. To create it manually (e.g. before first run):

```bash
adb shell mkdir -p "/storage/emulated/0/Android/data/com.System2/files/FlightData"
```

Use your real package name if it’s not `com.System2`.

### 3.4 Push a single JSON file

From a terminal on your Mac:

```bash
adb push "/Users/hany/Drone Project/System2_repo/example_path1.json" /storage/emulated/0/Android/data/com.System2/files/FlightData/
```

- Replace the first path with your actual Mac path and filename.
- Replace `com.System2` with your Package Name if different.

### 3.5 Push all JSON files from a folder

```bash
adb push "/Users/hany/Drone Project/System2_repo/"*.json /storage/emulated/0/Android/data/com.System2/files/FlightData/
```

Again, adjust paths and package name as needed.

### 3.6 Verify on the device

1. Run your app on the Quest.
2. Put on the headset and tap **Load Flight Data** on the wrist UI.
3. The file browser should open and list the JSON files you pushed (e.g. `example_path1.json`).
4. Tap a file to select it, then tap **Load** (or the equivalent) to load it. If the list is still empty, check **adb logcat** for `[FlightDataFileBrowser]` messages to see which path is being used and any errors.

### 3.7 Quick reference – your project

- **Package Name**: `com.System2` (confirm in Player Settings).
- **Full path on Quest**: `/storage/emulated/0/Android/data/com.System2/files/FlightData/`
- **Example push command** (one file):

  ```bash
  adb push "/Users/hany/Drone Project/System2_repo/example_path1.json" /storage/emulated/0/Android/data/com.System2/files/FlightData/
  ```

---

## Summary Checklist

- [ ] **Inspector**: **File List Parent** = Scroll View’s **Content** (under Viewport).
- [ ] **Inspector**: **File Button Prefab** = prefab or scene object used as the file row button.
- [ ] **Path logic**: Using latest script (Editor = Mac path, Quest = `persistentDataPath` + `FlightData`; folder created on device).
- [ ] **Quest**: JSON files pushed to `/storage/emulated/0/Android/data/com.System2/files/FlightData/` (or your package name).
- [ ] **Quest**: App rebuilt and deployed after script/Inspector changes.
- [ ] **Test**: Load Flight Data → file list appears → tap file → load works.

If something still doesn’t work, check the Unity **Console** (Editor) or **adb logcat -s Unity** (Quest) for `[FlightDataFileBrowser]` and `NOT WORKING` messages to see the exact reason (e.g. missing reference, path, or file not found).
