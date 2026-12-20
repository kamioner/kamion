import pytest

from tools.worldgen.ktl.schema import Header, Section, decode, encode


def test_ktl2_roundtrip_and_crc():
    header = Header(1, 2, 3, -100, 200, -30, 42, bytes(32), b"a" * 32, b"b" * 32)
    sections = [Section(7, 2, 3, b"abc" * 100), Section(1, 1, 1, b"xyz")]
    blob = encode(header, sections)
    assert blob.startswith(b"KTL2")
    assert blob == encode(header, reversed(sections))
    decoded, blocks = decode(blob)
    assert decoded == header
    assert blocks == {s.type_id: (s.version, s.count, s.data) for s in sections}
    with pytest.raises(ValueError, match="CRC32"):
        decode(blob[:-1] + bytes([blob[-1] ^ 1]))
