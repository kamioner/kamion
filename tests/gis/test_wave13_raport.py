"""Regresja czytnika NUnit na syntetycznych raportach PlayMode."""

import pytest

from tools.perf.wave13_raport import main


def report(tmp_path, capsys, body):
    path = tmp_path / "PlayMode.xml"
    path.write_text(f'<test-run><test-suite type="Assembly" name="Lab.dll">{body}</test-suite></test-run>')
    code = main([str(path)])
    return code, capsys.readouterr().out


def test_parameterized_cases_and_statuses(tmp_path, capsys):
    code, output = report(tmp_path, capsys, """
        <test-suite type="TestFixture" name="VehicleLabTests" fullname="Game.Tests.VehicleLabTests">
          <test-suite type="ParameterizedMethod" name="Brake" result="Failed">
            <test-case name="Brake(1)" classname="Game.Tests.VehicleLabTests" result="Passed"/>
            <test-case name="Brake(2)" classname="Game.Tests.VehicleLabTests" result="Failed"/>
            <test-case name="Brake(3)" result="Skipped" label="Ignored"/>
          </test-suite>
          <test-case name="Other" classname="Other.VehicleLabTests" result="Passed"/>
        </test-suite>
        <test-case name="Brake" classname="Game.Tests.CombinationLabTests" result="Passed"/>
    """)
    assert code == 1
    assert "Lab.dll" in output and "VehicleLabTests" in output
    assert "wykonane=2" in output and "pominięte=1" in output
    for name, status in [("Brake(1)", "Passed"), ("Brake(2)", "Failed"), ("Brake(3)", "Skipped")]:
        assert f"{name} {status}" in output
    assert "Other" not in output


@pytest.mark.parametrize("body", [
    '<test-suite name="VehicleLabTests" result="Passed"/>',
    '<test-case classname="Other.VehicleLabTests" result="Passed"/>',
    '<test-case fullname="Game.Tests.VehicleLabTestsExtra.A" result="Passed"/>',
])
def test_no_matching_cases(tmp_path, capsys, body):
    code, output = report(tmp_path, capsys, body)
    assert code != 0
    assert "Brak wyniku" in output


@pytest.mark.parametrize("status,expected,executed", [
    ("Passed", 0, 1), ("Inconclusive", 1, 1), ("Skipped", 1, 0), ("Ignored", 1, 0),
])
def test_fullname_only(tmp_path, capsys, status, expected, executed):
    code, output = report(tmp_path, capsys,
        f'<test-case fullname="Game.Tests.VehicleLabTests.A(1.5)" result="{status}"/>')
    assert code == expected
    assert f"wykonane={executed}" in output
    assert f"pominięte={1 - executed}" in output
