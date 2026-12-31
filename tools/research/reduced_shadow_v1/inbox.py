"""Dated template and guarded reader interface. No platform launch or real heartbeat."""
from pathlib import Path

from reduced_buy_v1.inference import MINUTE, Unavailable, require
from .campaign import admission, decode, plans


def render(day, index=None):
    p = (plans() if index is None else index)[day]
    template = Path(__file__).with_name("ReducedShadow.java.in").read_text(encoding="utf8")
    return (template.replace("@OPEN@", str(p.start)).replace("@LAST@", str(p.last))
            .replace("@HISTORY@", ", ".join(str(t)+"L" for t in p.history)))


class Inbox:
    """A supervisor supplies the clock, guard telemetry and permission pulse."""
    def __init__(self, day, parent, supervisor):
        require(supervisor.synthetic is True, "Synthetic inbox only")
        self.plan = plans()[day]
        self.path = parent / f"MWReduced-{self.plan.start}"
        self.supervisor = supervisor
        self.synthetic = supervisor.synthetic
        self.requested = set()
        self.now = supervisor.now
        self.health = supervisor.health
        self.suspended = supervisor.suspended

    def receive(self, t, deadline):
        p = self.plan
        require(t in p.history + p.opening + (p.entry, p.last) and t not in self.requested,
                "Duplicate or unauthorized minute")
        self.requested.add(t)
        f = self.path / f"{t}.pair"
        last = self.now()
        while last < deadline:
            admission(self.health())
            if (self.path / "halt").exists():
                raise Unavailable("Interrupted")
            self.supervisor.pulse()
            if f.is_file():
                require(not f.is_symlink() and f.stat().st_size <= 1024, "Invalid file")
                raw = f.read_bytes()
                if raw.endswith(b"\n"):
                    require((self.path / "start").read_bytes().strip() == b"USATECH.IDX/USD",
                            "Unexpected instrument")
                    pair = decode(raw, t)
                    if t in p.history:
                        for bar in pair:
                            issued = self.path / f"{t}.{bar.side}.request"
                            require(not issued.is_symlink() and issued.stat().st_size <= 32 and
                                    p.start-30*MINUTE <= int(issued.read_bytes()) <= bar.received_ms,
                                    "Context request")
                    return pair
            self.supervisor.wait()
            current = self.now()
            require(current > last, "Stalled or reversed clock")
            last = current
        raise Unavailable("Timeout")
