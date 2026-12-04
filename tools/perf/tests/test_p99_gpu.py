import pytest

import p99_gpu


HEADER = "frame,t_s,frame_ms,cpu_main_ms,gpu_ms\n"
WARMUP = "1,0,16,5,99\n2,24.9,100,99,99\n"


@pytest.mark.parametrize(
    ("gpu_ms", "gpu_summary", "spike_summary"),
    [
        ((0, 0, 0), "0/3 samples (no GPU timing)", "0/2 gpu0 2"),
        (
            (34, 0, 20),
            "2/3 samples p50 27.00 ms p90 32.60 ms p95 33.30 ms"
            " >33.3 ms: 50.0% >34 ms: 0.0%",
            "1/2 gpu0 0",
        ),
        (
            (34, 40, 20),
            "3/3 samples p50 34.00 ms p90 38.80 ms p95 39.40 ms"
            " >33.3 ms: 66.7% >34 ms: 33.3%",
            "1/2 gpu0 0",
        ),
    ],
)
def test_gpu_coverage_keeps_cpu_and_spike_metrics(tmp_path, capsys, gpu_ms, gpu_summary, spike_summary):
    path = tmp_path / "frametimes.csv"
    path.write_text(
        HEADER + WARMUP + f"3,25,50,35,{gpu_ms[0]}\n4,26,19,5,{gpu_ms[1]}\n5,27,45,7,{gpu_ms[2]}\n",
        encoding="utf-8",
    )

    p99_gpu.main([str(path)])

    assert capsys.readouterr().out == (
        f"{path} gpu {gpu_summary} | cpu p50 7.0 ms p95 32.2 ms"
        f" | spikes gpu>33.3 {spike_summary} cpu>30 1"
        f" | gpu0 frames total {gpu_ms.count(0)}\n"
    )


def test_empty_window_and_legacy_gate3_run_id(tmp_path, monkeypatch, capsys):
    empty = tmp_path / "empty.csv"
    empty.write_text(HEADER, encoding="utf-8")
    path = tmp_path / "saved-run" / "RFGL34SJYDZ" / "drive" / "frametimes.csv"
    path.parent.mkdir(parents=True)
    path.write_text(HEADER + WARMUP, encoding="utf-8")
    monkeypatch.setattr(p99_gpu, "BASE", tmp_path)

    p99_gpu.main([str(empty), "saved-run"])

    assert capsys.readouterr().out.splitlines() == [
        f"{empty} no frame samples",
        "saved-run no frame samples after warm-up",
    ]
