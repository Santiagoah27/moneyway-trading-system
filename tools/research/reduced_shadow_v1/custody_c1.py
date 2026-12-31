"""C1. Local Windows custody, same physical disk. No market, network or start capability."""
import ctypes
from ctypes import wintypes as w
import datetime
import hashlib
import json
import os
from pathlib import Path
import sys
import time

PIN = "5213d48e6242e4937826ce0fe5a3f720988e5aebf42096ca241afef4650ae654"
CAMPAIGN = "MW-REDUCED-SHADOW-202701-V1"
MODEL = "EXP-NQ-REDUCED-BUY-ONLY-202512-V1"
DATES = tuple(f"2027-01-{d:02}" for d in (4,5,6,7,8,11,12,13,14,15,19,20,21,22,25,26,27,28,29))
ROOT = Path("C:/ProgramData/MoneyWay-Shadow-202701")
PRIMARY = Path("C:/Users/Santi/AppData/Local/MoneyWay-Shadow-202701/custody")
MIRROR, VAULT, INDEX = (ROOT/n for n in ("mirror", "vault", "index"))
DRILL = "synthetic-C1"
ORDER = ("start", "prediction", "receipt", "anchor", "accepted", "incident", "entry", "exit", "ledger")
ZERO = "0"*64


def check(value, message):
    if not value:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def dump(obj):
    return (json.dumps(obj, sort_keys=True, separators=(",", ":"), allow_nan=False)+"\n").encode()


def direct(path):
    check(not getattr(path.stat(), "st_file_attributes", 0) & 1024 and not path.is_symlink(),
          "Reparse point")
    return path


def read(file):
    check(direct(file).is_file() and file.stat().st_nlink == 1 and file.stat().st_size < 1048576,
          "Unexpected evidence file")
    return file.read_bytes()


def write(file, raw):
    with file.open("xb") as out:
        out.write(raw)
        out.flush()
        os.fsync(out.fileno())
    check(read(file) == raw, "Readback")


def stamp():
    return datetime.datetime.now(datetime.timezone.utc).isoformat()


def role(name):
    check(os.name == "nt" and os.getlogin().lower() == name.lower()
          and not ctypes.windll.shell32.IsUserAnAdmin(), "Wrong or elevated Windows session")
    # GetUserNameW and LookupAccountNameW must both resolve to the local account.
    size = w.DWORD(256)
    buf = ctypes.create_unicode_buffer(size.value)
    check(ctypes.windll.advapi32.GetUserNameW(buf, ctypes.byref(size))
          and buf.value.lower() == name.lower() and os.environ["USERDOMAIN"].lower()
          == os.environ["COMPUTERNAME"].lower(), "Local identity")


def sid(account):
    api = ctypes.windll.advapi32
    raw, domain = ctypes.create_string_buffer(256), ctypes.create_unicode_buffer(256)
    n, m, kind = w.DWORD(256), w.DWORD(256), w.DWORD()
    check(api.LookupAccountNameW(None, os.environ["COMPUTERNAME"]+"\\"+account, raw,
          ctypes.byref(n), domain, ctypes.byref(m), ctypes.byref(kind)) and kind.value == 1,
          "Local account missing")
    return sid_text(raw)


def sid_text(raw):
    out = w.LPWSTR()
    check(ctypes.windll.advapi32.ConvertSidToStringSidW(raw, ctypes.byref(out)), "Account SID")
    try:
        return out.value
    finally:
        ctypes.windll.kernel32.LocalFree(out)


def owner(path):
    who, descriptor = ctypes.c_void_p(), ctypes.c_void_p()
    result = ctypes.windll.advapi32.GetNamedSecurityInfoW(
        str(path), 1, 1, ctypes.byref(who), None, None, None, ctypes.byref(descriptor))
    check(result == 0, "Owner read")
    try:
        return sid_text(who)
    finally:
        ctypes.windll.kernel32.LocalFree(descriptor)


def secured(path, access):
    """Create with a protected DACL in one call. Never adopt a preexisting directory."""
    check(path in (ROOT, VAULT, MIRROR, INDEX), "Directory perimeter")
    direct(path.parent)
    descriptor = ctypes.c_void_p()
    dacl = ("D:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)(A;OICI;FA;;;" + sid("MoneyWayOwner") + ")"
            + access.replace("CAPTURE", sid("Santi")))
    check(ctypes.windll.advapi32.ConvertStringSecurityDescriptorToSecurityDescriptorW(
        dacl, 1, ctypes.byref(descriptor), None), "DACL")
    class Attributes(ctypes.Structure):
        _fields_ = [("length", w.DWORD), ("descriptor", ctypes.c_void_p), ("inherit", w.BOOL)]
    attrs = Attributes(ctypes.sizeof(Attributes), descriptor, False)
    try:
        if not ctypes.windll.kernel32.CreateDirectoryW(str(path), ctypes.byref(attrs)):
            raise ctypes.WinError()
    finally:
        ctypes.windll.kernel32.LocalFree(descriptor)
    check(owner(direct(path)) == sid("MoneyWayOwner"), "Directory owner")


def denied(path, masks):
    """OPEN_EXISTING without writes, including delete/rename and DACL capabilities."""
    api = ctypes.WinDLL("kernel32", use_last_error=True)
    api.CreateFileW.restype = ctypes.c_void_p
    for mask in masks:
        handle = api.CreateFileW(str(path), mask, 7, None, 3, 0x02000000, None)
        error = ctypes.get_last_error()
        if handle != ctypes.c_void_p(-1).value:
            api.CloseHandle(ctypes.c_void_p(handle))
            raise ValueError(f"Unexpected access {mask} on {path.name}")
        check(error == 5, "Indeterminate access")


def monitor_rights(index):
    role("Santi")
    check(index.parent == INDEX and index.name in {"000.json", "restore.json",
          *(f"{i:03}.json" for i in range(1,20))}, "Index path")
    identity = sid("MoneyWayOwner")
    change = (0x10000, 0x40000, 0x80000)  # DELETE, WRITE_DAC, WRITE_OWNER
    data = (2, 4, 16, 256)  # overwrite/create, append/add directory, EA, attributes
    for parent in (ROOT.parent.parent, ROOT.parent):
        denied(direct(parent), change + (64,))
    for path in (ROOT, MIRROR, VAULT, INDEX, index):
        check(owner(direct(path)) == identity, "Untrusted custody owner")
        denied(path, change + ((64,) if path != index else ()) + (() if path == MIRROR else data))
    check(read(index), "Unreadable index")


def directory_chain(base, day):
    return direct(direct(direct(base)/MODEL)/day)


def inspect_pair(roots, day, previous, terminal, synthetic=False):
    paths = [directory_chain(root, day) for root in roots]
    names = {f.name for f in paths[0].iterdir()}
    check(names and names == {f.name for f in paths[1].iterdir()}
          and names <= {e+".json" for e in ORDER}, "Different or unexpected evidence")
    payload = {}
    for event in ORDER:
        name = event+".json"
        if name not in names:
            continue
        raw = read(paths[0]/name)
        check(raw == read(paths[1]/name), "Custody mismatch")
        item = json.loads(raw)
        check(item["previous"] == previous and item["day"] == day and item["event"] == event,
              "Journal chain")
        if event == "start":
            check(item["body"]["mode"] == ("SyntheticOnly" if synthetic else "SupervisedShadow"),
                  "Mode mismatch")
        payload[name] = raw
        previous = sha(raw)
    check("start.json" in names and previous == terminal, "Terminal mismatch")
    return payload


def restore(target, payload):
    target.mkdir(exist_ok=False)
    for name, raw in payload.items():
        write(target/name, raw)


def setup():
    role("MoneyWayOwner")
    secured(ROOT, "(A;;FRFX;;;CAPTURE)")
    secured(VAULT, "(A;;FRFX;;;CAPTURE)")
    secured(MIRROR, "(A;;0x1200ad;;;CAPTURE)(A;OICIIO;FRFWFX;;;CAPTURE)")
    secured(INDEX, "(A;OICI;FRFX;;;CAPTURE)")
    write(INDEX/"000.json", dump({}))
    print("Indice protegido. Esperando solo el ensayo local de captura.", flush=True)
    until = time.monotonic()+300
    while not (MIRROR/DRILL/"completed.json").is_file():
        check(time.monotonic() < until, "Missing synthetic evidence")
        time.sleep(.5)
    complete = json.loads(read(direct(MIRROR/DRILL)/"completed.json"))
    terminal = complete["terminal"]
    roots = PRIMARY/DRILL, MIRROR/DRILL
    payload = inspect_pair(roots, DATES[0], ZERO, terminal, True)
    check("ledger.json" in payload, "Incomplete drill")
    restore(VAULT/DRILL, payload)
    for name, source in (("primary", roots[0]), ("mirror", roots[1])):
        folder = directory_chain(source, DATES[0])
        restore(VAULT/("restore-"+name), {k: read(folder/k) for k in payload})
        for k, raw in payload.items():
            check(read(VAULT/("restore-"+name)/k) == raw, "Restore mismatch")
    record = dict(campaign=CAMPAIGN, amendment=PIN, physicalIndependence=False,
                  role="MoneyWayOwner", action="SyntheticRestore", at=stamp(), terminal=terminal,
                  files={name:sha(raw) for name,raw in payload.items()}, sources=["primary","mirror"],
                  activation=False, index=sha(read(INDEX/"000.json")))
    write(VAULT/"setup-access.json", dump(record))
    write(INDEX/"restore.json", dump(record))
    print("C1 VERIFICADO. Sin activacion.", sha(dump(record)), flush=True)


if __name__ == "__main__":
    check(sys.argv[1:] == ["setup"], "Expected setup only")
    setup()
