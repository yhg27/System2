# Switch from Snap Rotation to Continuous Rotation

## Steps in Unity Editor:

### 1. Open the Scene
- Open `Assets/Scenes/SampleScene.unity`

### 2. Find XR Origin
- In Hierarchy, find **"XR Origin (XR Rig)"** (or similar XR Origin GameObject)
- Select it

### 3. Check Current Setup
- In Inspector, look for **`ActionBasedSnapTurnProvider`** component
- If you see it, note its configuration (Input Action, Turn Amount, etc.)

### 4. Remove Snap Turn Provider
- Select the **`ActionBasedSnapTurnProvider`** component
- Click the **three dots (⋮)** in the top-right corner of the component
- Select **"Remove Component"**

### 5. Add Continuous Turn Provider
- Click **"Add Component"** button
- Search for: **`Action Based Continuous Turn Provider`**
- Add it to the GameObject

### 6. Configure Continuous Turn Provider
- **Input Action**: Select your right controller thumbstick input action
  - Usually: `XRI RightHand/Turn` or similar
  - Check your Input System Actions asset
- **Turn Speed**: Set to your preference (typical values):
  - **30-60 degrees/second**: Slow, comfortable
  - **90-120 degrees/second**: Medium, balanced
  - **150-180 degrees/second**: Fast, responsive
- **Enable Turn Around**: Check this if you want full 360° rotation
- **Locomotion System**: Should auto-detect, or drag your LocomotionSystem component

### 7. Verify Locomotion System
- Check if you have a **`LocomotionSystem`** component on XR Origin or a parent
- If not, add it (Unity XR Interaction Toolkit)
- The Continuous Turn Provider should reference it

### 8. Test
- Enter Play Mode
- Test right thumbstick rotation
- Adjust Turn Speed if needed

## Alternative: If using Input System Actions

If your project uses the new Input System:

1. Open `Assets/InputSystem_Actions.inputactions`
2. Find the **Turn** action (or create one if missing)
3. Bind it to: **`XR Controller → Right Hand → Primary 2D Axis`**
4. Set Action Type to: **Value** (Vector2)
5. In the Continuous Turn Provider, assign this action to the **Turn Input** field

## Recommended Settings:

### For Comfort (Reduced Motion Sickness):
- **Turn Speed**: 30-45 degrees/second
- **Enable Turn Around**: Unchecked (prevents full spins)

### For Responsiveness:
- **Turn Speed**: 90-120 degrees/second
- **Enable Turn Around**: Checked

### For Balance:
- **Turn Speed**: 60-90 degrees/second
- **Enable Turn Around**: Checked

## Troubleshooting:

### Right thumbstick doesn't turn:
- Check Input Action is assigned correctly
- Check Locomotion System is assigned
- Verify Input System Actions asset is configured
- Check controller is connected and recognized

### Rotation is too fast/slow:
- Adjust Turn Speed in Continuous Turn Provider
- Start with 60 degrees/second and adjust to preference

### Rotation feels jerky:
- This is normal for continuous rotation (vs smooth snap)
- You can reduce Turn Speed for smoother feel
- Or consider hybrid approach (slow continuous + optional snap)
