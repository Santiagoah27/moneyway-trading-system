"""Manual after-close archival under the custodian identity. No feed or timestamp transport."""
from datetime import datetime, timezone
import json

from . import custody_c1 as c1, flight
from .campaign import verify_package
from reduced_buy_v1.inference import MINUTE, require


def archive(day, previous_index_pin, grant_pin, terminal):
    """An absent day uses two None values. Never infer absence from an incomplete attempt."""
    c1.role("MoneyWayOwner")
    plans = verify_package(flight.PACKAGE)
    require(tuple(plans) == c1.DATES and day in plans, "Scope")
    now = datetime.now(timezone.utc)
    require(now.timestamp()*1000 >= plans[day].last+MINUTE, "Before close")
    n = c1.DATES.index(day)
    for path in (c1.ROOT, c1.VAULT, c1.INDEX):
        require(c1.owner(c1.direct(path)) == c1.sid("MoneyWayOwner"), "Custody owner")
    before = c1.read(c1.INDEX/f"{n:03}.json")
    require(c1.sha(before) == previous_index_pin, "External pin")
    index = json.loads(before)
    require(list(index) == list(c1.DATES[:n]), "Prior days")
    previous = next((index[d]["terminal"] for d in reversed(index) if index[d]), c1.ZERO)
    roots = c1.PRIMARY, c1.MIRROR
    if terminal is None:
        require(grant_pin is None and n > 0, "Missing first launch or incomplete grant")
        for root in roots:
            folder = c1.direct(c1.direct(root)/c1.MODEL)
            require(day not in {entry.name for entry in folder.iterdir()}, "Existing attempt")
        index[day] = None
    else:
        payload = c1.inspect_pair(roots, day, previous, terminal)
        start = json.loads(payload["start.json"])["body"]
        require(start["grant"] == grant_pin and start["package"] == flight.PACKAGE,
                "Unapproved journal")
        c1.restore(c1.VAULT/day, payload)
        index[day] = dict(grant=grant_pin, terminal=terminal, interrupted="ledger.json" not in payload)
    raw = c1.dump(index)
    entry = dict(at=c1.stamp(), day=day, custodian="MoneyWayOwner", previousIndex=previous_index_pin,
                 index=c1.sha(raw), action="Archive", disclosure=False, seal=index[day])
    c1.write(c1.VAULT/(day+"-archive.json"), c1.dump(entry))
    c1.write(c1.INDEX/f"{n+1:03}.json", raw)
    return entry["index"]
