#!/usr/bin/env python3
"""
Extract participant movement path from a trial JSON file and write as example_path2.json
in the format expected by FlightDataVisualizer: [{ "x", "y", "z", "t" }, ...].
Usage: python extract_path_from_trial_json.py <input_trial.json> [output_path]
Default output: example_path2.json in repo root.
"""
import json
import sys
import os

def main():
    if len(sys.argv) < 2:
        print("Usage: python extract_path_from_trial_json.py <input_trial.json> [output_path]", file=sys.stderr)
        sys.exit(1)
    input_path = sys.argv[1]
    output_path = sys.argv[2] if len(sys.argv) > 2 else os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "example_path2.json"
    )
    with open(input_path, "r", encoding="utf-8") as f:
        data = json.load(f)
    samples = data.get("participantMovement", {}).get("samples", [])
    if not samples:
        print("No participantMovement.samples found in JSON.", file=sys.stderr)
        sys.exit(1)
    path = []
    for s in samples:
        pos = s.get("position", {})
        t = s.get("time", 0)
        path.append({
            "x": pos.get("x", 0),
            "y": pos.get("y", 0),
            "z": pos.get("z", 0),
            "t": t
        })
    with open(output_path, "w", encoding="utf-8") as f:
        json.dump(path, f, indent=2)
    print(f"Wrote {len(path)} points to {output_path}")

if __name__ == "__main__":
    main()
