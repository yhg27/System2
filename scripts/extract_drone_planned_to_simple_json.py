#!/usr/bin/env python3
"""
Extract dronePlannedMovement.samples from a trial JSON and write as simple format
[ { "x", "y", "z", "t" }, ... ] for use with FlightDataVisualizer (Load Flight Data).
Usage:
  python scripts/extract_drone_planned_to_simple_json.py <trial.json> [output.json]
  If output.json is omitted, writes to 20260218_example2.json in current directory.
"""
import json
import sys

def main():
    if len(sys.argv) < 2:
        print("Usage: extract_drone_planned_to_simple_json.py <trial.json> [output.json]", file=sys.stderr)
        sys.exit(1)
    inp = sys.argv[1]
    out = sys.argv[2] if len(sys.argv) > 2 else "20260218_example2.json"

    with open(inp, "r", encoding="utf-8") as f:
        data = json.load(f)

    dpm = data.get("dronePlannedMovement")
    if not dpm or "samples" not in dpm:
        print("No dronePlannedMovement.samples in file", file=sys.stderr)
        sys.exit(2)

    samples = dpm["samples"]
    simple = []
    for s in samples:
        pos = s.get("position", {})
        t = s.get("time", 0.0)
        simple.append({
            "x": pos.get("x", 0),
            "y": pos.get("y", 0),
            "z": pos.get("z", 0),
            "t": t
        })

    with open(out, "w", encoding="utf-8") as f:
        json.dump(simple, f, indent=2)

    print(f"Wrote {len(simple)} points to {out}")

if __name__ == "__main__":
    main()
