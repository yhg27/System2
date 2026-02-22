# How Unity names drone parts and how to access them in script

## Where the names come from

When you import **Drone_VR.obj**, Unity reads the **group** lines in the OBJ file. Each line like:

```
g Body1
g Body1:1
g Body1:20
g Body1:95
g Body1:102
```

becomes a **GameObject** whose **name** is exactly that string (e.g. `Body1`, `Body1:1`, `Body1:20`). Unity does not treat these as special “body parts”; they are normal GameObjects named from the OBJ groups. The colon (`:`) is allowed in GameObject names.

The **hierarchy** (who is parent of whom) comes from the OBJ importer. In the **Drone_VR prefab** the hierarchy is **flat**:

- **Root** (e.g. Drone_VR)
  - **Body1**, **Body1:1**, **Body1:2**, … **Body1:95**, **Body1:102**, … (all **direct children** of the root)

So **Body1:95** and **Body1:102** are **siblings** of Body1, not under it. Use the part name directly: **`Body1:95`**, **`Body1:102`** (no `Body1/` prefix).

---

## How to access a part in script (e.g. Body1:20)

You need the **drone root** `Transform` (e.g. the spawned drone instance). Then you can use either **path** or **name**.

### 1. By name (Drone_VR: direct child of root)

In **Drone_VR**, all parts are **direct children** of the root. Use the part name:

```csharp
Transform droneRoot = _droneInstance.transform;

// Body1:95 and Body1:102 are direct children of root
Transform body95 = droneRoot.Find("Body1:95");
Transform body102 = droneRoot.Find("Body1:102");

if (body102 != null)
{
    Vector3 worldPos = body102.position;
    // or parent something to it, read localPosition, etc.
}
```

If your model has a **nested** hierarchy (e.g. Root → Body1 → Body1:20), use path: `root.Find("Body1/Body1:20")`. Drone_VR uses a flat hierarchy, so use **`Body1:95`** and **`Body1:102`** only.

### 2. By name only (search all descendants)

If you don’t know the path, you can search by name in the whole subtree:

```csharp
Transform FindByName(Transform root, string name)
{
    if (root.name == name) return root;
    for (int i = 0; i < root.childCount; i++)
    {
        var found = FindByName(root.GetChild(i), name);
        if (found != null) return found;
    }
    return null;
}

// Usage:
Transform bodyPart = FindByName(_droneInstance.transform, "Body1:20");
```

If several objects have the same name, this returns the first one found.

---

## In DronePathFollower

For **Drone_VR** (flat hierarchy), set:

- **Drone Root Path** → `Body1:95` (cone base; this transform becomes the moved root).
- **Drone Center Child Name** → `Body1:102` (blue path follows this part).
- **Cone Attach Child Name** → `Body1:95` (cone is parented here).

So to use **Body1:102** or **Body1:95** in custom logic:

1. Get the drone root: `Transform root = _droneInstance.transform;`
2. Find the part: `Transform body102 = root.Find("Body1:102");` (direct child in Drone_VR).
3. Use `body102.position`, or parent things to it, etc.

If Unity renames groups (e.g. to `Body1 (102)`), use the **exact** name you see in the Hierarchy.

---

## Quick reference

| You want      | In Drone_VR (direct child of root) | In script (drone root = `root`)   |
|---------------|-------------------------------------|------------------------------------|
| Body1:95      | Direct child                         | `root.Find("Body1:95")`            |
| Body1:102     | Direct child                         | `root.Find("Body1:102")`           |
| Body1         | Direct child                         | `root.Find("Body1")`               |

Unity recognizes the part only by **name** (or path if nested); there is no separate “body part” type, just GameObjects named from the OBJ groups.
