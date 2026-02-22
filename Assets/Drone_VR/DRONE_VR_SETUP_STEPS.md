# Drone_VR Setup – Step by Step (Unity)

The Drone_VR model is scaled to be clearly visible (~3 m span). At **Record 360°** waypoints the same **light cone** appears (same as the old drone); ensure **Show Record Light Stream** is checked on **DronePathFollower**.

Follow these steps in order. Do each step once unless something goes wrong.

---

## Step 1: Create the Drone_VR Prefab (do this once)

1. In Unity, look at the **top menu bar** (File, Edit, Assets, GameObject, Component, **Tools**, Window, Help).
2. Click **Tools**.
3. In the menu, click **Drone VR**.
4. In the submenu, click **Create Drone_VR Prefab**.
5. Wait a moment. You should see a short message in the **Console** (bottom of Unity) saying the prefab was created.
6. In the **Project** window (usually bottom or side), open the folder **Assets**, then open **Drone_VR**.
7. **Check:** You should see a new file named **Drone_VR** with a **blue cube icon** (prefab).  
   - If you see it: go to Step 2.  
   - If you do **not** see it: make sure **Drone_VR.obj** and **Drone_VR.mtl** are in **Assets/Drone_VR/**, then run **Tools → Drone VR → Create Drone_VR Prefab** again.
8. **Hierarchy:** The prefab is built with a **DroneRig** root and the model as child: **DroneRig** → **Drone_VR** (→ Body1, Body1:95, Body1:101, Body1:102, …). The path-follow center is the rig’s position; the script moves the rig so the center stays on the blue path.

---

## Step 2: Put the Drone in Your Scene

1. In the **Project** window, stay in **Assets → Drone_VR**.
2. Find **Drone_VR** (the prefab with the blue cube icon).
3. **Click and hold** on **Drone_VR**.
4. **Drag** it into either:
   - the **Hierarchy** window (list of objects in the scene), or  
   - the **Scene** view (the 3D view).
5. **Release** the mouse.
6. In the **Hierarchy**, you should see **DroneRig** with **Drone_VR** as child (expand **DroneRig** to see **Drone_VR**, then expand **Drone_VR** to see Body1, Body1:1, …).
7. In the **Scene** view, you should see the **drone model** in grey/dark colours, at a normal size (not a tiny dot or a giant blob).  
   - If it looks good: go to Step 3.  
   - If it is **blank**, **pink**, or **wrong size**: go to “If it’s still wrong” at the end.

---

## Step 3: Use This Drone as the “Flying Drone” in the Experiment

1. In the **Hierarchy**, find the object that **controls the flying drone**.  
   - It is the one that has the **DronePathFollower** component (often on a parent object like “Path” or “Experiment”).
2. **Click** that object once to select it.
3. In the **Inspector** (usually on the right), scroll until you see the **DronePathFollower** section.
4. Find the field **Drone Prefab** (or “Drone Prefab”).  
   - It may say “None (Game Object)” or show another prefab (e.g. the old drone).
5. **Assign the new prefab:**  
   - Either **drag** **Drone_VR** (the prefab from **Assets/Drone_VR/**) from the Project window into the **Drone Prefab** slot,  
   - Or click the **small circle** next to **Drone Prefab** and choose **Drone_VR** from the list.
6. **Check:** The **Drone Prefab** slot should now show **Drone_VR**.
7. When you **Play** the scene and start the path, the **flying drone** that moves along the path should be this **Drone_VR** model (grey/dark, correct size). At **Record 360°** waypoints the **light cone** appears automatically (same behavior as the old drone). If you don’t see the cone, select the object with **DronePathFollower** and in the Inspector under **Record Visuals** ensure **Show Record Light Stream** is checked.

8. **Drone_VR center, cone, and facing:**  
   - **Path center:** Body1:102 (set **Drone Center Child Name** = `Body1:102`). Hierarchy is root → Body1 → Body1:102; the script finds it and uses root-space offset so the path follows this part.  
   - **Cone:** Body1:95 (set **Cone Attach Child Name** = `Body1:95`). Cone is parented to this part (same nesting under Body1).  
   - **Facing:** If the drone flies **sideways**, set **Drone Forward Rotation Offset Degrees** = **90** (or **-90**) on **DronePathFollower** so it faces the path.

9. **If center/cone still wrong:** When you **Play**, check the **Console**. If you see a warning like *"Center child 'Body1:102' not found"*, the script will list the actual child names. Copy the **exact** name from that list into **Drone Center Child Name** or **Cone Attach Child Name** in the Inspector (same spelling and punctuation as in the Hierarchy).

---

## Fix: Drone center and cone (if defaults don’t match your prefab)

For **Drone_VR**, the path follows **Body1:102** and the cone is attached to **Body1:95** by default. If you use another prefab or renamed objects:

### Center (path-following part)

1. In the **Hierarchy**, select the object with **DronePathFollower**.
2. In **Drone Setup**, set **Drone Center Child Name** to the **exact** name of the child that should follow the path (as shown in the Hierarchy when you expand the drone), e.g. `Body1:102`. Leave blank to use **Drone Center Offset Local** (manual X,Y,Z) instead.

### Cone position

1. Same object selected, in **Record Visuals** set **Cone Attach Child Name** to the **exact** name of the child next to which the cone should sit (e.g. `Body1:95`). The cone will be parented to that child. Leave blank to use **Record Light Stream Local Offset** on the drone root instead.

---

## If it’s still wrong (blank, pink, or wrong size)

### A. Check the render pipeline (for pink or blank)

1. In the top menu, click **Edit**.
2. Click **Project Settings**.
3. In the left column, click **Graphics**.
4. Find **Scriptable Render Pipeline Settings** or **Default Render Pipeline**.
5. It should be set to **None** (Built-in pipeline).  
   - If it says **None**: your project is Built-in; materials should use **Standard** shader (not URP).  
   - If it shows a URP asset: your project is URP; then the drone materials must use a **URP** shader (e.g. Universal Render Pipeline → Lit). If you want to stay on Built-in, set this to **None**.

### B. Create the prefab again and put it in the scene again

1. Run **Tools → Drone VR → Create Drone_VR Prefab** again (Step 1).
2. In the **Hierarchy**, **delete** the old **Drone_VR** instance (select it, press Delete or Backspace).
3. **Drag** **Drone_VR** from **Project → Assets → Drone_VR** into the **Hierarchy** or **Scene** again (Step 2).
4. Check the **Scene** view again: the drone should appear with correct size and grey/dark materials.

### C. If the drone is still blank or pink

1. In the **Hierarchy**, expand **Drone_VR** and click one of its children (e.g. **Body1**).
2. In the **Inspector**, look at **Mesh Renderer → Materials**.
3. If a material is **pink** or **missing**:  
   - In the **Project** window, go to **Assets → Drone_VR** and click the material (e.g. **Opaque(191,191,191)**).  
   - In the **Inspector**, set **Shader** to **Standard** (Built-in).  
   - Set the main colour (e.g. **Albedo** or **Base Map**) to a grey you want.  
4. Repeat for any other pink or missing materials on the drone children.

---

## Quick checklist

- [ ] **Step 1:** Tools → Drone VR → Create Drone_VR Prefab → **Drone_VR.prefab** appears in **Assets/Drone_VR/**.
- [ ] **Step 2:** Drag **Drone_VR** prefab into Hierarchy or Scene → drone visible in Scene with grey/dark materials.
- [ ] **Step 3:** Select the object with **DronePathFollower** → set **Drone Prefab** to **Drone_VR**.
- [ ] If wrong: check **Edit → Project Settings → Graphics** (Built-in = None), then run Step 1 again and repeat Step 2.
