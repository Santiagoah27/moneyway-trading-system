"""Package hash-bound MT5 arrays for an approved retrospective Development scope."""

import argparse
import hashlib
import io
import json
from datetime import datetime
from pathlib import Path

import numpy as np


FRAMES = {"H4": 14400, "H1": 3600, "M5": 300, "M1": 60}
FIELDS = ("time", "open", "high", "low", "close", "tick_volume", "spread", "real_volume")
PROVIDER = "OANDA Global Markets Limited"
SERVER = "OANDA_Global-Demo-1"
AUTHORIZATIONS = Path(__file__).resolve().parents[2] / "src/backend/MoneyWay.Worker/NasdaqRetrospectiveAuthorizations.json"


def pack_frame(directory, frame, seconds, scope=None):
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
    metadata_digest = hashlib.sha256(metadata_bytes).hexdigest()
    if scope is not None:
        pins = scope["sources"][frame]
        if (digest, metadata_digest) != (pins["originalSha256"], pins["metadataSha256"]):
            raise ValueError(f"Source differs from the authorized artifacts for {frame}")
        start = int(datetime.fromisoformat(scope["rawStart"]).timestamp())
        end = int(datetime.fromisoformat(scope["rawEnd"]).timestamp())
        rates = rates[(rates["time"] >= start) & (rates["time"] + seconds <= end)]
        if not len(rates):
            raise ValueError(f"No complete original bars in the authorized scope for {frame}")
    return {
        "timeframe": frame,
        "originalSha256": digest,
        "metadataSha256": metadata_digest,
        "bars": [{"originalTime": int(row["time"]), "open": float(row["open"]), "high": float(row["high"]),
                  "low": float(row["low"]), "close": float(row["close"]), "tickVolume": int(row["tick_volume"])}
                 for row in rates],
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--dataset", help="Authorized dataset ID. Defaults to the frozen October packet.")
    args = parser.parse_args()
    registry = json.loads(AUTHORIZATIONS.read_text(encoding="utf-8"))
    scope = registry["legacy"] if args.dataset is None else next(
        (item for item in registry["datasets"] if item["datasetId"] == args.dataset), None)
    if scope is None:
        parser.error("Unknown authorized dataset ID")
    packet = {
        "schema": "moneyway.nasdaq-retrospective-raw.v1",
        "provider": PROVIDER,
        "server": SERVER,
        "demo": True,
        "symbol": "US100",
        "clockRepresentation": "UnshiftedCopyRatesRangeIntegers",
        "exposure": "Development",
        "sessions": scope["sessions"],
        "frames": [pack_frame(args.source, frame, width, scope if args.dataset is not None else None)
                   for frame, width in FRAMES.items()],
    }
    data = (json.dumps(packet, separators=(",", ":"), allow_nan=False) + "\n").encode()
    digest = hashlib.sha256(data).hexdigest()
    if args.dataset is not None and scope.get("packetSha256") not in (None, digest):
        raise ValueError("Packed bytes differ from the authorized packet")
    with args.output.open("xb") as output:
        output.write(data)
    print(digest)


if __name__ == "__main__":
    main()
