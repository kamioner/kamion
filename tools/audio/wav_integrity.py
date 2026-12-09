"""Check RIFF/WAVE chunk bounds and integer PCM frame alignment."""

from __future__ import annotations

import os
import struct
from pathlib import Path


# Little-endian KSDATAFORMAT_SUBTYPE_PCM for WAVE_FORMAT_EXTENSIBLE.
WAV_PCM_SUBFORMAT = bytes.fromhex("01000000 0000 1000 8000 00aa00389b71")


def wav_integrity_error(path: Path) -> str | None:
    with path.open("rb") as stream:
        header = stream.read(12)
        if len(header) < 12:
            if b"RIFF".startswith(header) or (
                header.startswith(b"RIFF") and b"WAVE".startswith(header[8:])
            ):
                return f"RIFF/WAVE header requires 12 bytes, found {len(header)} bytes"
            return None
        if header[:4] != b"RIFF" or header[8:] != b"WAVE":
            return None

        file_size = os.fstat(stream.fileno()).st_size
        riff_end = struct.unpack_from("<I", header, 4)[0] + 8
        errors = []
        if riff_end > file_size:
            errors.append(f"RIFF declares {riff_end} bytes including its header, file has {file_size} bytes")

        # Walk chunk headers and read only the fixed portion of the format chunk.
        # Odd-sized chunks are followed by a pad byte outside their declared size.
        chunk_offset = 12
        riff_available = min(riff_end, file_size)
        pcm_frame_size = None
        found_data = False
        while chunk_offset + 8 <= riff_available:
            stream.seek(chunk_offset)
            chunk_id, size = struct.unpack("<4sI", stream.read(8))
            payload = chunk_offset + 8
            available = riff_available - payload
            if size > available:
                label = chunk_id.decode("ascii", errors="backslashreplace")
                errors.append(f"{label} chunk declares {size} bytes, {available} bytes available in RIFF")
                break
            if not found_data and chunk_id == b"fmt " and size >= 16:
                fmt = stream.read(min(size, 40))
                format_tag, channels, _, _, block_align, bits = struct.unpack_from("<HHIIHH", fmt)
                if format_tag == 1 or (format_tag == 0xFFFE and fmt[24:40] == WAV_PCM_SUBFORMAT):
                    # In extensible PCM, wBitsPerSample is the container width.
                    expected_size = channels * ((bits + 7) // 8)
                    if not expected_size or block_align != expected_size:
                        errors.append(
                            f"fmt chunk declares a PCM frame size of {block_align} bytes, "
                            f"expected {expected_size} bytes for {channels} channels at {bits} bits"
                        )
                    else:
                        pcm_frame_size = expected_size
            elif not found_data and chunk_id == b"data":
                found_data = True
                if pcm_frame_size and size % pcm_frame_size:
                    errors.append(
                        f"data chunk declares {size} bytes, not a multiple of PCM frame size {pcm_frame_size} bytes"
                    )
            if size % 2 and size == available:
                label = chunk_id.decode("ascii", errors="backslashreplace")
                errors.append(f"{label} chunk declares {size} bytes and requires a pad byte within RIFF")
                break
            chunk_offset = payload + size + size % 2
        else:
            if chunk_offset < riff_available:
                errors.append(
                    f"RIFF chunk header requires 8 bytes, {riff_available - chunk_offset} bytes available "
                    f"at offset {chunk_offset}"
                )
            elif not found_data and not errors:
                errors.append("RIFF/WAVE has no complete data chunk header")
        return " | ".join(errors) if errors else None
