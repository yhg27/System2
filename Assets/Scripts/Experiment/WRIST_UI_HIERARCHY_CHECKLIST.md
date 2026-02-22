# Wrist UI Hierarchy Checklist

If you see the buttons in the **Hierarchy** but not in the game/VR view, use this checklist.

---

## 1. Check active state (most common)

In the **Hierarchy**:

- **WristUICanvas** – ensure the checkbox to the **left of the name** is **ticked** (object active).
- Expand **WristUICanvas** and for **each** child:
  - **StartButton** – checkbox ticked.
  - **SubmitButton** – checkbox ticked.
  - **DroneControlMenuTag** – checkbox ticked.
  - Any **Flythrough** / **Record** waypoint buttons – checkbox ticked.
  - **LoadFlightDataButton** – checkbox ticked (if you want it visible).
- If any object has an **inactive parent** (e.g. a Panel with checkbox **un**ticked), that parent and everything under it is hidden in the game. **Tick the parent** so the whole branch is active.

**Quick test:** Select **WristUICanvas** → in the Inspector, tick **Active** if it’s off. Enter Play mode and see if the buttons appear.

---

## 2. Expected hierarchy (reference)

Your wrist menu should look roughly like this (names can vary):

```
WristUICanvas
├── StartButton          (ExperimentStartButton script)
├── SubmitButton        (ExperimentSubmitButton script)
├── DroneControlMenuTag
├── (waypoint type buttons, e.g. Flythrough, Record)
├── LoadFlightDataButton (LoadActualFlightButton script)  ← added by setup
└── FileBrowserPanel    (hidden by default; ignore layout)
```

- **StartButton** and **SubmitButton** must be **direct children** of **WristUICanvas** (or of the same parent as each other) so that **WristMenuLayoutHelper** and **Find("StartButton")** can find them.
- If your buttons are under a **Panel** or **Content**, that’s fine as long as that parent is **active** and not hidden.

---

## 3. Check Canvas and RectTransform

With **WristUICanvas** selected in the Hierarchy:

- **Inspector → Canvas**
  - **Render Mode**: usually **World Space** for a wrist menu.
  - **Enabled**: checkbox ticked.
- **Inspector → Rect Transform**
  - **Width / Height** (or **Scale**) should not be 0; otherwise the canvas (and all buttons) can be invisible.

For **each button** (StartButton, SubmitButton, etc.):

- **Rect Transform**
  - **Width** and **Height** > 0 (e.g. 100 x 35).
  - **Scale** (X, Y, Z) not 0.
- **Image** (or **Button**) component: if there’s an **Image** or **Button**, ensure the component is **Enabled**.

---

## 4. File browser not covering buttons

- **FileBrowserPanel** should be **inactive** (checkbox **un**ticked) when you’re not choosing a file.
- If **FileBrowserPanel** is **active**, it will cover the whole canvas and hide the other buttons. **Untick** it in the Hierarchy and the other buttons should show again.

---

## 5. Restore layout (if positions look wrong)

If buttons are in the wrong place or overlapping:

1. Select **WristUICanvas** in the Hierarchy.
2. In the Inspector, find the **Wrist Menu Layout Helper** component (if present).
3. Right‑click the component header → **Layout Start and Submit Buttons** (or **Align Start Button with DroneControlMenuTag**).
4. Adjust **LoadFlightDataButton** manually with the Rect tool (T) so it sits where you want (e.g. above or beside Submit).

---

## 6. Script references (if buttons don’t respond)

- **WristMenuConnector** (on **WristUICanvas**):
  - **Flythrough Button** and **Record Button** must be assigned to the correct button objects.
- **ExperimentStartButton** (on **StartButton**):
  - **Confirmation Popup** can be assigned if you use a popup.
- **ExperimentSubmitButton** (on **SubmitButton**):
  - Same idea; assign any required references.
- **LoadActualFlightButton** (on **LoadFlightDataButton**):
  - **Visualizer** can be left empty (it will try to find **FlightDataVisualizer** at runtime).

---

## 7. Quick summary

| What to check              | Where                | What to do                          |
|---------------------------|----------------------|-------------------------------------|
| Everything visible        | Hierarchy checkboxes | Ensure WristUICanvas and all buttons are **active** (ticked). |
| File browser hiding menu  | FileBrowserPanel     | Keep it **inactive** when not selecting a file. |
| Canvas not drawing        | WristUICanvas        | Canvas **Enabled**; RectTransform size/scale not 0. |
| Buttons too small/off     | Each button          | RectTransform size > 0; use Layout Helper if available. |

If you’ve checked all of the above and the buttons still don’t appear in the headset/Game view, the next step is to confirm whether **WristUICanvas** (or its parent) is being shown/hidden by another script (e.g. only in a certain mode); in that case we’d need to check that script’s logic.
