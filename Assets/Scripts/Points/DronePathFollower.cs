using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Points
{
	/// <summary>
	/// Animates a virtual drone along a flight path, respecting waypoint types and behaviors.
	/// Supports play/pause/restart and adjustable speed.
	/// </summary>
	public class DronePathFollower : MonoBehaviour
	{
		[Header("Drone Setup")]
		[SerializeField] private GameObject _dronePrefab;
		[SerializeField] private Transform _droneSpawnParent;
		[SerializeField] private float _droneScale = 1.0f; // Scale multiplier for drone size
		[Tooltip("Keep (0,0,0) so drone center sits exactly on the blue path. Non-zero shifts the whole flight off the path.")]
		[SerializeField] private Vector3 _droneOffset = Vector3.zero;
		[Tooltip("Use the model bounding-box center as path-follow point (true middle, regardless of OBJ pivot). If false, uses Drone Center Child Name or Drone Center Offset Local.")]
		[SerializeField] private bool _useBoundsCenter = true;
		[Tooltip("Local offset from drone root to path-follow point. Used only when Use Bounds Center is false and Drone Center Child Name is empty.")]
		[SerializeField] private Vector3 _droneCenterOffsetLocal = Vector3.zero;
		[Tooltip("Optional: make this part the moved root. For center on path leave empty; use Use Bounds Center or Drone Center Child Name.")]
		[SerializeField] private string _droneRootPath = "";
		[Tooltip("Part whose position follows the path. Only used when Use Bounds Center is false. E.g. 'Body1:102'.")]
		[SerializeField] private string _droneCenterChildName = "Body1:102";
		[Tooltip("Y rotation offset in degrees so the drone faces the path (e.g. 90 if the model flies sideways). Drone_VR often needs 90.")]
		[SerializeField] private float _droneForwardRotationOffsetDegrees = 90f;

		[Header("Flight Settings")]
		[SerializeField] private float _baseSpeed = 1.0f; // meters per second (base speed)
		[SerializeField] private float _speedMultiplier = 1.0f; // Speed multiplier (1.0 = normal, 2.0 = 2x faster)
		[SerializeField] private float _stopRotateDuration = 2.0f; // seconds to pause at StopTurnGo waypoints
		[SerializeField] private float _record360Duration = 15.0f; // seconds for full 360° rotation at Record360 waypoints
		[SerializeField] private float _recordPauseSeconds = 1.0f; // pause before/after record rotations

		[Header("Record Visuals")]
		[Tooltip("Show the light cone at Record 360° waypoints when the drone rotates. Works with any drone prefab (e.g. Drone_VR).")]
		[SerializeField] private bool _showRecordLightStream = true;
		[SerializeField] private Color _recordLightStreamColor = new Color(1f, 0.3f, 0.1f, 0.85f);
		[Tooltip("Cone length in meters. Short (0.05 = 10% of previous) so cone stays close to rig.")]
		[SerializeField, Min(0f)] private float _recordLightStreamLength = 0.05f;
		[SerializeField, Min(0f)] private float _recordLightStreamWidth = 0.03f;
		[Tooltip("When on, the cone is attached to the drone center (DroneRig) so it comes out from the middle. When off, uses Cone Attach Child Name.")]
		[SerializeField] private bool _coneAtCenter = true;
		[Tooltip("When using DroneRig: parent cone to the visible drone model so it appears at the body instead of at the rig origin (fixes cone looking too far from drone).")]
		[SerializeField] private bool _coneAttachToModel = true;
		[Tooltip("Part the cone is parented to when Cone At Center is off. E.g. 'Body1:101'.")]
		[SerializeField] private string _coneAttachChildName = "Body1:101";
		[Tooltip("When Cone At Center is on: extra local offset from the auto 'touch drone' position. (0,0,0) = cone apex at drone front surface.")]
		[SerializeField] private Vector3 _recordLightStreamLocalOffset = new Vector3(0f, 0f, 0f);
		[SerializeField, Range(2f, 45f)] private float _coneAngle = 6.75f; // Cone spread angle (base radius = tan(halfAngle)*length; 6.75° ≈ 50% of previous radius)
		[SerializeField, Range(8, 32)] private int _coneSegments = 16; // Number of segments for smooth cone mesh

		[Header("References")]
		[SerializeField] private FlightPathManager _pathManager;
		[SerializeField] private PointPlacementManager _pointManager;

		public enum FlightState
		{
			Idle,      // Not flying
			Playing,   // Flying along path
			Paused     // Paused mid-flight
		}

		private FlightState _currentState = FlightState.Idle;
		private GameObject _droneInstance;
		private Transform _droneModelUnderRig; // When we use a rig, this is the model child so we can keep it synced
		private Vector3 _droneModelLocalPositionUnderRig; // Kept each frame so model stays under rig
		private Coroutine _flightCoroutine;
		private Vector3 _lastFlatForward = Vector3.forward;
		private Vector3 _droneCenterOffsetRuntime; // Used for path-follow; set from child or _droneCenterOffsetLocal at spawn
		private GameObject _recordLightConeMesh; // Cone mesh GameObject
		private Material _recordLightStreamMaterial;

		/// <summary>
		/// Current flight state (Idle, Playing, Paused).
		/// </summary>
		public FlightState State => _currentState;

		/// <summary>
		/// Current speed multiplier (1.0 = normal speed).
		/// </summary>
		public float SpeedMultiplier
		{
			get => _speedMultiplier;
			set => _speedMultiplier = Mathf.Max(0.1f, Mathf.Min(10f, value));
		}

		/// <summary>
		/// Whether the drone is currently flying.
		/// </summary>
		public bool IsFlying => _currentState == FlightState.Playing;

		/// <summary>
		/// Whether the drone is paused.
		/// </summary>
		public bool IsPaused => _currentState == FlightState.Paused;

		private void Awake()
		{
			if (_pathManager == null)
			{
				_pathManager = FindFirstObjectByType<FlightPathManager>();
			}

			if (_pointManager == null)
			{
				_pointManager = FindFirstObjectByType<PointPlacementManager>();
			}
		}

		/// <summary>
		/// Start flying along the active/completed route.
		/// </summary>
		public void Play()
		{
			var route = GetRouteToFollow();
			if (route == null || route.PointCount < 2)
			{
				Debug.LogWarning("DronePathFollower: No valid route to follow. Need at least 2 waypoints.");
				return;
			}

			// Resume from paused state or start fresh
			if (_currentState == FlightState.Paused && _flightCoroutine != null)
			{
				_currentState = FlightState.Playing;
				return;
			}

			// Stop any existing flight
			Stop();

			_currentState = FlightState.Playing;
			_flightCoroutine = StartCoroutine(FlyRoute(route));
			
			// Thesis Feature: Notify experiment tracker
			var experimentManager = Experiment.ExperimentDataManager.Instance;
			if (experimentManager != null)
			{
				experimentManager.OnDroneFlightStarted();
			}
		}

		/// <summary>
		/// Pause the current flight.
		/// </summary>
		public void Pause()
		{
			if (_currentState == FlightState.Playing)
			{
				_currentState = FlightState.Paused;
			}
		}

		/// <summary>
		/// Restart the flight from the beginning.
		/// </summary>
		public void Restart()
		{
			StopFlight(true);
			Play();
		}

		/// <summary>
		/// Stop the flight and return to idle.
		/// </summary>
		public void Stop()
		{
			StopFlight(true);
		}

		/// <summary>
		/// Reset the drone to the first waypoint without immediately restarting the flight.
		/// </summary>
		public void ResetToStart()
		{
			// Ensure we are not in the middle of a flight
			StopFlight(true);

			var route = GetRouteToFollow();
			if (route == null || route.PointCount == 0)
			{
				return;
			}

			var segments = GetValidWaypointSegments(route);
			if (segments.Count == 0)
			{
				return;
			}

			var first = segments[0];
			Vector3? nextPosition = segments.Count > 1 ? segments[1].Position : (Vector3?)null;

			SpawnDroneAt(first.Position, nextPosition);
			_currentState = FlightState.Idle;
		}

		/// <summary>
		/// Get the route to follow (completed route takes priority, then active).
		/// </summary>
		private FlightPath GetRouteToFollow()
		{
			if (_pathManager == null) return null;

			// Prefer completed route, but allow active route if no completed one exists
			var route = _pathManager.CompletedRoute ?? _pathManager.ActiveRoute;
			return route;
		}

	/// <summary>
	/// Get valid waypoint positions (same as the blue path). The blue path is fixed; we only move the drone so its center lies on these positions.
	/// Includes Start/End points (negative IDs). _droneOffset shifts the drone relative to the path (use zero for center on path).
	/// </summary>
	private List<WaypointSegment> GetValidWaypointSegments(FlightPath route)
	{
		var segments = new List<WaypointSegment>();

		if (route == null || _pointManager == null) return segments;

		// Build list of valid waypoints with their types
		var validWaypoints = new List<WaypointSegment>();
		foreach (int pointId in route.PointIds)
		{
			// Skip only explicit gap markers (0)
			if (pointId == 0) continue;

			// Handle Start/End points (negative IDs)
			if (pointId == -1) // Start point
			{
				var startPoint = _pathManager?.GetStartPoint();
				if (startPoint != null)
				{
					var segment = new WaypointSegment
					{
					PointId = pointId,
					Position = startPoint.Position + _droneOffset,
					Type = WaypointType.StopTurnGo, // Start point - standard navigation point
					Yaw = startPoint.transform.eulerAngles.y
					};
					validWaypoints.Add(segment);
				}
				continue;
			}
			
			if (pointId == -2) // End point
			{
				var endPoint = _pathManager?.GetEndPoint();
				if (endPoint != null)
				{
					var segment = new WaypointSegment
					{
					PointId = pointId,
					Position = endPoint.Position + _droneOffset,
					Type = WaypointType.StopTurnGo, // End point - standard navigation point
					Yaw = endPoint.transform.eulerAngles.y
					};
					validWaypoints.Add(segment);
				}
				continue;
			}

			// Handle regular waypoints (positive IDs)
			var pointHandle = _pointManager.GetPoint(pointId);
			if (pointHandle == null) continue;

			var waypointSegment = new WaypointSegment
			{
				PointId = pointId,
				Position = pointHandle.transform.position + _droneOffset,
				Type = pointHandle.WaypointType,
				Yaw = pointHandle.transform.eulerAngles.y
			};

			validWaypoints.Add(waypointSegment);
		}

		return validWaypoints;
	}

	/// <summary>
	/// Coroutine that flies the drone along the route.
	/// </summary>
	private IEnumerator FlyRoute(FlightPath route)
	{
	var segments = GetValidWaypointSegments(route);
	if (segments.Count < 2)
	{
		Debug.LogWarning("DronePathFollower: Route has less than 2 valid waypoints.");
		_currentState = FlightState.Idle;
		yield break;
	}

	// Spawn drone at first waypoint (will orient toward next if available)
	Vector3? lookTarget = segments.Count > 1 ? segments[1].Position : (Vector3?)null;
	SpawnDroneAt(segments[0].Position, lookTarget);

			// Face the first leg of the route if we have at least two points
			if (segments.Count > 1)
			{
				Vector3 initialForward = Vector3.ProjectOnPlane(segments[1].Position - segments[0].Position, Vector3.up);
				if (initialForward.sqrMagnitude > 0.0001f)
				{
					initialForward.Normalize();
					_lastFlatForward = initialForward;
					if (_droneInstance != null)
					{
						_droneInstance.transform.rotation = GetDroneRotationForForward(initialForward);
					}
				}
			}

		// Fly between waypoints
		for (int i = 0; i < segments.Count - 1; i++)
		{
			var from = segments[i];
			var to = segments[i + 1];

			// Fly to next waypoint (drone flies straight without rotating)
			yield return StartCoroutine(FlyToPosition(from.Position, to.Position, false));

			// Handle waypoint-specific behavior
			switch (to.Type)
			{
				case WaypointType.StopTurnGo:
					// Pause, then rotate to face next waypoint (if there is one)
					Vector3? nextWaypointPos = (i + 2 < segments.Count) ? segments[i + 2].Position : (Vector3?)null;
					yield return StartCoroutine(StopAndRotateToNext(to, nextWaypointPos, _stopRotateDuration));
					break;

			case WaypointType.Record360:
				// Stop and perform 360° rotation, then rotate to face next waypoint
				Vector3? nextWaypointPosFor360 = (i + 2 < segments.Count) ? segments[i + 2].Position : (Vector3?)null;
				yield return StartCoroutine(Record360Rotation(to, nextWaypointPosFor360, _record360Duration));
				break;
			}
		}

			SetRecordLightStreamVisible(false);

			// Flight complete
			_currentState = FlightState.Idle;
			Debug.Log("DronePathFollower: Flight complete!");
			
			// Thesis Feature: Notify experiment tracker
			var experimentManager = Experiment.ExperimentDataManager.Instance;
			if (experimentManager != null)
			{
				experimentManager.OnDroneFlightCompleted(true);
			}
		}

	/// <summary>
	/// Coroutine that moves the drone from one position to another.
	/// </summary>
	/// <param name="from">Starting position</param>
	/// <param name="to">Target position</param>
	/// <param name="rotateTowardDestination">If true, drone rotates toward destination; if false, maintains current rotation</param>
	private IEnumerator FlyToPosition(Vector3 from, Vector3 to, bool rotateTowardDestination = true)
	{
		if (_droneInstance == null) yield break;

		float distance = Vector3.Distance(from, to);
		float travelTime = distance / (_baseSpeed * _speedMultiplier);

		if (travelTime <= 0f)
		{
			_droneInstance.transform.position = GetDroneRootPositionForCenter(to);
			yield break;
		}

		float elapsed = 0f;

		// Lock rotation at the start - drone flies straight
		Quaternion startRotation = _droneInstance.transform.rotation;

		// Only update target rotation if explicitly requested (used for vertical Record360 movement)
		Quaternion targetRotation = startRotation;
		if (rotateTowardDestination)
		{
			Vector3 desiredForward = Vector3.ProjectOnPlane(to - from, Vector3.up);
			if (desiredForward.sqrMagnitude < 0.0001f)
			{
				desiredForward = _lastFlatForward;
			}
			else
			{
				desiredForward.Normalize();
				_lastFlatForward = desiredForward;
			}
			targetRotation = GetDroneRotationForForward(_lastFlatForward);
		}

		while (elapsed < travelTime)
		{
			if (_currentState == FlightState.Paused)
			{
				yield return null;
				continue;
			}

			if (_currentState != FlightState.Playing)
			{
				yield break;
			}

			elapsed += Time.deltaTime;
			float t = Mathf.Clamp01(elapsed / travelTime);

			// Path is fixed (from waypoints). Move the drone so its center point sits on the path.
			Vector3 pathPosition = Vector3.Lerp(from, to, t);
			_droneInstance.transform.position = GetDroneRootPositionForCenter(pathPosition);

			// Only rotate if requested (for vertical detours in Record360)
			if (rotateTowardDestination)
			{
				_droneInstance.transform.rotation = Quaternion.Slerp(startRotation, targetRotation, t);
			}
			else
			{
				// Maintain current rotation - fly straight
				_droneInstance.transform.rotation = startRotation;
			}

			yield return null;
		}

		// Ensure we end at exact position (center at target)
		if (_droneInstance != null)
		{
			_droneInstance.transform.position = GetDroneRootPositionForCenter(to);
			if (rotateTowardDestination)
			{
				_droneInstance.transform.rotation = targetRotation;
				UpdateLastForward(_lastFlatForward); // keep path direction, not drone model forward
			}
			else
			{
				// Keep rotation as-is
				_droneInstance.transform.rotation = startRotation;
			}
		}
	}

		private void StopFlight(bool destroyDrone)
		{
			if (_flightCoroutine != null)
			{
				StopCoroutine(_flightCoroutine);
				_flightCoroutine = null;
			}

			_currentState = FlightState.Idle;

			if (destroyDrone)
			{
				CleanupRecordLightStream(false);
			}
			else
			{
				SetRecordLightStreamVisible(false);
			}

			if (destroyDrone && _droneInstance != null)
			{
				Destroy(_droneInstance);
				_droneInstance = null;
				_droneModelUnderRig = null;
			}
		}

		private void SpawnDroneAt(Vector3 position, Vector3? nextPosition)
		{
			if (_dronePrefab != null)
			{
				Transform parent = _droneSpawnParent != null ? _droneSpawnParent : transform;
				_droneInstance = Instantiate(_dronePrefab, position, Quaternion.identity, parent);
				if (_droneInstance.name == "DroneRig" && _droneInstance.transform.childCount == 1)
					_droneInstance.transform.GetChild(0).localScale = Vector3.one * _droneScale;
				else
					_droneInstance.transform.localScale = Vector3.one * _droneScale;
			}
			else
			{
				_droneInstance = GameObject.CreatePrimitive(PrimitiveType.Sphere);
				_droneInstance.transform.localScale = Vector3.one * 0.2f * _droneScale;
				_droneInstance.transform.position = position;
				_droneInstance.name = "Drone (Generated)";
			}

			if (_droneInstance == null)
			{
				return;
			}

			bool prefabHasRig = _droneInstance.name == "DroneRig" && _droneInstance.transform.childCount == 1;
			Transform modelRootForCenter = prefabHasRig ? _droneInstance.transform.GetChild(0) : _droneInstance.transform;

			// Optional: make a nested transform (e.g. Body1:95) the actual root we move. Skip when prefab already has DroneRig.
			if (!prefabHasRig && !string.IsNullOrEmpty(_droneRootPath))
			{
				Transform newRoot = FindChildWithFallbacks(_droneInstance.transform, _droneRootPath);
				if (newRoot != null)
				{
					Transform spawnParentTransform = _droneSpawnParent != null ? _droneSpawnParent : transform;
					newRoot.SetParent(null, true);
					_droneInstance.transform.SetParent(newRoot, true);
					newRoot.SetParent(spawnParentTransform, true);
					_droneInstance = newRoot.gameObject;
					_droneInstance.transform.localScale = Vector3.one * _droneScale;
					_droneCenterOffsetRuntime = Vector3.zero;
					Debug.Log($"DronePathFollower: Root set to '{newRoot.name}'. Cone follows this part.");
				}
				else
				{
					LogChildNamesForDebug(_droneInstance.transform, "Drone Root Path", _droneRootPath);
				}
				modelRootForCenter = _droneInstance.transform;
			}

			// Position will be set after rotation so center-offset is correct
			Quaternion targetRotation;
			if (nextPosition.HasValue)
			{
				Vector3 forward = Vector3.ProjectOnPlane(nextPosition.Value - position, Vector3.up);
				if (forward.sqrMagnitude > 0.0001f)
				{
					forward.Normalize();
					UpdateLastForward(forward);
					targetRotation = GetDroneRotationForForward(forward);
				}
				else
				{
					targetRotation = ComputeLevelRotation(_droneInstance.transform.forward);
					UpdateLastForward(targetRotation * Vector3.forward);
				}
			}
			else
			{
				targetRotation = ComputeLevelRotation(_droneInstance.transform.forward);
				UpdateLastForward(targetRotation * Vector3.forward);
			}

			_droneInstance.transform.rotation = targetRotation;

			// Resolve center offset (path-follow point = exact middle). Use bounds center, named part, or manual offset.
			_droneCenterOffsetRuntime = _droneCenterOffsetLocal;
			if (_useBoundsCenter)
			{
				Vector3 boundsCenterWorld;
				if (TryGetBoundsCenter(modelRootForCenter, out boundsCenterWorld))
				{
					_droneCenterOffsetRuntime = modelRootForCenter.InverseTransformPoint(boundsCenterWorld);
					Debug.Log($"DronePathFollower: Path center = bounds center (offset in root space {_droneCenterOffsetRuntime}). Blue path will follow exact middle of drone.");
				}
				else
				{
					Debug.LogWarning("DronePathFollower: Use Bounds Center is on but no renderers found; using Drone Center Offset Local.");
				}
			}
			else if (!string.IsNullOrEmpty(_droneCenterChildName))
			{
				Transform centerChild = FindChildWithFallbacks(_droneInstance.transform, _droneCenterChildName);
				if (centerChild != null)
				{
					_droneCenterOffsetRuntime = modelRootForCenter.InverseTransformPoint(centerChild.position);
					Debug.Log($"DronePathFollower: Path center = '{centerChild.name}' (offset in root space {_droneCenterOffsetRuntime}). Blue path will follow this part.");
				}
				else
				{
					LogChildNamesForDebug(_droneInstance.transform, "Center", _droneCenterChildName);
				}
			}

			// From here on, _droneInstance is always the dummy parent (DroneRig). We only move/rotate the dummy; the drone model is a child and follows.
			// Center must sit at rig position and rig must be rotation pivot: use scaled offset so center stays at rig when model has scale.
			Vector3 scaledOffset = Vector3.Scale(_droneCenterOffsetRuntime, prefabHasRig ? _droneInstance.transform.GetChild(0).localScale : Vector3.one * _droneScale);
			_droneModelUnderRig = null;
			if (prefabHasRig)
			{
				// Prefab already has DroneRig: set model child local position so center is at rig origin; move rig to path.
				Transform modelChild = _droneInstance.transform.GetChild(0);
				modelChild.localPosition = -scaledOffset;
				modelChild.localRotation = Quaternion.identity;
				_droneInstance.transform.position = position + _droneOffset; // rig position = path position = center
				_droneCenterOffsetRuntime = Vector3.zero;
				_droneModelUnderRig = modelChild;
				_droneModelLocalPositionUnderRig = -scaledOffset;
				// Ensure drone model is visible (in case prefab had it inactive)
				modelChild.gameObject.SetActive(true);
				Debug.Log($"DronePathFollower: Using prefab rig. Model '{modelChild.name}' under DroneRig (active={modelChild.gameObject.activeSelf}).");
			}
			else
			{
				// Create dummy parent (DroneRig), reparent drone model under it. We will only move/rotate the rig; the model follows as child.
				Vector3 centerWorld = _droneInstance.transform.TransformPoint(_droneCenterOffsetRuntime);
				GameObject rig = new GameObject("DroneRig");
				Transform spawnParentTransform = _droneSpawnParent != null ? _droneSpawnParent : transform;
				rig.transform.SetParent(spawnParentTransform, false);
				rig.transform.position = centerWorld;
				rig.transform.rotation = _droneInstance.transform.rotation;
				rig.transform.localScale = Vector3.one;

				// Keep world position when reparenting so the model doesn't jump; then offset so center is at rig.
				Transform modelTransform = _droneInstance.transform;
				modelTransform.SetParent(rig.transform, true);
				modelTransform.localScale = Vector3.one * Mathf.Max(0.01f, _droneScale); // avoid zero scale
				_droneModelUnderRig = modelTransform;
				_droneModelLocalPositionUnderRig = -scaledOffset;
				modelTransform.localPosition = _droneModelLocalPositionUnderRig;
				modelTransform.localRotation = Quaternion.identity;

				_droneInstance = rig;
				_droneCenterOffsetRuntime = Vector3.zero;
				// Ensure drone model is visible (in case prefab had it inactive)
				modelTransform.gameObject.SetActive(true);
				Debug.Log($"DronePathFollower: Rig created. Model '{modelTransform.name}' is child of DroneRig (active={modelTransform.gameObject.activeSelf}).");
			}

			SetupRecordLightStream();
		}

		private void LateUpdate()
		{
			// Keep drone model firmly under the rig so it always follows (fixes model not moving when only dummy moves).
			if (_droneModelUnderRig != null && _droneInstance != null && _droneModelUnderRig.parent == _droneInstance.transform)
			{
				_droneModelUnderRig.localPosition = _droneModelLocalPositionUnderRig;
				_droneModelUnderRig.localRotation = Quaternion.identity;
			}
		}

	/// <summary>
	/// Coroutine that pauses the drone, then rotates it to face the next waypoint.
	/// Thesis Feature: Shortest-angle rotation for efficient indoor navigation.
	/// </summary>
	private IEnumerator StopAndRotateToNext(WaypointSegment currentWaypoint, Vector3? nextWaypointPosition, float pauseDuration)
	{
		if (_droneInstance == null) yield break;

		// Step 1: Pause at current waypoint (half the duration)
		float pauseTime = pauseDuration * 0.5f;
		float elapsed = 0f;

		while (elapsed < pauseTime)
		{
			if (_currentState == FlightState.Paused)
			{
				while (_currentState == FlightState.Paused)
				{
					yield return null;
				}
				continue;
			}

			if (_currentState != FlightState.Playing) yield break;

			elapsed += Time.deltaTime;

			if (_droneInstance != null)
			{
				_droneInstance.transform.position = GetDroneRootPositionForCenter(currentWaypoint.Position);
			}

			yield return null;
		}

		// Step 2: Rotate to face next waypoint (if there is one)
		if (nextWaypointPosition.HasValue)
		{
			Quaternion startRotation = _droneInstance.transform.rotation;
			
			// Calculate direction to next waypoint (shortest angle on horizontal plane)
			Vector3 directionToNext = Vector3.ProjectOnPlane(nextWaypointPosition.Value - currentWaypoint.Position, Vector3.up);
			
			if (directionToNext.sqrMagnitude > 0.0001f)
			{
				directionToNext.Normalize();
				Quaternion targetRotation = GetDroneRotationForForward(directionToNext);

				// Rotate over the remaining duration
				float rotateTime = pauseDuration * 0.5f;
				elapsed = 0f;

				while (elapsed < rotateTime)
				{
					if (_currentState == FlightState.Paused)
					{
						while (_currentState == FlightState.Paused)
						{
							yield return null;
						}
						continue;
					}

					if (_currentState != FlightState.Playing) yield break;

					elapsed += Time.deltaTime;
					float t = Mathf.Clamp01(elapsed / rotateTime);

					if (_droneInstance != null)
					{
						_droneInstance.transform.position = GetDroneRootPositionForCenter(currentWaypoint.Position);
						_droneInstance.transform.rotation = Quaternion.Slerp(startRotation, targetRotation, t);
					}

					yield return null;
				}

				// Ensure final rotation is exact
				if (_droneInstance != null)
				{
					_droneInstance.transform.position = GetDroneRootPositionForCenter(currentWaypoint.Position);
					_droneInstance.transform.rotation = targetRotation;
					UpdateLastForward(directionToNext);
				}
			}
		}
	}

	/// <summary>
	/// Coroutine that performs a slow 360° rotation at a waypoint.
	/// Record360 Feature: Fly to anchor, move vertically to recording height, record, return to anchor, then rotate to next waypoint.
	/// </summary>
	/// <param name="waypoint">Current Record360 waypoint</param>
	/// <param name="nextWaypointPosition">Position of next waypoint (if any) to rotate toward after recording</param>
	/// <param name="duration">Duration of the 360° rotation</param>
	private IEnumerator Record360Rotation(WaypointSegment waypoint, Vector3? nextWaypointPosition, float duration)
	{
		if (_droneInstance == null) yield break;

		// Get the point handle to check if it has a separate recording position
		PointHandle handle = _pointManager != null ? _pointManager.GetPoint(waypoint.PointId) : null;
		Vector3 anchorPosition = waypoint.Position;
		Vector3 recordingPosition = anchorPosition; // Default to anchor if no separate position

		if (handle != null && handle.HasRecordingPosition && handle.RecordingPosition.HasValue)
		{
			recordingPosition = handle.RecordingPosition.Value;
			Debug.Log($"DronePathFollower: Record360 waypoint has separate recording position: Anchor={anchorPosition}, Recording={recordingPosition}");
		}

		bool hasVerticalDetour = Vector3.Distance(anchorPosition, recordingPosition) > 0.01f;

		// Step 1: Pause at anchor position
		if (_recordPauseSeconds > 0f && hasVerticalDetour)
		{
			yield return PauseAtPosition(anchorPosition, _recordPauseSeconds);
		}

		// Step 2: Fly vertically to recording position (if different from anchor)
		// Don't rotate during vertical movement - maintain current orientation
		if (hasVerticalDetour)
		{
			yield return StartCoroutine(FlyToPosition(anchorPosition, recordingPosition, false));
		}

		// Step 3: Perform 360° recording at recording position (cone stays with rig so it goes up)
		bool showingLightStream = PrepareRecordLightStreamForRecord();

		if (_recordPauseSeconds > 0f)
		{
			yield return PauseAtPosition(recordingPosition, _recordPauseSeconds);
		}

		Quaternion baseRotation = ComputeLevelRotation(_droneInstance.transform.forward);
		_droneInstance.transform.rotation = baseRotation;
		UpdateLastForward(baseRotation * Vector3.forward);

		float elapsed = 0f;

		while (elapsed < duration)
		{
			// Wait for play state if paused
			if (_currentState == FlightState.Paused)
			{
				while (_currentState == FlightState.Paused)
				{
					yield return null;
				}
				continue;
			}

			if (_currentState != FlightState.Playing) yield break;

			elapsed += Time.deltaTime;
			float t = Mathf.Clamp01(elapsed / duration);

			if (_droneInstance != null)
			{
				_droneInstance.transform.position = GetDroneRootPositionForCenter(recordingPosition);
				_droneInstance.transform.rotation = baseRotation * Quaternion.AngleAxis(t * 360f, Vector3.up);
			}

			yield return null;
		}

		// Reset to start rotation
		if (_droneInstance != null)
		{
			_droneInstance.transform.position = GetDroneRootPositionForCenter(recordingPosition);
			_droneInstance.transform.rotation = baseRotation;
			UpdateLastForward(baseRotation * Vector3.forward);
		}

		if (showingLightStream)
		{
			SetRecordLightStreamVisible(false);
		}

		if (_recordPauseSeconds > 0f)
		{
			yield return PauseAtPosition(recordingPosition, _recordPauseSeconds);
		}

		// Step 4: Return to anchor position (if we moved vertically)
		// Don't rotate during vertical return - maintain current orientation
		if (hasVerticalDetour)
		{
			yield return StartCoroutine(FlyToPosition(recordingPosition, anchorPosition, false));
		}

		// Step 5: Rotate to face next waypoint (if there is one)
		// This ensures the drone is oriented correctly before flying to the next point
		if (nextWaypointPosition.HasValue && _droneInstance != null)
		{
			Quaternion startRotation = _droneInstance.transform.rotation;
			
			// Calculate direction to next waypoint (shortest angle on horizontal plane)
			Vector3 directionToNext = Vector3.ProjectOnPlane(nextWaypointPosition.Value - anchorPosition, Vector3.up);
			
			if (directionToNext.sqrMagnitude > 0.0001f)
			{
				directionToNext.Normalize();
				Quaternion targetRotation = GetDroneRotationForForward(directionToNext);

				// Rotate over a short duration (use same as stop rotate duration)
				float rotateTime = _stopRotateDuration * 0.5f;
				elapsed = 0f;

				while (elapsed < rotateTime)
				{
					if (_currentState == FlightState.Paused)
					{
						while (_currentState == FlightState.Paused)
						{
							yield return null;
						}
						continue;
					}

					if (_currentState != FlightState.Playing) yield break;

					elapsed += Time.deltaTime;
					float t = Mathf.Clamp01(elapsed / rotateTime);

					if (_droneInstance != null)
					{
						_droneInstance.transform.position = GetDroneRootPositionForCenter(anchorPosition);
						_droneInstance.transform.rotation = Quaternion.Slerp(startRotation, targetRotation, t);
					}

					yield return null;
				}

				// Ensure final rotation is exact
				if (_droneInstance != null)
				{
					_droneInstance.transform.position = GetDroneRootPositionForCenter(anchorPosition);
					_droneInstance.transform.rotation = targetRotation;
					UpdateLastForward(directionToNext);
				}
			}
		}
	}

		private IEnumerator PauseAtPosition(Vector3 position, float duration)
		{
			if (_droneInstance == null) yield break;
			if (duration <= 0f) yield break;

			float elapsed = 0f;
			while (elapsed < duration)
			{
				if (_currentState == FlightState.Paused)
				{
					while (_currentState == FlightState.Paused)
					{
						yield return null;
					}
					continue;
				}

				if (_currentState != FlightState.Playing) yield break;

				elapsed += Time.deltaTime;
				if (_droneInstance != null)
				{
					_droneInstance.transform.position = GetDroneRootPositionForCenter(position);
				}
				yield return null;
			}
		}

		private Quaternion ComputeLevelRotation(Vector3 forward)
		{
			Vector3 flatForward = Vector3.ProjectOnPlane(forward, Vector3.up);
			if (flatForward.sqrMagnitude < 0.0001f)
			{
				flatForward = _lastFlatForward.sqrMagnitude > 0.0f ? _lastFlatForward : Vector3.forward;
			}
			else
			{
				flatForward.Normalize();
			}

			Quaternion look = Quaternion.LookRotation(flatForward, Vector3.up);
			return look * Quaternion.Euler(0f, _droneForwardRotationOffsetDegrees, 0f);
		}

		/// <summary>Returns rotation for the drone so its forward (with offset) aligns with the given world direction.</summary>
		private Quaternion GetDroneRotationForForward(Vector3 forward)
		{
			Vector3 flat = Vector3.ProjectOnPlane(forward, Vector3.up);
			if (flat.sqrMagnitude < 0.0001f) flat = _lastFlatForward;
			else flat.Normalize();
			Quaternion look = Quaternion.LookRotation(flat, Vector3.up);
			return look * Quaternion.Euler(0f, _droneForwardRotationOffsetDegrees, 0f);
		}

		/// <summary>Compute the world-space center of the combined bounds of all Renderers under root. Returns true if at least one renderer was found.</summary>
		private bool TryGetBoundsCenter(Transform root, out Vector3 centerWorld)
		{
			centerWorld = root.position;
			Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
			if (renderers == null || renderers.Length == 0) return false;
			Bounds combined = renderers[0].bounds;
			for (int i = 1; i < renderers.Length; i++)
				combined.Encapsulate(renderers[i].bounds);
			centerWorld = combined.center;
			return true;
		}

		/// <summary>Find a descendant by exact name (recursive; Unity's Find() only checks direct children).</summary>
		private Transform FindChildRecursive(Transform parent, string name)
		{
			if (parent == null || string.IsNullOrEmpty(name)) return null;
			for (int i = 0; i < parent.childCount; i++)
			{
				Transform child = parent.GetChild(i);
				if (child.name == name) return child;
				Transform found = FindChildRecursive(child, name);
				if (found != null) return found;
			}
			return null;
		}

		/// <summary>Find by hierarchy path (e.g. "Body1/Body1:102") or by name with fallbacks. Drone_VR prefab has flat hierarchy: root's direct children are Body1, Body1:95, Body1:102, etc.</summary>
		private Transform FindChildWithFallbacks(Transform root, string preferredName)
		{
			if (root == null || string.IsNullOrEmpty(preferredName)) return null;
			// If the string contains "/", treat it as a path from root (e.g. "Body1/Body1:102")
			if (preferredName.IndexOf('/') >= 0)
			{
				Transform byPath = FindChildByPath(root, preferredName);
				if (byPath != null) return byPath;
				// Drone_VR: Body1:95 and Body1:102 are direct children of root, not under Body1. Try last path segment by name.
				string[] pathParts = preferredName.Split('/');
				string lastName = pathParts[pathParts.Length - 1].Trim();
				if (!string.IsNullOrEmpty(lastName))
				{
					Transform byLastName = FindChildRecursive(root, lastName);
					if (byLastName != null) return byLastName;
				}
			}
			Transform t = FindChildRecursive(root, preferredName);
			if (t != null) return t;
			// Unity sometimes uses "Body1 (102)" instead of "Body1:102"
			string alt = preferredName.Replace(":", " (") + ")";
			if (alt != preferredName)
			{
				t = FindChildRecursive(root, alt);
				if (t != null) return t;
			}
			// Extract number suffix (e.g. 102 from "Body1:102" or "Body1 (102)")
			string suffix = null;
			int colon = preferredName.LastIndexOf(':');
			if (colon >= 0 && colon + 1 < preferredName.Length)
				suffix = preferredName.Substring(colon + 1).Trim();
			else
			{
				int open = preferredName.LastIndexOf('(');
				if (open >= 0 && open + 1 < preferredName.Length)
					suffix = preferredName.Substring(open + 1).TrimEnd(')', ' ').Trim();
			}
			if (!string.IsNullOrEmpty(suffix))
			{
				t = FindChildByNameEnding(root, suffix);
				if (t != null) return t;
			}
			// Last resort: scan ALL descendants (handles any hierarchy depth and naming)
			Transform[] all = root.GetComponentsInChildren<Transform>(true);
			for (int i = 0; i < all.Length; i++)
			{
				if (all[i] == root) continue;
				if (all[i].name == preferredName || all[i].name == alt) return all[i];
				if (!string.IsNullOrEmpty(suffix) && (all[i].name.EndsWith(":" + suffix) || all[i].name.EndsWith(" (" + suffix + ")")))
					return all[i];
			}
			return null;
		}

		/// <summary>Find a descendant by path from root, e.g. "Body1/Body1:102". Unity's Find(path) supports slash-separated paths.</summary>
		private Transform FindChildByPath(Transform root, string path)
		{
			if (root == null || string.IsNullOrEmpty(path)) return null;
			Transform t = root.Find(path.Trim());
			if (t != null) return t;
			// Fallback: walk path segment by segment (in case Find path fails in some Unity versions)
			string[] parts = path.Split('/');
			Transform current = root;
			for (int i = 0; i < parts.Length; i++)
			{
				string part = parts[i].Trim();
				if (string.IsNullOrEmpty(part)) continue;
				Transform next = current.Find(part);
				if (next == null) return null;
				current = next;
			}
			return current;
		}

		private Transform FindChildByNameEnding(Transform parent, string numberSuffix)
		{
			if (parent == null) return null;
			for (int i = 0; i < parent.childCount; i++)
			{
				Transform child = parent.GetChild(i);
				string n = child.name;
				if (n.EndsWith(":" + numberSuffix) || n.EndsWith(" (" + numberSuffix + ")") || n.EndsWith("(" + numberSuffix + ")") || n == numberSuffix)
					return child;
				Transform found = FindChildByNameEnding(child, numberSuffix);
				if (found != null) return found;
			}
			return null;
		}

		private void LogChildNamesForDebug(Transform droneRoot, string purpose, string expectedName)
		{
			Debug.LogWarning($"DronePathFollower: {purpose} child '{expectedName}' not found. Path/cone will use fallback. Listing first 130 descendant names (copy exact name into Inspector):");
			List<string> names = new List<string>();
			CollectDescendantNames(droneRoot, names, 130);
			for (int i = 0; i < names.Count; i++)
				Debug.LogWarning($"  [{i}] \"{names[i]}\"");
		}

		private void CollectDescendantNames(Transform t, List<string> names, int max)
		{
			if (names.Count >= max) return;
			for (int i = 0; i < t.childCount && names.Count < max; i++)
			{
				Transform c = t.GetChild(i);
				names.Add(c.name);
				CollectDescendantNames(c, names, max);
			}
		}

		private void UpdateLastForward(Vector3 forward)
		{
			Vector3 flatForward = Vector3.ProjectOnPlane(forward, Vector3.up);
			if (flatForward.sqrMagnitude >= 0.0001f)
			{
				_lastFlatForward = flatForward.normalized;
			}
		}

		/// <summary>
		/// Returns the world position for the drone root so that the drone's center (path-follow point) is exactly at desiredCenterWorld.
		/// The blue path is fixed; we only move the drone. This computes where to put the root so the center lies on the path.
		/// </summary>
		private Vector3 GetDroneRootPositionForCenter(Vector3 desiredCenterWorld)
		{
			if (_droneInstance == null || _droneCenterOffsetRuntime == Vector3.zero)
				return desiredCenterWorld;
			Vector3 worldOffset = _droneInstance.transform.TransformPoint(_droneCenterOffsetRuntime) - _droneInstance.transform.position;
			return desiredCenterWorld - worldOffset;
		}

		private void SetupRecordLightStream()
		{
			if (!_showRecordLightStream || _droneInstance == null)
			{
				return;
			}

			try
			{
			// Clean up existing cone if any
			CleanupRecordLightStream(false);

			// Cone always on rig, center at rig (no attach-to-child logic)
			Transform coneParent = _droneInstance.transform;
			GameObject coneGO = new GameObject("RecordLightCone");
			coneGO.transform.SetParent(coneParent, false);
			coneGO.transform.localPosition = Vector3.zero;
			coneGO.transform.localRotation = Quaternion.identity;
			_recordLightConeMesh = coneGO;

			// Add MeshFilter and MeshRenderer
			MeshFilter meshFilter = coneGO.AddComponent<MeshFilter>();
			MeshRenderer meshRenderer = coneGO.AddComponent<MeshRenderer>();

			// Create cone mesh
			Mesh coneMesh = CreateConeMesh();
			meshFilter.mesh = coneMesh;

			// Setup material
			meshRenderer.material = GetOrCreateRecordLightStreamMaterial();
			meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			meshRenderer.receiveShadows = false;

			UpdateRecordLightStreamVisual();
			SetRecordLightStreamVisible(false);
			}
			catch (System.Exception ex)
			{
				Debug.LogError($"DronePathFollower: SetupRecordLightStream threw: {ex.Message}\n{ex.StackTrace}");
			}
		}

		/// <summary>
		/// Creates a procedural cone mesh for the spotlight effect.
		/// Creates a cone from a point (apex) to a circle, with gradient fade along length and at edges.
		/// </summary>
		private Mesh CreateConeMesh()
		{
			Mesh mesh = new Mesh();
			mesh.name = "RecordLightCone";

			// Hardcoded short length so cone stays close to rig (cone center = rig center). Length extended by factor 12 only along z; radius unchanged.
			const float length = 0.125f;
			const float lengthFactor = 12f;
			float halfAngle = _coneAngle * 0.5f * Mathf.Deg2Rad;
			// Base radius from angle and length; factor 5 makes base 5x bigger
			const float baseRadiusFactor = 5f;
			float radius = Mathf.Tan(halfAngle) * length * (_recordLightStreamWidth > 0f ? _recordLightStreamWidth / 0.03f : 1f) * baseRadiusFactor;

			int segments = _coneSegments;
			int rings = 8; // Number of rings along the length for smooth gradient
			int vertexCount = 1 + (rings * segments); // Apex + rings of vertices
			Vector3[] vertices = new Vector3[vertexCount];
			Vector2[] uv = new Vector2[vertexCount];
			Color[] colors = new Color[vertexCount];

			// Apex point (top of cone) - brightest, full color
			vertices[0] = Vector3.zero;
			uv[0] = new Vector2(0.5f, 1f);
			colors[0] = _recordLightStreamColor;

			int vertexIndex = 1;

			// Create rings along the length of the cone (length 12x longer, radius unchanged)
			for (int ring = 0; ring < rings; ring++)
			{
				float t = (float)ring / (rings - 1); // 0 at top, 1 at bottom
				float z = t * length * lengthFactor;
				float currentRadius = radius * t; // Radius increases as we go down

				// Calculate fade along length - fade more at the end
				float lengthFade = 1f;
				if (t > 0.6f) // Start fading in the last 40% of length
				{
					float fadeStart = 0.6f;
					float fadeRange = 1f - fadeStart;
					float fadeT = (t - fadeStart) / fadeRange;
					lengthFade = 1f - (fadeT * fadeT); // Quadratic fade for smoother transition
				}

				// Create circle of vertices at this ring
				for (int i = 0; i < segments; i++)
				{
					float angle = (float)i / segments * 2f * Mathf.PI;
					float x = Mathf.Sin(angle) * currentRadius;
					float y = Mathf.Cos(angle) * currentRadius;
					vertices[vertexIndex] = new Vector3(x, y, z);
					
					// UV mapping
					uv[vertexIndex] = new Vector2((float)i / segments, 1f - t);
					
					// Color with both length fade and edge fade
					Color vertexColor = _recordLightStreamColor;
					
					// Fade based on distance from center (edge is more transparent)
					float distanceFromCenter = Mathf.Sqrt(x * x + y * y) / currentRadius;
					float edgeFade = 1f - (distanceFromCenter * 0.8f); // Fade to ~20% at edges
					
					// Combine length fade and edge fade
					vertexColor.a *= lengthFade * edgeFade;
					
					// Extra fade at the very bottom circle
					if (t > 0.9f)
					{
						float bottomFade = (t - 0.9f) / 0.1f; // Fade in last 10%
						vertexColor.a *= (1f - bottomFade * 0.5f); // Additional 50% fade at bottom
					}
					
					colors[vertexIndex] = vertexColor;
					vertexIndex++;
				}
			}

			// Create triangles for cone surface
			List<int> triangles = new List<int>();

			// Triangles from apex to first ring
			for (int i = 0; i < segments; i++)
			{
				int next = (i + 1) % segments;
				triangles.Add(0); // Apex
				triangles.Add(1 + i);
				triangles.Add(1 + next);
			}

			// Triangles between rings
			for (int ring = 0; ring < rings - 1; ring++)
			{
				int ringStart = 1 + ring * segments;
				int nextRingStart = 1 + (ring + 1) * segments;

				for (int i = 0; i < segments; i++)
				{
					int next = (i + 1) % segments;
					
					// First triangle
					triangles.Add(ringStart + i);
					triangles.Add(nextRingStart + i);
					triangles.Add(nextRingStart + next);
					
					// Second triangle
					triangles.Add(ringStart + i);
					triangles.Add(nextRingStart + next);
					triangles.Add(ringStart + next);
				}
			}

			mesh.vertices = vertices;
			mesh.triangles = triangles.ToArray();
			mesh.uv = uv;
			mesh.colors = colors;
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();

			return mesh;
		}

		private Material GetOrCreateRecordLightStreamMaterial()
		{
			if (_recordLightStreamMaterial == null)
			{
				// Try to find a transparent shader
				Shader shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
				if (shader == null)
				{
					shader = Shader.Find("Sprites/Default");
				}
				if (shader == null)
				{
					shader = Shader.Find("Standard");
				}

				_recordLightStreamMaterial = new Material(shader)
				{
					name = "RecordLightStream (Runtime)",
					enableInstancing = true,
					hideFlags = HideFlags.DontSave
				};

				// Setup for transparency if using Standard shader
				if (shader.name.Contains("Standard"))
				{
					_recordLightStreamMaterial.SetFloat("_Mode", 3); // Transparent mode
					_recordLightStreamMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
					_recordLightStreamMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
					_recordLightStreamMaterial.SetInt("_ZWrite", 0);
					_recordLightStreamMaterial.DisableKeyword("_ALPHATEST_ON");
					_recordLightStreamMaterial.EnableKeyword("_ALPHABLEND_ON");
					_recordLightStreamMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
					_recordLightStreamMaterial.renderQueue = 3000;
				}
			}

			_recordLightStreamMaterial.color = _recordLightStreamColor;
			return _recordLightStreamMaterial;
		}

		private void UpdateRecordLightStreamVisual()
		{
			if (_recordLightConeMesh == null) return;

			// Recreate mesh with updated parameters
			MeshFilter meshFilter = _recordLightConeMesh.GetComponent<MeshFilter>();
			if (meshFilter != null)
			{
				// Destroy old mesh
				if (meshFilter.sharedMesh != null && meshFilter.sharedMesh.name == "RecordLightCone")
				{
					DestroyImmediate(meshFilter.sharedMesh);
				}

				// Create new mesh with current settings
				meshFilter.mesh = CreateConeMesh();
			}

			// Update material color
			MeshRenderer meshRenderer = _recordLightConeMesh.GetComponent<MeshRenderer>();
			if (meshRenderer != null && meshRenderer.material != null)
			{
				meshRenderer.material.color = _recordLightStreamColor;
			}
		}

		private void SetRecordLightStreamVisible(bool visible)
		{
			if (_recordLightConeMesh != null)
			{
				_recordLightConeMesh.SetActive(visible);
			}
		}

		private bool PrepareRecordLightStreamForRecord()
		{
			if (!_showRecordLightStream || _droneInstance == null)
			{
				return false;
			}

			SetupRecordLightStream();

			if (_recordLightConeMesh == null)
			{
				return false;
			}

			UpdateRecordLightStreamVisual();
			SetRecordLightStreamVisible(true);
			_recordLightConeMesh.transform.SetParent(_droneInstance.transform, false);
			_recordLightConeMesh.transform.localPosition = Vector3.zero;
			_recordLightConeMesh.transform.localRotation = Quaternion.Euler(0f, 270f, 0f);
			// Debug: log when light is triggered so we can see where cone is vs drone
			if (_droneInstance != null && _recordLightConeMesh != null)
			{
				Vector3 coneWorld = _recordLightConeMesh.transform.position;
				Vector3 rigWorld = _droneInstance.transform.position;
				Vector3 modelWorld = _droneModelUnderRig != null ? _droneModelUnderRig.position : rigWorld;
				float distRigCone = Vector3.Distance(rigWorld, coneWorld);
				float distModelCone = Vector3.Distance(modelWorld, coneWorld);
				Debug.Log($"DronePathFollower: Light triggered at cone world {coneWorld}, rig {rigWorld}, model {modelWorld}. Distance rig–cone: {distRigCone:F4}, model–cone: {distModelCone:F4}");
			}
			return true;
		}

		private void CleanupRecordLightStream(bool destroyMaterial)
		{
			if (_recordLightConeMesh != null)
			{
				// Clean up mesh
				MeshFilter meshFilter = _recordLightConeMesh.GetComponent<MeshFilter>();
				if (meshFilter != null && meshFilter.sharedMesh != null)
				{
					DestroyImmediate(meshFilter.sharedMesh);
				}

				Destroy(_recordLightConeMesh);
				_recordLightConeMesh = null;
			}

			if (destroyMaterial && _recordLightStreamMaterial != null)
			{
				Destroy(_recordLightStreamMaterial);
				_recordLightStreamMaterial = null;
			}
		}


		private void OnDestroy()
		{
			Stop();
			CleanupRecordLightStream(true);
		}

		/// <summary>Console debug: log where the light cone is attached and distances to drone rig/model. Use to find why light appears far from drone.</summary>
		[ContextMenu("Debug: Log drone light attachment")]
		public void DebugLogDroneLightAttachment()
		{
			const string tag = "[DronePathFollower] DEBUG Light";
			if (_droneInstance == null)
			{
				Debug.LogWarning($"{tag} No drone instance (not flying). Start a flight then run this again, or run when cone is visible.");
				return;
			}
			Vector3 rigWorld = _droneInstance.transform.position;
			Debug.Log($"{tag} Drone rig '{_droneInstance.name}' world position: {rigWorld}");
			if (_droneModelUnderRig != null)
			{
				Vector3 modelWorld = _droneModelUnderRig.position;
				float d = Vector3.Distance(rigWorld, modelWorld);
				Debug.Log($"{tag} Drone model '{_droneModelUnderRig.name}' world position: {modelWorld}, distance from rig: {d:F4}");
			}
			else
				Debug.Log($"{tag} No _droneModelUnderRig (model child of rig).");
			if (_recordLightConeMesh != null)
			{
				Vector3 coneWorld = _recordLightConeMesh.transform.position;
				Transform parent = _recordLightConeMesh.transform.parent;
				string chain = parent != null ? parent.name : "null";
				while (parent != null && parent.parent != null) { parent = parent.parent; chain += " <- " + parent.name; }
				Debug.Log($"{tag} Record light cone world position: {coneWorld}, parent chain: {chain}");
				float distRigCone = Vector3.Distance(rigWorld, coneWorld);
				Debug.Log($"{tag} Distance rig–cone: {distRigCone:F4} (should be ~0 if cone is at rig origin)");
				if (_droneModelUnderRig != null)
				{
					float distModelCone = Vector3.Distance(_droneModelUnderRig.position, coneWorld);
					Debug.Log($"{tag} Distance model–cone: {distModelCone:F4}");
				}
			}
			else
				Debug.Log($"{tag} No record light cone mesh (cone not created yet or flight not at Record360). Cone is parented to DroneRig at local (0,0,0).");
		}

		/// <summary>
		/// Data structure for a waypoint segment in the flight path.
		/// </summary>
		private struct WaypointSegment
		{
			public int PointId;
			public Vector3 Position;
			public WaypointType Type;
			public float Yaw;
		}
	}
}
