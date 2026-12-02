"""Package original MT5 Python arrays for the isolated October Development replay."""

import argparse
import hashlib
import io
import json
from datetime import date
from pathlib import Path

import numpy as np


FRAMES = {"H4": 14400, "H1": 3600, "M5": 300, "M1": 60}
FIELDS = ("time", "open", "high", "low", "close", "tick_volume", "spread", "real_volume")
PROVIDER = "OANDA Global Markets Limited"
SERVER = "OANDA_Global-Demo-1"


def pack_frame(directory, frame, seconds):
    metadata_bytes = (directory / f"{frame}.json").read_bytes()
    metadata = json.loads(metadata_bytes)
    if (metadata["provider"], metadata["server"], metadata["demo"], metadata["symbol"],
            metadata["frame"], metadata["seconds"]) != (PROVIDER, SERVER, True, "US100", frame, seconds):
        raise ValueError(f"Unexpected original identity for {frame}")
    original = (directory / f"{frame}.npy").read_bytes()
    digest = hashlib.sha256(original).hexdigest()
    if digest != metadata["sha256"]:
        raise ValueError(f"Original SHA-256 mismatch for {frame}")
    rates = np.load(io.BytesIO(original), allow_pickle=False)
    if (rates.ndim != 1 or rates.dtype.names != FIELDS or rates.dtype["time"].kind != "i"
            or not len(rates) or len(rates) != metadata["rows"]
            or [int(rates["time"][0]), int(rates["time"][-1])] != metadata["nativeRawSpan"]):
        raise ValueError(f"Unexpected original row layout for {frame}")
    return {
        "timeframe": frame,
        "originalSha256": digest,
        "metadataSha256": hashlib.sha256(metadata_bytes).hexdigest(),
        "bars": [{"originalTime": int(row["time"]), "open": float(row["open"]), "high": float(row["high"]),
                  "low": float(row["low"]), "close": float(row["close"]), "tickVolume": int(row["tick_volume"])}
                 for row in rates],
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    october = [date(2026, 10, day) for day in range(1, 32)]
    packet = {
        "schema": "moneyway.nasdaq-retrospective-raw.v1",
        "provider": PROVIDER,
        "server": SERVER,
        "demo": True,
        "symbol": "US100",
        "clockRepresentation": "UnshiftedCopyRatesRangeIntegers",
        "exposure": "Development",
        "sessions": [day.isoformat() for day in october if day.weekday() < 5],
        "frames": [pack_frame(args.source, frame, width) for frame, width in FRAMES.items()],
    }
    data = (json.dumps(packet, separators=(",", ":"), allow_nan=False) + "\n").encode()
    with args.output.open("xb") as output:
        output.write(data)
    print(hashlib.sha256(data).hexdigest())


if __name__ == "__main__":
    main()
