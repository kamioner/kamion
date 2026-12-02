"""s25: pure-Python stand-in for uuid_utils (its native _uuid_utils.pyd is blocked by Smart App Control).
Python 3.14 provides uuid7/uuid8 in the standard library; the rest is re-exported from uuid."""
from uuid import *  # noqa: F401,F403
from uuid import UUID, uuid1, uuid3, uuid4, uuid5, uuid7, uuid8, NAMESPACE_DNS, NAMESPACE_URL, NAMESPACE_OID, NAMESPACE_X500  # noqa: F401
