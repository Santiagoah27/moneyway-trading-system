"""Pinned trust material. Only the dated supervisor may supply a live exchange."""
import http.client
import json
import os
from pathlib import Path
import subprocess

from . import timestamp, campaign
from reduced_buy_v1.inference import digest, require

OPENSSL = Path("C:/Program Files/Git/usr/bin/openssl.exe")
BINARY = "e7c10875d990b320a6000653b3a8c12f5aa06442c1937a246d2daeb342b7c9c5"
ROOT = "2151b61137ffa86bf664691ba67e7da0b19f98c758e3d228d5d8ebf27e044438"
SIGNER = "8bfb0305bb64e2571ca507552ef3245cb1c2fee8728e0ff8689225081ea13467"
PROOF = "ca55423214f11b19875ae6c02eebc7f34737a8d0a8cc1f4d4aaf889f92043025"


def trust(folder):
    certs = timestamp.Trust(OPENSSL, BINARY, (folder/"cacert.pem").read_bytes(), ROOT,
                            (folder/"tsa.crt").read_bytes(), SIGNER)
    certs.check()
    raw = (folder/"inert-verified.json").read_bytes()
    require(digest(raw) == PROOF, "Inert test")
    proof = json.loads(raw)
    args = [(folder/("inert."+ext)).read_bytes() for ext in ("bin", "tsq", "tsr")]
    require(digest(args[1]) == proof["query"] and digest(args[2]) == proof["response"]
            and list(timestamp.verify(certs, *args)) == proof["signed"], "Inert replay")
    # Pinned CRL signed by the issuer. Each preflight checks currency and revocation.
    def run(*args):
        return subprocess.run([str(OPENSSL), *args], cwd=folder, timeout=5, check=True,
                              capture_output=True, env=dict(os.environ, LC_ALL="C", OPENSSL_CONF=""))
    require(digest((folder/"root_ca.crl").read_bytes()) == proof["crl"], "CRL drift")
    crl = run("crl", "-inform", "DER", "-in", "root_ca.crl", "-verify", "-CAfile", "cacert.pem")
    require(b"verify OK" in crl.stderr and crl.stdout == (folder/"revocations.pem").read_bytes(),
            "Unverified CRL")
    run("verify", "-purpose", "timestampsign", "-CAfile", "cacert.pem", "-crl_check",
        "-CRLfile", "revocations.pem", "tsa.crt")
    return certs


class Exchange:
    """One nonce-bound request. No redirect, retry, proxy, or fallback."""
    def __init__(self, stream):
        self.stream = stream
        self.used = False

    def __call__(self, query):
        require(not self.used and isinstance(query, bytes) and 0 < len(query) <= 2048,
                "Invalid attempt")
        self.used = True
        s = self.stream
        campaign.admission(s.health())
        require(s.plan.entry-60000 <= s.now() < s.plan.entry, "Witness deadline")
        with (s.path/"sent.tsq").open("xb") as handle:
            handle.write(query)
            handle.flush()
            os.fsync(handle.fileno())
        connection = http.client.HTTPSConnection("freetsa.org", timeout=8)
        try:
            connection.connect()
            campaign.admission(s.health())
            require(s.plan.entry-60000 <= s.now() < s.plan.entry, "Witness timeout")
            connection.request("POST", "/tsr", body=query, headers={
                "Content-Type": "application/timestamp-query",
                "Accept": "application/timestamp-reply", "Connection": "close"})
            reply = connection.getresponse()
            raw = reply.read(65537)
            with (s.path/"received.tsr").open("xb") as handle:
                handle.write(raw)
                handle.flush()
                os.fsync(handle.fileno())
            require(reply.status == 200 and 0 < len(raw) <= 65536 and
                    reply.getheader("Content-Type", "").split(";")[0].lower()
                    == "application/timestamp-reply", "TSA transport")
            return raw
        except http.client.HTTPException as error:
            raise OSError("TSA connection") from error
        finally:
            connection.close()
