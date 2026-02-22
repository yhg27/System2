#!/usr/bin/env python3
"""
Extract the dronePlannedMovement section from a trial/session JSON file.
If the file has "dronePlannedMovement", use it as-is.
If not but it has "detailedSegments", build dronePlannedMovement from segments
(same logic as ExperimentDataManager.BuildDronePlannedMovement: sample every 0.1m).

Usage:
  python extract_drone_planned_movement.py [input_trial.json] [output.json]
  If output is omitted, writes example_path_20260210.json in repo root.
  Example: python extract_drone_planned_movement.py trial.json FlightData/example_path_20260211_dronemovement.json

Default input: ExperimentData/RoomView_Corridor/P01_RoomView_Corridor.json
"""
import json
import sys
import os

SAMPLE_STEP_METERS = 0.1
REPO_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUTPUT_FILENAME = "example_path_20260210.json"
DEFAULT_INPUT = os.path.join(REPO_ROOT, "ExperimentData", "RoomView_Corridor", "P01_RoomView_Corridor.json")


def vec_lerp(a, b, t):
    return {
        "x": a["x"] + (b["x"] - a["x"]) * t,
        "y": a["y"] + (b["y"] - a["y"]) * t,
        "z": a["z"] + (b["z"] - a["z"]) * t,
    }


def build_drone_planned_movement_from_segments(segments):
    """Build dronePlannedMovement from detailedSegments (same logic as C# BuildDronePlannedMovement)."""
    samples = []
    total_distance = 0.0
    active = [s for s in segments if not s.get("wasBlocked", True)]

    for seg in active:
        from_pos = seg.get("fromPos", {})
        to_pos = seg.get("toPos", {})
        seg_len = seg.get("length3D", 0.0)
        if seg_len <= 0:
            continue
        num_steps = max(1, round(seg_len / SAMPLE_STEP_METERS))
        for i in range(num_steps + 1):
            t = (i / num_steps) if num_steps > 0 else 1.0
            pos = vec_lerp(from_pos, to_pos, t)
            time = total_distance + t * seg_len
            samples.append({"time": time, "position": pos})
        total_distance += seg_len

    return {
        "totalDistanceMoved": total_distance,
        "samples": samples,
    }


def main():
    input_path = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_INPUT
    if len(sys.argv) >= 3:
        output_path = sys.argv[2]
        if not os.path.isabs(output_path):
            output_path = os.path.join(REPO_ROOT, output_path)
    else:
        output_path = os.path.join(REPO_ROOT, OUTPUT_FILENAME)

    # Ensure output directory exists
    out_dir = os.path.dirname(output_path)
    if out_dir:
        os.makedirs(out_dir, exist_ok=True)

    if not os.path.isfile(input_path):
        print(f"Input file not found: {input_path}", file=sys.stderr)
        sys.exit(1)

    with open(input_path, "r", encoding="utf-8") as f:
        data = json.load(f)

    if "dronePlannedMovement" in data:
        out = data["dronePlannedMovement"]
        print(f"Extracted existing dronePlannedMovement from {input_path}")
    elif "detailedSegments" in data:
        out = build_drone_planned_movement_from_segments(data["detailedSegments"])
        print(f"Built dronePlannedMovement from detailedSegments ({len(out['samples'])} samples)")
    else:
        print("JSON has neither 'dronePlannedMovement' nor 'detailedSegments'.", file=sys.stderr)
        sys.exit(1)

    with open(output_path, "w", encoding="utf-8") as f:
        json.dump(out, f, indent=2)

    print(f"Wrote {output_path}")
    return output_path


if __name__ == "__main__":
    main()
