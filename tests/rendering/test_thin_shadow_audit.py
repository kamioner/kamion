import struct

import numpy as np
import pytest

from tools.rendering.thin_shadow_audit import accessor


POSITIONS = ((1, 2, 3), (4, 5, 6))
STRIDED = struct.pack("<7f", 1, 2, 3, 900, 4, 5, 6)
PACKED = struct.pack("<6f", 1, 2, 3, 4, 5, 6)


def position_layout(view, *, offset=0):
    return {
        "bufferViews": [view],
        "accessors": [{
            "bufferView": 0,
            "byteOffset": offset,
            "componentType": 5126,
            "type": "VEC3",
            "count": 2,
        }],
    }


def test_strided_positions_end_with_last_value():
    layout = position_layout({"byteStride": 16, "byteLength": len(STRIDED)})

    positions = accessor(layout, STRIDED, 0)

    np.testing.assert_array_equal(positions, POSITIONS)
    assert positions.dtype == np.float64


def test_packed_positions():
    layout = position_layout({"byteLength": len(PACKED)})

    np.testing.assert_array_equal(accessor(layout, PACKED, 0), POSITIONS)


@pytest.mark.parametrize(
    "data, view_length",
    [(STRIDED[:-1], 28), (STRIDED + b"\x00" * 4, 27)],
    ids=["short-bin", "short-view"],
)
def test_strided_positions_reject_truncation(data, view_length):
    layout = position_layout({"byteStride": 16, "byteLength": view_length})

    with pytest.raises(ValueError):
        accessor(layout, data, 0)


def test_strided_positions_combine_view_and_accessor_offsets():
    prefix = b"\x00" * 4
    layout = position_layout(
        {"byteOffset": 4, "byteStride": 16, "byteLength": len(prefix + STRIDED)},
        offset=4,
    )

    np.testing.assert_array_equal(accessor(layout, prefix + prefix + STRIDED, 0), POSITIONS)
