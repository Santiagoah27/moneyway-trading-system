"""One compile window, one local Demo run. The worker starts only after the sealed JFX checks."""
import json
import os
from pathlib import Path
import subprocess
import sys
import time
import custody as c
import monitor as m
from control import STATION as ST


def launch(pin):
    home = Path(os.environ["LOCALAPPDATA"]) / "Programs/JForex4"
    c.check(Path(__file__).resolve().parent == ST, "Wrong station")
    c.directory(ST)
    mailbox = home / "Strategies/files" / c.MAILBOX
    c.directory(mailbox.parent)
    binary = ST / "NQDirectionV2.jfx"
    for p in (mailbox, binary, ST/"quarantine", ST/"release_pin.py", ST/"release.json"):
        c.check(not os.path.lexists(p), "Station used")

    def validate():
        raw = c.read(ST/"manifest.json")
        c.check(c.digest(raw) == pin, "Changed manifest")
        obj = json.loads(raw)
        for name, h in obj["station"].items():
            c.check(c.digest(c.read(ST/name)) == h, name)
        for name, h in obj["librarySha256"].items():
            c.check(c.digest(c.read(home/"libs/demo/4.9.16"/name)) == h, "Library drift")
        c.check(len(c.schedule(ST/"proposed-blocks.tsv")) == obj["calls"] == 204, "Budget")
        return obj["approval"]

    approval = validate()
    proc = m.identity(home)
    try:
        v = m.resources(proc)
        m.guard(v, True)
        print("WAIT_COMPILE", v, flush=True)
        end = time.monotonic()+1200
        while not binary.is_file():
            c.check(time.monotonic() < end, "Compilation window expired")
            m.resources(proc, v[3])
            time.sleep(.25)
        time.sleep(.5)
        data = c.read(binary)
        size = int.from_bytes(data[60:64], "big")
        c.check(binary.stat().st_mtime_ns >= (ST/"NQDirectionV2.java").stat().st_mtime_ns
                and data[:4] == bytes([0, 0, 0, 3]) and data[64:64+size] == b"NQDirectionV2"
                and int.from_bytes(data[64+size:68+size], "big") == len(data)-72-size
                and data[-4:] == bytes(4), "JFX envelope")
        validate()
        reserve = m.resources(proc, v[3])
        m.guard(reserve, True)
        release = dict(approval=approval, manifest=pin, plan=c.PLAN, localDemoOnly=True,
                       functionalCustody=True, humanCustodian=False, limitsVerified=True,
                       calls=204, initial=reserve, jfx=c.digest(data), atMs=c.now())
        binding = c.report(ST/"release.json", release)
        c.write(ST/"release_pin.py", ('RELEASE_SHA256 = "'+binding+'"\n').encode())
        print("JFX_BOUND", binding, reserve, flush=True)
        subprocess.run([sys.executable, "-B", "-u", str(ST/"monitor.py")], check=True)
    finally:
        m.ctypes.windll.kernel32.CloseHandle(proc)


if __name__ == "__main__":
    launch(sys.argv[1])
