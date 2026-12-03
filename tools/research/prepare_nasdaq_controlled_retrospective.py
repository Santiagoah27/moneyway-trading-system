"""Offline packaging for a separately authorized isolated run. Emits metadata only."""

import argparse
import hashlib
import io
import json
from datetime import datetime, timezone
from pathlib import Path

import numpy as np

from prepare_nasdaq_retrospective import FIELDS, FRAMES, PROVIDER, SERVER


def sha(data):
    return hashlib.sha256(data).hexdigest()


def pin(path, data):
    with path.open("xb") as output:
        output.write(data)
    return {"name": path.name, "sha256": sha(data)}


def pack(source, output, shard, metadata_sha, start, end):
    if not shard.isascii() or not shard.replace("-", "").isalnum():
        raise ValueError("Use a shard ID with letters, digits and hyphens only")
    metadata = (source / "acquisition-manifest.json").read_bytes()
    if sha(metadata) != metadata_sha:
        raise ValueError("Acquisition manifest hash mismatch")
    manifest = json.loads(metadata)
    identity = manifest.get("source", manifest.get("identity"))
    if (identity.get("provider", identity.get("company")), identity["server"], identity["symbol"],
            identity["demo"]) != (PROVIDER, SERVER, "US100", True):
        raise ValueError("Unexpected acquisition identity")
    lower, upper = start.timestamp(), end.timestamp()
    if not 0 < upper - lower <= 100 * 86400:
        raise ValueError("Shard bounds must cover at most 100 days")

    packet_frames, source_frames, originals = [], [], []
    metadata_name = f"{shard}-acquisition.json"
    for frame, width in FRAMES.items():
        item = manifest["frames"][frame]
        expected_name = f"{frame}.npy"
        if Path(item["originalFile"]).name != expected_name:
            raise ValueError(f"Unexpected original name for {frame}")
        recorded_start = item.get("requestNativeStart", item.get("requestStartNative", item.get("startNative")))
        recorded_end = item.get("requestNativeEndExclusive",
                                item.get("requestEndNativeExclusive", item.get("endNativeExclusive")))
        if not native_coordinate(recorded_start) <= lower < upper <= native_coordinate(recorded_end):
            raise ValueError(f"Shard is outside acquisition bounds for {frame}")
        original = (source / expected_name).read_bytes()
        digest = sha(original)
        if digest != item["originalSha256"]:
            raise ValueError(f"Original hash mismatch for {frame}")
        rates = np.load(io.BytesIO(original), allow_pickle=False)
        if (rates.ndim != 1 or rates.dtype.names != FIELDS or rates.dtype["time"].kind != "i"
                or len(rates) != item["returned"] or np.any(rates["time"][1:] <= rates["time"][:-1])):
            raise ValueError(f"Unexpected array shape, row count or native ordering for {frame}")
        runtime_name = f"{shard}-{expected_name}"
        originals.append((runtime_name, original))
        source_frames.append({"timeframe": frame, "original": {"name": runtime_name, "sha256": digest},
                              "metadata": {"name": metadata_name, "sha256": metadata_sha}})
        rates = rates[(rates["time"] >= lower) & (rates["time"] + width <= upper)]
        packet_frames.append({
            "timeframe": frame, "originalSha256": digest, "metadataSha256": metadata_sha,
            "bars": [{"originalTime": int(row["time"]), "open": float(row["open"]), "high": float(row["high"]),
                      "low": float(row["low"]), "close": float(row["close"]), "tickVolume": int(row["tick_volume"])}
                     for row in rates],
        })
    data = dict(schema="moneyway.controlled-retrospective-raw.v1", exposure="ControlledRetrospectiveResearch",
                provider=PROVIDER, server=SERVER, symbol="US100", demo=True,
                clockRepresentation="UnshiftedCopyRatesRangeIntegers", frames=packet_frames)
    packet = json.dumps(data, separators=(",", ":"), allow_nan=False).encode()
    for name, original in originals:
        pin(output / name, original)
    pin(output / metadata_name, metadata)
    return dict(rawStart=start.isoformat(), rawEnd=end.isoformat(), frames=source_frames,
                packet=pin(output / f"{shard}-packet.json", packet))


def native_coordinate(value):
    return datetime.strptime(value, "%Y-%m-%d %H:%M:%S").replace(tzinfo=timezone.utc).timestamp()


def indices(output, sessions, block):
    if sessions < block:
        raise ValueError("Nominal session count must cover the requested block length")
    generator = np.random.Generator(np.random.PCG64(20261203))
    shape = (49_999, (sessions + block - 1) // block)
    starts = generator.integers(0, sessions - block + 1, size=shape, dtype=np.int32)
    return dict(indices=pin(output, starts.astype("<i4", copy=False).tobytes()),
                generator=f"NumPy-PCG64/{np.__version__}",
                settings=dict(blockLength=block, replicates=49_999, seed=20261203, alpha=0.05, nullSessionR=0))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    packet = commands.add_parser("pack")
    packet.add_argument("source", type=Path)
    packet.add_argument("output", type=Path, help="Existing restricted staging directory")
    packet.add_argument("shard")
    packet.add_argument("manifest_sha256")
    packet.add_argument("native_start", type=datetime.fromisoformat)
    packet.add_argument("native_end_exclusive", type=datetime.fromisoformat)
    plan = commands.add_parser("indices")
    plan.add_argument("output", type=Path)
    plan.add_argument("sessions", type=int)
    plan.add_argument("block", type=int, choices=[5, 10])
    args = parser.parse_args()
    if args.command == "pack":
        if any(bound.tzinfo != timezone.utc or bound.microsecond for bound in
               (args.native_start, args.native_end_exclusive)):
            parser.error("Use whole native-coordinate seconds with the +00:00 encoding marker")
        result = pack(args.source, args.output, args.shard, args.manifest_sha256,
                      args.native_start, args.native_end_exclusive)
    else:
        result = indices(args.output, args.sessions, args.block)
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
