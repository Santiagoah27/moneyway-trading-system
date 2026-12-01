"""Stage and verify an inactive deployment. This tool does not interact with Task Scheduler."""

import argparse
import json
from pathlib import Path
import shutil

from prospective_capture_supervisor import ADAPTER, DLL, PLAN, SAFETY, SCRIPT, Deployment, digest, write_once


def stage(root, source, dotnet, runtime, plan):
    paths = [path for path in runtime.rglob("*") if path.is_file()]
    if not (runtime / DLL).is_file() or any(path.is_symlink() or not path.resolve().is_relative_to(runtime)
                                           for path in paths):
        raise ValueError("Expected a local, complete Worker publish directory")
    root.mkdir()
    tools = Path(__file__).resolve().parent
    artifacts = {SCRIPT: tools / SCRIPT, ADAPTER: tools / ADAPTER}
    artifacts.update({f"worker-runtime/{path.relative_to(runtime).as_posix()}": path for path in paths})
    hashes = {}
    for name, original in sorted(artifacts.items()):
        path = root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(original, path)
        hashes[name] = digest(path.read_bytes())
    write_once(root / PLAN, plan | {"sourceDirectory": str(source.resolve(strict=True)),
               "dotnet": str(dotnet.resolve(strict=True)), "dotnetSha256": digest(dotnet.read_bytes()),
               "artifacts": hashes})
    plan_hash = digest((root / PLAN).read_bytes())
    checked = Deployment(root, plan_hash)
    checked.require_unused()
    write_once(root / "deployment-verification.json", {"status": "Prepared_NotStarted", "taskRegistered": False,
               "planSha256": plan_hash, "operatingDate": plan["operatingDate"], "cutoffUtc": checked.cutoff.isoformat(),
               "artifactHashes": hashes, "freshAnchor": None, **SAFETY})
    return plan_hash


def main():
    parser = argparse.ArgumentParser()
    for name in ("plan", "destination", "source", "dotnet", "runtime"):
        parser.add_argument("--" + name, required=True, type=Path)
    args = parser.parse_args()
    plan = json.loads(args.plan.read_bytes())
    if plan.get("environment") != "development":
        parser.error("This command only stages an inactive Development plan.")
    print(stage(args.destination.resolve(), args.source, args.dotnet, args.runtime.resolve(strict=True), plan))


if __name__ == "__main__":
    main()
