"""Offline RFC 3161 request and verification. Transport is deliberately external."""
from dataclasses import dataclass
from datetime import datetime, timezone
import hashlib
import os
from pathlib import Path
import re
import subprocess
import tempfile

from reduced_buy_v1.inference import require, digest


@dataclass(frozen=True)
class Trust:
    openssl: Path
    binary_pin: str
    root: bytes
    root_pin: str
    signer: bytes
    signer_pin: str

    def check(self):
        require(self.openssl.is_absolute() and digest(self.openssl.read_bytes()) == self.binary_pin
                and digest(self.root) == self.root_pin and digest(self.signer) == self.signer_pin,
                "Trust material")


def _run(trust, folder, *args):
    result = subprocess.run([str(trust.openssl), "ts", *args], cwd=folder,
                            capture_output=True, timeout=5, check=False,
                            env=dict(os.environ, LC_ALL="C", OPENSSL_CONF=""))
    require(result.returncode == 0, "RFC3161 verification")
    return result.stdout


def bounds(raw):
    """Use the full printed time cell and signed accuracy. Reject unknown formats."""
    text = raw.decode("ascii").replace("\r\n", "\n")
    timestamp = re.search(r"^Time stamp: (.+?) GMT$", text, re.M)
    require(timestamp and re.search(
        r"^Accuracy: unspecified seconds, 0x0?1[Ff]4 millis, unspecified micros$", text, re.M),
        "Missing time or accuracy")
    month, day, clock, year = timestamp[1].split()
    whole, _, frac = clock.partition(".")
    require(not frac or (frac.isdigit() and len(frac) <= 6), "Timestamp fraction")
    # OpenSSL always prints English month names in the C locale.
    h, m, s = map(int, whole.split(":"))
    month = "Jan Feb Mar Apr May Jun Jul Aug Sep Oct Nov Dec".split().index(month) + 1
    dt = datetime(int(year), month, int(day), h, m, s, tzinfo=timezone.utc)
    ms = int(dt.timestamp()) * 1000 + int((frac + "000")[:3])
    return ms - 500, ms + 500 + 10**max(0, 3-len(frac))


def request(trust, commitment):
    trust.check()
    with tempfile.TemporaryDirectory() as folder:
        return _run(trust, folder, "-query", "-sha512", "-digest",
                    hashlib.sha512(commitment).hexdigest())


def verify(trust, commitment, query, response):
    """Validate nonce, chain, imprint and signed time. No ambient CA store or online lookup."""
    trust.check()
    require(0 < len(query) <= 2048 and 0 < len(response) <= 65536, "Token size")
    with tempfile.TemporaryDirectory() as folder:
        for name, data in (("ca.pem", trust.root), ("tsa.pem", trust.signer),
                           ("q", query), ("r", response), ("commitment", commitment)):
            (Path(folder) / name).write_bytes(data)
        q = _run(trust, folder, "-query", "-in", "q", "-text")
        require(b"Hash Algorithm: sha512" in q and b"Nonce: 0x" in q, "Missing nonce or digest")
        for mode, name in (("-queryfile", "q"), ("-data", "commitment")):
            _run(trust, folder, "-verify", "-in", "r", mode, name,
                 "-CAfile", "ca.pem", "-untrusted", "tsa.pem")
        return bounds(_run(trust, folder, "-reply", "-in", "r", "-text"))
