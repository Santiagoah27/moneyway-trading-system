"""Windows custody monitor. This preparation deliberately has no pinned production release."""
import ctypes
from ctypes import wintypes as W
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys

from custody import APPROVAL, MAILBOX, PLAN, Custody, Reference, check, digest, directory, read, schedule
from release_pin import RELEASE_SHA256

STATION = Path("C:/MoneyWay/session/nq-raw-archive-v1-766daee3")
VAULT = STATION.parent / "nq-discovery-v2-b6882801/sealed-qualification-v2"


class Perf(ctypes.Structure):
    _fields_ = [("cb", W.DWORD)] + [(n, ctypes.c_size_t) for n in
        ("used", "limit", "peak", "ram", "avail", "cache", "kernel", "paged", "nonpaged", "page")
    ] + [(n, W.DWORD) for n in ("handles", "processes", "threads")]


class Mem(ctypes.Structure):
    _fields_ = [("cb", W.DWORD), ("faults", W.DWORD)] + [(n, ctypes.c_size_t) for n in
        ("peak", "ws", "a", "b", "c", "d", "e", "f", "private")]


def guard(values, first=False, baseline=None):
    limits = (16, 3.5, 6.5) if first else (10, 3, 6)
    check(all(x >= y*2**30 for x, y in zip(values[:3], limits, strict=True)), "Resource reserve")
    if baseline is not None:
        check(values[3] - baseline <= 512*2**20, "Private growth")


def resources(proc=None, baseline=None):
    info = Perf()
    api = ctypes.windll.psapi
    check(api.GetPerformanceInfo(ctypes.byref(info), ctypes.sizeof(info)), "Resource counters")
    mm = Mem()
    if proc is not None:
        check(ctypes.windll.kernel32.WaitForSingleObject(proc, 0) == 258, "JForex exited")
        check(api.GetProcessMemoryInfo(proc, ctypes.byref(mm), ctypes.sizeof(mm)), "Process counters")
    v = [shutil.disk_usage("C:/").free, info.avail*info.page,
         (info.limit-info.used)*info.page, mm.private]
    guard(v, baseline=baseline)
    return v


def identity(home):
    ps = Path(os.environ["SystemRoot"]) / "System32/WindowsPowerShell/v1.0/powershell.exe"
    pids = subprocess.check_output([str(ps), "-NoProfile", "-NonInteractive", "-Command",
        "Get-Process -Name JForex4 -ErrorAction Stop | Select-Object -ExpandProperty Id"], text=True).split()
    check(len(pids) == 1 and pids[0].isdigit(), "Expected one JForex4")
    kernel = ctypes.windll.kernel32
    kernel.OpenProcess.restype = W.HANDLE
    handle = W.HANDLE(kernel.OpenProcess(0x101000, 0, int(pids[0])))
    check(handle, "Process handle")
    name = ctypes.create_unicode_buffer(32768)
    check(kernel.QueryFullProcessImageNameW(handle, 0, name, ctypes.byref(W.DWORD(len(name))))
          and Path(name.value) == home / "JForex4.exe", "JForex identity")
    return handle


def release(home):
    check(RELEASE_SHA256 is not None, "BLOCKED: retention and acquisition release not pinned")
    directory(STATION)
    check(Path(__file__).resolve().parent == STATION, "Station")
    raw = read(STATION / "release.json")
    check(digest(raw) == RELEASE_SHA256, "Release digest")
    auth = json.loads(raw)
    check(auth["contract"] == APPROVAL and auth["plan"] == PLAN and auth["calls"] == 122
          and auth["approvedBy"] == "Santiago" and auth["scope"] == "PrivateRawCustodyOnly"
          and auth["demoLocalOnly"] is True and auth["exclusionsChecked"] is True
          and auth["retentionVerified"] is True and auth["providerLimitsChecked"] is True
          and auth["acquisitionApproved"] is True, "Authorization")
    for name in ("retention", "owner", "manifest"):
        evidence = read(STATION / (name + ".json"))
        check(evidence and digest(evidence) == auth[name + "Sha256"], "Evidence digest")
    manifest = json.loads(read(STATION / "manifest.json"))
    check(manifest["contract"] == APPROVAL and manifest["plan"] == PLAN, "Binding")
    check(manifest["rawArchive"]["maxCalls"] == 122 and manifest["rawArchive"]["maxRows"] == 3154680
          and manifest["rawArchive"]["retries"] == 0, "Budget")
    for file in ("custody.py", "monitor.py", "NQRawArchiveV1.java", "proposed-blocks.tsv"):
        check(digest(read(STATION / file)) == manifest["stationSha256"][file], "Station changed")
    libraries = manifest["librarySha256"]
    check(len(libraries) == 3, "Library inventory")
    for file, h in libraries.items():
        check(re.fullmatch(r"[\w.-]+\.jar", file) and
              digest(read(home / "libs/demo/4.9.16" / file)) == h, "Library drift")
    check(digest(read(STATION / "NQRawArchiveV1.jfx")) == auth["compiledJfxSha256"], "JFX drift")


def main():
    import msvcrt

    home = Path(os.environ["LOCALAPPDATA"]) / "Programs/JForex4"
    release(home)
    check(len(sys.argv) == 1 and home.drive.lower() == "c:", "Unexpected invocation or volume")
    box, root = home / "Strategies/files" / MAILBOX, STATION / "quarantine"
    directory(box.parent)
    proc = identity(home)
    try:
        initial = resources(proc)
        guard(initial, True)
        with (STATION / "monitor.lock").open("a+b") as lock:
            msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1)
            for path in (box, root):
                path.mkdir(exist_ok=True)
                directory(path)

            def sample():
                return resources(proc, initial[3])

            def preflight(first):
                directory(box)
                directory(root)
                release(home)
                guard(sample(), first)

            reader = Custody(box, root, schedule(STATION / "proposed-blocks.tsv"),
                             Reference(VAULT), sample, RELEASE_SHA256)
            reader.supervise(preflight)
            print("Complete: quarantined only")
    finally:
        ctypes.windll.kernel32.CloseHandle(proc)


if __name__ == "__main__":
    main()
