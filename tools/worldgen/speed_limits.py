"""Unconditional directional speed tags in OSM way order."""

import re

DIRECTIONAL_SPEED_TAGS = ("maxspeed:forward", "maxspeed:backward")


def directional_speed(attrs, forward):
    """Return a positive whole km/h limit representable in KRTG, or None for scalar fallback."""
    tag = DIRECTIONAL_SPEED_TAGS[0 if forward else 1]
    attr = attrs.get(tag) or {}
    if attr.get("src") != "osm":
        return None
    match = re.fullmatch(r"([0-9]{1,3})(?: km/h)?", str(attr.get("v")).strip())
    if match:
        speed = int(match[1])
        if 0 < speed <= 255:
            return speed
    return None
