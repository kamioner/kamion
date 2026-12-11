"""Report regression checks: matched cohorts, pixel-bound reviews and offline HTML."""
import copy
from hashlib import sha256
import json
from pathlib import Path
import shutil
import sys
import pytest
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'tools/refs'))
import sbs_report as report


def pair():
    return dict(camera='sbs-test',pose_confidence='B',comparison_sha256='a'*64,render_sha256='b'*64,
                pose_signature='c'*64,mask_signature='d'*64,metric_definition='v2',tier='Low',lighting='clear',
                photometric_use=True,photometry={'status':'REVIEWED_SAMPLES'},histogram_l1_distance=0.5,
                photo={'source_size_px':[1280,960],'analysis_size_px':[1280,960],'gradient_width_px':640,'asphalt_luma_mean_srgb_estimate':70,'rms_contrast_srgb':0.5},
                render={'source_size_px':[1280,960],'analysis_size_px':[1280,960],'gradient_width_px':640,'asphalt_luma_mean_srgb_estimate':90,'rms_contrast_srgb':0.8})


@pytest.mark.parametrize('key,value,reason',[
    ('pose_confidence','C','EXCLUDED_POSE'),('comparison_sha256','e'*64,'SOURCE_CHANGED'),
    ('pose_signature','f'*64,'POSE_CHANGED'),('metric_definition','v3','METRIC_DEFINITION_CHANGED'),
    ('lighting','overcast','RENDER_STATE_CHANGED'),('tier','High','RENDER_STATE_CHANGED'),
    ('photometric_use',False,'UNQUALIFIED_SAMPLES'),('mask_signature','e'*64,'MASK_CHANGED'),
    ('pose_signature',None,'MISSING_IDENTITY'),('mask_signature',None,'MISSING_MASK_IDENTITY')])
def test_trend_rejects_incompatible_samples(key,value,reason):
    a=pair();b=pair();b[key]=value
    assert report.compatibility(a,b)==reason
    assert report.trend_between([a],[b])['pairs']==0


def test_trend_rejects_measurements_using_pre_mask_resampling():
    from PIL import Image
    from sbs_photometry import image_measurements

    before = dict(pair(), metric_definition='srgb-luma-v2-width1280-gradient640')
    current = image_measurements(Image.new('RGB', (10, 10)), 0.5)['definition']
    after = dict(pair(), metric_definition=current)
    assert report.compatibility(before, after) == 'METRIC_DEFINITION_CHANGED'
    assert report.trend_between([before], [after])['pairs'] == 0
    assert report.trend_between([after], [after])['pairs'] == 1


def test_trend_uses_matched_cohort_and_measures_error_change():
    a=pair();b=pair();b['histogram_l1_distance']=0.3;b['render']['asphalt_luma_mean_srgb_estimate']=75
    b['render']['rms_contrast_srgb']=0.6
    extra=pair();extra['camera']='sbs-extra'
    result=report.trend_between([a,extra],[b])
    assert result['pairs']==1 and result['camera_ids']==['sbs-test']
    assert result['skipped']=={'COHORT_CHANGED':1}
    assert result['median_changes']=={'histogram_l1_change':-0.2,'asphalt_luma_error_change':-15,'contrast_error_change':-0.2}
    assert result['metric_samples']==dict.fromkeys(result['median_changes'], {'used':1,'missing':0})


@pytest.mark.parametrize('missing_luma_count', [1, 2])
def test_missing_luma_is_counted_without_excluding_pairs(missing_luma_count):
    before=[pair(), pair()]
    after=[pair(), pair()]
    before[1]['camera']=after[1]['camera']='sbs-other'
    for row in after:
        row['histogram_l1_distance']=0.3
        row['render']['rms_contrast_srgb']=0.6
        row['render']['asphalt_luma_mean_srgb_estimate']=75
    for row in after[-missing_luma_count:]:
        del row['render']['asphalt_luma_mean_srgb_estimate']

    result=report.trend_between(before,after)

    assert result['pairs']==2 and result['camera_ids']==['sbs-other','sbs-test']
    assert result['skipped']=={}
    assert result['metric_samples']=={
        'histogram_l1_change':{'used':2,'missing':0},
        'asphalt_luma_error_change':{'used':2-missing_luma_count,'missing':missing_luma_count},
        'contrast_error_change':{'used':2,'missing':0},
    }
    assert result['median_changes']['histogram_l1_change']==-0.2
    assert result['median_changes']['contrast_error_change']==-0.2
    if missing_luma_count==1:
        assert result['median_changes']['asphalt_luma_error_change']==-15
    else:
        assert 'asphalt_luma_error_change' not in result['median_changes']


def fixture_run(tmp_path,*,name='sbs-r2',states=('Low-clear',),captured_at='2026-11-11T22:00:00Z',bound=False):
    run=tmp_path/name/'evidence'
    for state in states:
        sheets=run/'sheets'/state
        sheets.mkdir(parents=True)
        tier,lighting=state.split('-')
        (sheets/'sbs-test.png').write_bytes(b'image-fixture')
        row = dict(pair(), tier=tier, lighting=lighting)
        if bound:
            row['sheet_sha256'] = sha256(b'image-fixture').hexdigest()
        (sheets/'metrics.json').write_text(json.dumps({'pairs':[row],'missing_renders':[],
            'rejected_poses':[{'camera':'sbs-rejected','reason':'Uncalibrated'}],
            'render_captures':[{'captured_at_utc':captured_at,'git_sha':'e'*40,'main_sha':'f'*40,
                                'tier':tier,'lighting':lighting}]}),encoding='utf-8')
    inputs=run/'inputs';inputs.mkdir()
    (inputs/'sbs_references.json').write_text(json.dumps({'references':[{'camera':'sbs-test','author':'</script><script>alert(1)</script>','license':'CC0','page_url':'https://example.com/photo'}]}),encoding='utf-8')
    return run


def test_report_exports_offline_frames_and_escapes_embedded_json(tmp_path):
    run=fixture_run(tmp_path,bound=True);out=tmp_path/'latest'
    review=tmp_path/'recognition.json';review.write_text(json.dumps({'gate_result':'FAIL','assessments':[{'camera':'sbs-test','result':'PARTIAL','render_sha256':'b'*64,'comparison_sha256':'a'*64}]}))
    data=report.build_report([run],out,review)
    assert (out/'frames/sbs-r2/Low-clear/sbs-test.png').read_bytes()==b'image-fixture'
    assert data['runs'][0]['states']['Low-clear']['excluded']==1
    assert data['runs'][0]['states']['Low-clear']['pairs'][0]['review_matches_current_pixels'] is True
    html=(out/'index.html').read_text(encoding='utf-8')
    assert '</script><script>alert(1)</script>' not in html
    embedded=html.split('<script id="sbs-data" type="application/json">')[1].split('</script>')[0]
    assert json.loads(embedded)==data
    assert '__SBS_DATA_JSON__' not in html
    assert data['recognition']['gate_result']=='FAIL'
    assert data['runs'][0]['state_coverage']=={'status':'INCOMPLETE','missing_states':['Low-overcast','High-overcast','High-clear']}


HIGH_STATES = ('High-clear', 'High-overcast')


@pytest.mark.parametrize(('change', 'count', 'coverage'), [
    ('excluded', 6, 'COMPLETE'),
    ('omitted_states', 4, 'INCOMPLETE'),
    ('omitted_run', 8, 'COMPLETE'),
    ('diagnostic', 8, 'COMPLETE'),
])
def test_repeated_publication_matches_fresh_report(tmp_path, change, count, coverage):
    run = fixture_run(tmp_path, states=report.STATES, bound=True)
    review = tmp_path / 'recognition.json'
    verdict = {'gate_result': 'FAIL', 'assessments': []}
    review.write_text(json.dumps(verdict))
    snapshot = run / 'inputs/sbs_references.json'
    refs = report.read(snapshot)['references']
    refs.append(dict(refs[0], camera='sbs-other'))
    snapshot.write_text(json.dumps({'references': refs}))
    for state in report.STATES:
        folder = run / 'sheets' / state
        metric_file = folder / 'metrics.json'
        metrics = report.read(metric_file)
        metrics['pairs'].append(dict(metrics['pairs'][0], camera='sbs-other'))
        metric_file.write_text(json.dumps(metrics))
        (folder / 'sbs-other.png').write_bytes(b'image-fixture')

    def png_hashes(directory):
        return {file.relative_to(directory).as_posix(): sha256(file.read_bytes()).hexdigest()
                for file in directory.rglob('*.png')}

    out = tmp_path / 'reused'
    runs = [run]
    if change == 'omitted_run':
        runs.append(fixture_run(tmp_path, name='sbs-r3', bound=True))
    report.build_report(runs, out, review)
    before = png_hashes(out)
    foreign = out / 'frames/sbs-r2/High-clear/sbs-unrelated.png'
    foreign.write_bytes(b'foreign PNG')

    for state in HIGH_STATES:
        metric_file = run / 'sheets' / state / 'metrics.json'
        if change == 'omitted_states':
            metric_file.unlink()
        if change in ('excluded', 'diagnostic'):
            metrics = report.read(metric_file)
            excluded = metrics['pairs'].pop(0)
            metrics['rejected_poses'].append({'camera': excluded['camera']})
            metric_file.write_text(json.dumps(metrics))
            if change == 'diagnostic':
                diagnostic = run / 'diagnostics' / state
                diagnostic.mkdir(parents=True)
                payload = b'diagnostic'
                row = dict(excluded, pose_confidence='C', sheet_sha256=sha256(payload).hexdigest())
                (diagnostic / 'metrics.json').write_text(json.dumps(dict(metrics, pairs=[row])))
                (diagnostic / 'sbs-test.png').write_bytes(payload)

    fresh = tmp_path / 'fresh'
    report.build_report([run], fresh, review)
    report.build_report([run], out, review)
    data = report.read(out / 'data.json')
    links = {row['image'] for item in data['runs'] for state in item['states'].values()
             for row in state['pairs'] if row['image']}
    actual = png_hashes(out)
    assert actual.pop(foreign.relative_to(out).as_posix()) == sha256(b'foreign PNG').hexdigest()
    assert len(links) == count
    assert actual.keys() == links
    assert actual == png_hashes(fresh)
    assert all(not (out / path).exists() for path in before.keys() - links)
    for path in links:
        if change == 'diagnostic' and '/High-' in path and path.endswith('/sbs-test.png'):
            assert actual[path] == sha256(b'diagnostic').hexdigest()
        else:
            assert actual[path] == before[path]
    assert data['runs'][0]['state_coverage']['status'] == coverage
    assert data['recognition'] == verdict


@pytest.mark.parametrize(('failure', 'message'), [
    ('foreign_target', 'unowned file'),
    ('foreign_link', 'invalid image link'),
    ('write_error', 'simulated index write failure'),
    ('concurrent', '.sbs-report.lock'),
])
def test_publication_conflict_preserves_reports(tmp_path, monkeypatch, failure, message):
    run = fixture_run(tmp_path, states=report.STATES, bound=True)
    out = tmp_path / 'out'
    data = report.build_report([run], out)
    (run / 'sheets/High-clear/metrics.json').unlink()
    extra = fixture_run(tmp_path, name='sbs-extra', bound=True)
    if failure == 'foreign_target':
        foreign = out / 'frames/sbs-extra/Low-clear/sbs-test.png'
        foreign.parent.mkdir(parents=True)
        foreign.write_bytes(b'foreign PNG at prospective report path')
    if failure == 'foreign_link':
        data['runs'][0]['states']['High-clear']['pairs'][0]['image'] = '../other.png'
        (out / 'data.json').write_text(json.dumps(data))
        (tmp_path / 'other.png').write_bytes(b'foreign PNG outside report')
    if failure == 'write_error':
        replace = Path.replace

        def fail_index(source, target):
            if source.name == 'index.html':
                raise OSError('simulated index write failure')
            return replace(source, target)

        monkeypatch.setattr(Path, 'replace', fail_index)
    if failure == 'concurrent':
        (out / '.sbs-report.lock').touch()

    def hashes():
        return {file: sha256(file.read_bytes()).hexdigest()
                for file in tmp_path.rglob('*') if file.is_file()}

    before = hashes()
    with pytest.raises((ValueError, OSError), match=message):
        report.build_report([run, extra], out)
    assert hashes() == before


WHOLE_SECOND = '2026-11-11T22:00:00'


@pytest.mark.parametrize('before_suffix,after_suffix', [
    ('.0000000Z', '.5000000Z'),
    ('Z', '.5000000Z'),
    ('+00:00', '.5Z'),
    ('.4999999Z', '.5000000Z'),
])
@pytest.mark.parametrize('reverse', [False, True])
def test_report_orders_advancing_capture_times(tmp_path, before_suffix, after_suffix, reverse):
    before = fixture_run(tmp_path, name='sbs-z-before', states=HIGH_STATES,
                         captured_at=WHOLE_SECOND + before_suffix, bound=True)
    after_time = WHOLE_SECOND + after_suffix
    after = fixture_run(tmp_path, name='sbs-a-after', states=HIGH_STATES,
                        captured_at=after_time, bound=True)
    for state in HIGH_STATES:
        path = after / 'sheets' / state / 'metrics.json'
        metrics = report.read(path)
        metrics['pairs'][0]['histogram_l1_distance'] = 0.3
        metrics['pairs'][0]['render']['asphalt_luma_mean_srgb_estimate'] = 75
        # A text max would select the earlier whole second.
        metrics['render_captures'].append({
            **metrics['render_captures'][0], 'captured_at_utc': WHOLE_SECOND + 'Z',
        })
        path.write_text(json.dumps(metrics), encoding='utf-8')
    paths = [after, before] if reverse else [before, after]
    data = report.build_report(paths, tmp_path / 'out')

    assert data['chronology']['status'] == 'ORDERED'
    assert [run['id'] for run in data['runs']] == ['sbs-z-before', 'sbs-a-after']
    assert data['runs'][-1]['captured_at_utc'] == after_time
    assert {trend['state'] for trend in data['trends']} == set(HIGH_STATES)
    for trend in data['trends']:
        assert trend['status'] == 'COMPARABLE_SAMPLES'
        assert trend['pairs'] == 1
        assert trend['median_changes']['asphalt_luma_error_change'] == -15
        assert trend['median_changes']['histogram_l1_change'] == -0.2


@pytest.mark.parametrize('case,value,issue', [
    ('absent', None, 'MISSING_TIMESTAMP'),
    ('null', None, 'MISSING_TIMESTAMP'),
    ('invalid-date', '2026-02-30T22:00:00Z', 'INVALID_TIMESTAMP'),
    ('missing-zone', WHOLE_SECOND, 'INVALID_TIMESTAMP'),
    ('non-utc', WHOLE_SECOND + '+01:00', 'INVALID_TIMESTAMP'),
    ('too-precise', WHOLE_SECOND + '.00000001Z', 'INVALID_TIMESTAMP'),
    ('number', 123, 'INVALID_TIMESTAMP'),
    ('boolean', True, 'INVALID_TIMESTAMP'),
    ('empty', '', 'INVALID_TIMESTAMP'),
    ('no-captures', None, 'NO_CAPTURES'),
    ('tie', WHOLE_SECOND + '.0000000+00:00', None),
])
def test_undetermined_chronology_keeps_sheets_and_reviews(tmp_path, case, value, issue):
    before = fixture_run(tmp_path, states=HIGH_STATES, bound=True)
    other = fixture_run(tmp_path, name='sbs-other', states=HIGH_STATES, bound=True)
    path = other / 'sheets/High-clear/metrics.json'
    metrics = report.read(path)
    if case == 'absent':
        del metrics['render_captures'][0]['captured_at_utc']
    elif case == 'no-captures':
        metrics['render_captures'].clear()
    else:
        metrics['render_captures'][0]['captured_at_utc'] = value
    path.write_text(json.dumps(metrics), encoding='utf-8')
    review_file = tmp_path / 'review.json'
    review = {'gate_result': 'FAIL', 'assessments': [
        {'camera': 'sbs-test', 'result': 'PARTIAL', 'render_sha256': 'b'*64, 'comparison_sha256': 'a'*64},
    ]}
    review_file.write_text(json.dumps(review), encoding='utf-8')
    out = tmp_path / 'out'

    data = report.build_report([other, before], out, review_file)

    assert data['chronology'] == {
        'status': 'UNDETERMINED',
        'unknown_time_runs': ['sbs-other'] if issue else [],
        'tied_time_runs': [] if issue else ['sbs-other', 'sbs-r2'],
    }
    assert not data['trends']
    assert 'Brak podstaw do trendu kierunkowego' in (out / 'index.html').read_text(encoding='utf-8')
    assert data['recognition'] == review
    for run in data['runs']:
        expected = 'UNVERIFIED' if run['id'] == 'sbs-other' and case == 'no-captures' else 'CONSISTENT'
        assert run['revision_status'] == expected
        for state in run['states'].values():
            row = state['pairs'][0]
            assert row['photometric_use'] is True
            assert row['review_matches_current_pixels'] is True
            assert (out / row['image']).read_bytes() == b'image-fixture'
    flagged = next(run for run in data['runs'] if run['id'] == 'sbs-other')
    if issue:
        details = {'state': 'High-clear', 'status': issue}
        if case != 'no-captures':
            details['capture_index'] = 1
        assert flagged['captured_at_utc'] is None
        assert flagged['capture_time_issues'] == [details]
    else:
        assert flagged['capture_time_issues'] == []


@pytest.mark.parametrize('missing',['High-clear','High-overcast'])
def test_report_marks_missing_state_and_keeps_partial_preview_and_d51(tmp_path,missing):
    states=tuple(state for state in report.STATES if state!=missing)
    full=fixture_run(tmp_path,states=report.STATES)
    partial=fixture_run(tmp_path,name='sbs-r3',states=states,captured_at='2026-11-12T22:00:00Z')
    review=tmp_path/'review.json'
    verdict={'gate_result':'FAIL','reviewed_run':'sbs-r2','reviewed_state':'Low-clear','assessments':[]}
    review.write_text(json.dumps(verdict),encoding='utf-8')
    out=tmp_path/'out'

    data=report.build_report([partial,full],out,review)

    first,last=data['runs']
    assert first['state_coverage']=={'status':'COMPLETE','missing_states':[]}
    assert list(first['states'])==list(report.STATES)
    assert last['state_coverage']=={'status':'INCOMPLETE','missing_states':[missing]}
    assert list(last['states'])==list(states)
    assert all((out/'frames'/'sbs-r3'/state/'sbs-test.png').is_file() for state in states)
    assert [trend['state'] for trend in data['trends']]==list(states)
    assert data['recognition']==verdict


@pytest.mark.parametrize('field', ['git_sha', 'main_sha'])
@pytest.mark.parametrize('within_state', [False, True])
def test_report_qualifies_only_consistent_run_revisions(tmp_path, field, within_state):
    baseline = fixture_run(tmp_path, bound=True)
    low = baseline / 'sheets/Low-clear'
    metrics = report.read(low / 'metrics.json')
    metrics['render_captures'][0]['cameras'] = ['sbs-test']
    for state in report.STATES:
        tier, lighting = state.split('-')
        folder = baseline / 'sheets' / state
        folder.mkdir(exist_ok=True)
        (folder / 'sbs-test.png').write_bytes(b'image-fixture')
        state_metrics = copy.deepcopy(metrics)
        state_metrics['pairs'][0].update(tier=tier, lighting=lighting)
        state_metrics['render_captures'][0].update(tier=tier, lighting=lighting)
        (folder / 'metrics.json').write_text(json.dumps(state_metrics))

    changed = baseline.with_name('sbs-changed')
    shutil.copytree(baseline, changed)
    high = changed / 'sheets/High-clear/metrics.json'
    changed_metrics = report.read(high)
    changed_capture = changed_metrics['render_captures'][0]
    if within_state:
        changed_capture = {**changed_capture, 'cameras': ['sbs-rejected']}
        changed_metrics['render_captures'].append(changed_capture)
        changed_metrics['provenance_status'] = 'HISTORICAL_UNVERIFIED'
    changed_capture[field] = 'd'*40
    changed_capture['captured_at_utc'] = '2026-11-12T22:00:00Z'
    high.write_text(json.dumps(changed_metrics))

    review_file = tmp_path / 'recognition.json'
    assessment = {'camera': 'sbs-test', 'result': 'PARTIAL',
                  'render_sha256': 'b'*64, 'comparison_sha256': 'a'*64}
    old = {'reviewed_run': 'sbs-archive', 'reviewed_state': 'High-clear',
           'gate_result': 'FAIL', 'assessments': [assessment]}
    review_file.write_text(json.dumps({**old, 'assessments': [], 'history': [old]}))
    data = report.build_report([baseline, changed], tmp_path / 'out', review_file)
    good, mixed = data['runs']
    assert good['revision_status'] == 'CONSISTENT'
    assert mixed['revision_status'] == 'MIXED_REVISIONS'
    assert mixed['revision_conflicts'] == [field]
    assert good['states'].keys() == mixed['states'].keys() == set(report.STATES)
    state = mixed['states']['High-clear']
    captures = state['render_revisions']
    assert captures[-1]['state'] == 'High-clear'
    assert captures[-1]['capture_index'] == (2 if within_state else 1)
    assert captures[-1]['cameras'] == (['sbs-rejected'] if within_state else ['sbs-test'])
    assert captures[-1][field] == 'd'*40
    key = {'git_sha': 'render_git_sha', 'main_sha': 'main_base_sha'}[field]
    assert state[key] == (None if within_state else 'd'*40)
    assert mixed['states']['High-overcast']['render_revisions'][0][field] == metrics['render_captures'][0][field]
    assert len(data['trends']) == 4
    assert all(t['status'] == 'UNQUALIFIED_REVISIONS' and t['pairs'] == 0
               and t['unqualified_runs'] == ['sbs-changed'] for t in data['trends'])
    row = state['pairs'][0]
    assert row['review_matches_current_pixels']
    assert row['last_recognition_review']['reviewed_run'] == 'sbs-archive'
    assert data['recognition']['history'] == [old]

    # A new revision may be compared as long as each individual run is coherent.
    for state_name in report.STATES:
        path = changed / 'sheets' / state_name / 'metrics.json'
        state_metrics = report.read(path)
        tier, lighting = state_name.split('-')
        state_metrics.update(render_captures=[{**changed_capture, 'cameras': ['sbs-test'],
                                               'tier': tier, 'lighting': lighting}],
                             provenance_status='RECORDED')
        path.write_text(json.dumps(state_metrics))
    data = report.build_report([baseline, changed], tmp_path / 'out-coherent', review_file)
    assert data['runs'][-1]['revision_status'] == 'CONSISTENT'
    assert all(t['status'] == 'COMPARABLE_SAMPLES' and t['pairs'] == 1 for t in data['trends'])


@pytest.mark.parametrize('captures', [[], [{'git_sha': 'e'*40, 'main_sha': 'not-a-sha'}]])
def test_legacy_revision_remains_visible_but_unverified(tmp_path, captures):
    run = fixture_run(tmp_path)
    path = run / 'sheets/Low-clear/metrics.json'
    metrics = report.read(path)
    metrics.update(render_captures=captures, provenance_status='HISTORICAL_UNVERIFIED')
    path.write_text(json.dumps(metrics))
    result = report.build_report([run], tmp_path / 'out')['runs'][0]
    assert result['revision_status'] == 'UNVERIFIED'
    assert result['states']['Low-clear']['provenance_status'] == 'HISTORICAL_UNVERIFIED'
    assert result['states']['Low-clear']['pairs'][0]['image']


@pytest.mark.parametrize('target,donor', [
    ('High-overcast', 'High-clear'), ('High-clear', 'High-overcast'), ('High-clear', 'Low-clear'),
])
def test_report_rejects_relabelled_sheets_before_creating_output(tmp_path, target, donor):
    run = fixture_run(tmp_path, states=report.STATES)
    sheets = run / 'sheets'
    for filename in ('metrics.json', 'sbs-test.png'):
        shutil.copy2(sheets / donor / filename, sheets / target / filename)
    out = tmp_path / 'out'
    with pytest.raises(ValueError) as error:
        report.build_report([run], out)
    message = str(error.value)
    assert 'sbs-r2' in message and str(sheets / target / 'metrics.json') in message
    assert f'expected {target}' in message
    expected_tier, expected_lighting = target.split('-')
    donor_tier, donor_lighting = donor.split('-')
    field, value = ('tier', donor_tier) if donor_tier != expected_tier else ('lighting', donor_lighting)
    assert f'read {field}={value!r}' in message
    assert not out.exists()


@pytest.mark.parametrize('directory,collection', [
    ('sheets', 'pairs'), ('sheets', 'render_captures'),
    ('diagnostics', 'pairs'), ('diagnostics', 'render_captures'),
])
def test_state_conflict_preserves_all_existing_report_files(tmp_path, directory, collection):
    first = fixture_run(tmp_path, states=report.STATES)
    last = fixture_run(tmp_path, name='sbs-r3', states=report.STATES)
    out = tmp_path / 'out'
    data = report.build_report([first, last], out)
    for run in data['runs']:
        assert run['state_coverage']['status'] == 'COMPLETE'
        assert all(state['render_state_status'] == 'VERIFIED' for state in run['states'].values())
    published = {p.relative_to(out): p.read_bytes() for p in out.rglob('*') if p.is_file()}
    # Earlier updates would overwrite one frame and remove another before the final conflict.
    (first / 'sheets/Low-clear/sbs-test.png').write_bytes(b'changed-image')
    (last / 'inputs/sbs_references.json').write_text('{"references":[]}', encoding='utf-8')
    path = last / directory / 'High-clear/metrics.json'
    metrics = report.read(last / 'sheets/High-clear/metrics.json')
    if directory == 'diagnostics':
        path.parent.mkdir(parents=True)
        metrics['pairs'][0].update(camera='sbs-rejected', pose_confidence='C')
    metrics[collection][0]['lighting'] = 'overcast'
    path.write_text(json.dumps(metrics), encoding='utf-8')
    with pytest.raises(ValueError) as error:
        report.build_report([first, last], out)
    message = str(error.value)
    assert 'sbs-r3' in message and str(path) in message and f'{collection}#1' in message
    assert "expected High-clear (lighting='clear'), read lighting='overcast'" in message
    assert {p.relative_to(out): p.read_bytes() for p in out.rglob('*') if p.is_file()} == published


def test_report_keeps_legacy_state_browsable_with_unverified_declarations(tmp_path):
    run = fixture_run(tmp_path, states=report.STATES)
    path = run / 'sheets/High-clear/metrics.json'
    metrics = report.read(path)
    del metrics['pairs'][0]['lighting']
    metrics['render_captures'][0]['tier'] = None
    path.write_text(json.dumps(metrics), encoding='utf-8')
    out = tmp_path / 'out'
    result = report.build_report([run], out)['runs'][0]
    assert result['state_coverage']['status'] == 'COMPLETE'
    assert result['revision_status'] == 'CONSISTENT'
    state = result['states']['High-clear']
    assert state['render_state_status'] == 'UNVERIFIED'
    assert result['states']['High-overcast']['render_state_status'] == 'VERIFIED'
    assert (out / state['pairs'][0]['image']).is_file()
    assert 'Zgodność stanu UNVERIFIED' in (out / 'index.html').read_text(encoding='utf-8')


def test_report_lists_attribution_blockers_and_exports_only_complete_sheets(tmp_path):
    run = fixture_run(tmp_path)
    review = tmp_path / 'review.json'
    review.write_text('{"gate_result":"FAIL"}', encoding='utf-8')
    snapshot = run / 'inputs/sbs_references.json'
    complete = {'camera': 'sbs-test', 'author': 'Autor testowy', 'license': 'CC0',
                'page_url': 'https://example.com/photo'}
    missing_license = {**complete, 'camera': 'sbs-no-license', 'license': '  '}
    initial = [complete, {**missing_license, 'license': 'CC0'},
               {**complete, 'camera': 'sbs-no-record'}]
    snapshot.write_text(json.dumps({'references': initial}), encoding='utf-8')
    sheets = run / 'sheets/Low-clear'
    metric_file = sheets / 'metrics.json'
    metrics = report.read(metric_file)
    for camera in ('sbs-no-license', 'sbs-no-record'):
        metrics['pairs'].append({**pair(), 'camera': camera})
        (sheets / f'{camera}.png').write_bytes(b'image-fixture')
    metric_file.write_text(json.dumps(metrics), encoding='utf-8')

    out = tmp_path / 'out'
    report.build_report([run], out, review)
    frames = out / 'frames/sbs-r2/Low-clear'
    assert len(list(frames.glob('*.png'))) == 3

    snapshot.write_text(json.dumps({'references': [complete, missing_license]}), encoding='utf-8')
    data = report.build_report([run], out, review)
    state = data['runs'][0]['states']['Low-clear']
    assert state['publication_blockers'] == {
        'sbs-no-license': ['MISSING_LICENSE'],
        'sbs-no-record': ['MISSING_REFERENCE_RECORD'],
    }
    assert state['eligible'] == 3 and state['excluded'] == 1
    by_camera = {row['camera']: row for row in state['pairs']}
    published = by_camera['sbs-test']
    assert (published['author'], published['license'], published['source_url']) == (
        'Autor testowy', 'CC0', 'https://example.com/photo',
    )
    assert all(by_camera[camera]['image'] is None for camera in state['publication_blockers'])
    assert [path.name for path in frames.glob('*.png')] == ['sbs-test.png']
    embedded = (out / 'index.html').read_text(encoding='utf-8').split(
        '<script id="sbs-data" type="application/json">')[1].split('</script>')[0]
    assert json.loads(embedded) == data


@pytest.mark.parametrize(('ref', 'count', 'expected'), [
    ({}, 0, ['MISSING_REFERENCE_RECORD']),
    ({}, 2, ['DUPLICATE_REFERENCE_RECORD']),
    ({'author': None, 'license': ' ', 'page_url': ''}, 1,
     ['MISSING_AUTHOR', 'MISSING_LICENSE', 'MISSING_SOURCE_URL']),
    ({'author': 'Autor', 'license': 'CC0', 'page_url': 'ftp://example.com/photo'}, 1,
     ['INVALID_SOURCE_URL']),
])
def test_attribution_issues(ref, count, expected):
    assert report.attribution_issues(ref, count) == expected


@pytest.mark.parametrize(('change', 'blocked_count', 'reason'), [
    ('swap', 8, 'REFERENCE_SNAPSHOT_SHA_MISMATCH'),
    ('author', 8, 'REFERENCE_SNAPSHOT_SHA_MISMATCH'),
    ('original', 1, 'ORIGINAL_PHOTO_SHA_MISMATCH'),
    ('comparison', 1, 'COMPARISON_PHOTO_SHA_MISMATCH'),
    ('capture', 1, 'REFERENCE_SNAPSHOT_SHA_MISMATCH'),
    ('historical', 0, None),
])
def test_report_binds_attribution_and_updates_published_frames(tmp_path, change, blocked_count, reason):
    run = fixture_run(tmp_path, states=report.STATES)
    snapshot = run / 'inputs/sbs_references.json'
    refs = [
        {'camera': camera, 'author': author, 'license': license_name,
         'page_url': f'https://example.com/{camera}', 'sha256': original * 64,
         'comparison_sha256': comparison * 64}
        for camera, author, license_name, original, comparison in (
            ('sbs-test', 'Autor A', 'CC0', 'b', 'a'),
            ('sbs-other', 'Autor B', 'CC BY 4.0', 'd', 'c'),
        )
    ]
    snapshot.write_text(json.dumps({'references': refs}), encoding='utf-8-sig')
    snapshot_sha = sha256(snapshot.read_bytes()).hexdigest().upper()
    for state in report.STATES:
        sheets = run / 'sheets' / state
        metric_file = sheets / 'metrics.json'
        metrics = report.read(metric_file)
        first = metrics['pairs'][0]
        first['photo_sha256'] = refs[0]['sha256'].upper()
        metrics['pairs'].append(dict(first, camera=refs[1]['camera'], photo_sha256=refs[1]['sha256'],
                                     comparison_sha256=refs[1]['comparison_sha256']))
        metrics['render_captures'] = [
            dict(metrics['render_captures'][0], cameras=[ref['camera']], references_sha256=snapshot_sha)
            for ref in refs
        ]
        metric_file.write_text(json.dumps(metrics), encoding='utf-8')
        (sheets / 'sbs-other.png').write_bytes(b'other-image')

    review = tmp_path / 'review.json'
    verdict = {'gate_result': 'FAIL', 'assessments': []}
    review.write_text(json.dumps(verdict), encoding='utf-8')
    out = tmp_path / 'out'
    control = report.build_report([run], out, review)
    assert len(list(out.rglob('*.png'))) == 8
    for state in control['runs'][0]['states'].values():
        assert state['publication_blockers'] == {}
        sheets = [row for row in state['pairs'] if row['image']]
        assert [row['attribution_status'] for row in sheets] == ['VERIFIED', 'VERIFIED']
        assert [row['source_url'] for row in sheets] == [ref['page_url'] for ref in refs]

    metric_file = run / 'sheets/High-clear/metrics.json'
    metrics = report.read(metric_file)
    if change == 'swap':
        swapped = [dict(donor, camera=target['camera']) for target, donor in zip(refs, reversed(refs))]
        snapshot.write_text(json.dumps({'references': swapped}), encoding='utf-8-sig')
    elif change == 'author':
        refs[0]['author'] = 'Inny autor'
        snapshot.write_text(json.dumps({'references': refs}), encoding='utf-8-sig')
    elif change == 'capture':
        metrics['render_captures'][0]['references_sha256'] = 'f' * 64
    elif change == 'historical':
        metrics['render_captures'] = []
        metrics['pairs'][0].pop('photo_sha256')
        metrics['provenance_status'] = 'HISTORICAL_UNVERIFIED'
    else:
        key = 'photo_sha256' if change == 'original' else 'comparison_sha256'
        metrics['pairs'][0][key] = 'f' * 64
    metric_file.write_text(json.dumps(metrics), encoding='utf-8')

    data = report.build_report([run], out, review)
    states = data['runs'][0]['states']
    assert data['recognition'] == verdict
    assert sum(len(state['publication_blockers']) for state in states.values()) == blocked_count
    assert len(list(out.rglob('*.png'))) == 8 - blocked_count
    first = states['High-clear']['pairs'][0]
    if change == 'historical':
        assert first['attribution_status'] == 'UNVERIFIED'
        assert (out / first['image']).is_file()
    else:
        assert reason in states['High-clear']['publication_blockers']['sbs-test']
        assert first['attribution_status'] == 'BLOCKED'
        assert first['image'] is None
        assert [first[field] for field in ('author', 'license', 'source_url')] == ['', '', '']
    if change == 'author':
        assert states['High-clear']['publication_blockers']['sbs-test'] == [reason]
    if change == 'swap':
        assert states['High-clear']['publication_blockers']['sbs-test'] == [
            reason, 'ORIGINAL_PHOTO_SHA_MISMATCH', 'COMPARISON_PHOTO_SHA_MISMATCH',
        ]


def test_diagnostic_sheet_uses_same_attribution_binding(tmp_path):
    run = fixture_run(tmp_path)
    snapshot = run / 'inputs/sbs_references.json'
    refs = report.read(snapshot)['references']
    refs.append(dict(refs[0], camera='sbs-rejected', sha256='d' * 64, comparison_sha256='e' * 64))
    snapshot.write_text(json.dumps({'references': refs}), encoding='utf-8')
    metric_file = run / 'sheets/Low-clear/metrics.json'
    metrics = report.read(metric_file)
    metrics['render_captures'][0].update(cameras=['sbs-test', 'sbs-rejected'],
                                         references_sha256=sha256(snapshot.read_bytes()).hexdigest())
    metric_file.write_text(json.dumps(metrics), encoding='utf-8')
    diagnostic = run / 'diagnostics/Low-clear'
    diagnostic.mkdir(parents=True)
    (diagnostic / 'sbs-rejected.png').write_bytes(b'diagnostic-image')
    metrics['pairs'] = [dict(pair(), camera='sbs-rejected', pose_confidence='C', photo_sha256='d' * 64)]
    (diagnostic / 'metrics.json').write_text(json.dumps(metrics), encoding='utf-8')

    out = tmp_path / 'out'
    state = report.build_report([run], out)['runs'][0]['states']['Low-clear']
    assert state['publication_blockers'] == {'sbs-rejected': ['COMPARISON_PHOTO_SHA_MISMATCH']}
    assert state['excluded'] == 1
    assert {path.name for path in out.rglob('*.png')} == {'sbs-test.png'}


@pytest.mark.parametrize('diagnostic', [False, True])
@pytest.mark.parametrize('change', ['one_each', 'swap_each', 'swap_weather', 'legacy', 'invalid'])
def test_report_republishes_only_sheets_bound_to_their_metrics(tmp_path, diagnostic, change):
    run = fixture_run(tmp_path, states=report.STATES)
    cameras = ('sbs-test', 'sbs-other')
    high = ('High-clear', 'High-overcast')
    snapshot = run / 'inputs/sbs_references.json'
    ref = report.read(snapshot)['references'][0]
    original_hash = 'e' * 64
    snapshot.write_text(json.dumps({'references': [
        dict(ref, camera=camera, sha256=original_hash, comparison_sha256='a' * 64)
        for camera in cameras
    ]}))
    expected = {}
    metric_files = {}
    for state in report.STATES:
        metrics_path = run / 'sheets' / state / 'metrics.json'
        metrics = report.read(metrics_path)
        metrics['render_captures'][0].update(cameras=list(cameras),
                                             references_sha256=sha256(snapshot.read_bytes()).hexdigest())
        rows = []
        folder = run / ('diagnostics' if diagnostic else 'sheets') / state
        folder.mkdir(parents=True, exist_ok=True)
        for camera in cameras:
            payload = f'{state}/{camera}'.encode()
            png = folder / f'{camera}.png'
            png.write_bytes(payload)
            expected[state, camera] = payload
            rows.append(dict(metrics['pairs'][0], camera=camera, photo_sha256=original_hash,
                             pose_confidence='C' if diagnostic else 'B',
                             sheet_sha256=sha256(payload).hexdigest().upper()))
        if diagnostic:
            (metrics_path.parent / 'sbs-test.png').unlink()
            metrics['pairs'] = []
            metrics['rejected_poses'] = [{'camera': camera} for camera in cameras]
            metrics_path.write_text(json.dumps(metrics))
        else:
            metrics['rejected_poses'] = []
        metric_files[state] = folder / 'metrics.json'
        metric_files[state].write_text(json.dumps(dict(metrics, pairs=rows)))

    review = tmp_path / 'review.json'
    verdict = {'gate_result': 'FAIL', 'assessments': [
        dict(pair(), camera=camera, result='PARTIAL') for camera in cameras
    ]}
    review.write_text(json.dumps(verdict))
    out = tmp_path / 'out'
    report.build_report([run], out, review)
    assert len(list(out.rglob('*.png'))) == 8
    blocked = {}
    legacy = None
    if change in ('legacy', 'invalid'):
        metrics = report.read(metric_files[high[0]])
        key = (high[0], cameras[0])
        if change == 'legacy':
            metrics['pairs'][0].pop('sheet_sha256')
            legacy = key
        else:
            metrics['pairs'][0]['sheet_sha256'] = None
            blocked[key] = 'INVALID_SHEET_SHA256'
        metric_files[high[0]].write_text(json.dumps(metrics))
    else:
        for state, other_weather in zip(high, reversed(high)):
            for camera, other_camera in zip(cameras, reversed(cameras)):
                if change == 'one_each' and camera == cameras[1]:
                    continue
                donor = (other_weather, camera) if change == 'swap_weather' else (state, other_camera)
                (metric_files[state].parent / f'{camera}.png').write_bytes(expected[donor])
                blocked[state, camera] = 'SHEET_SHA256_MISMATCH'

    before_export = {path: path.read_bytes() for path in metric_files.values()}
    data = report.build_report([run], out, review)
    assert all(path.read_bytes() == contents for path, contents in before_export.items())
    assert data['recognition'] == verdict
    assert len(list(out.rglob('*.png'))) == 8 - len(blocked)
    for state, section in data['runs'][0]['states'].items():
        assert section['publication_blockers'] == {
            camera: [reason] for (blocked_state, camera), reason in blocked.items() if blocked_state == state
        }
        for row in section['pairs']:
            camera = row['camera']
            key = (state, camera)
            target = out / 'frames' / 'sbs-r2' / state / f'{camera}.png'
            assert row['last_recognition_review']['result'] == 'PARTIAL'
            if key in blocked:
                assert row['image'] is None and not target.exists()
                assert row['sheet_binding_status'] == row['attribution_status'] == 'BLOCKED'
                assert not row['review_matches_current_pixels']
                assert [row[field] for field in ('author', 'license', 'source_url')] == ['', '', '']
                if blocked[key] == 'SHEET_SHA256_MISMATCH':
                    png = metric_files[state].parent / target.name
                    assert row['observed_sheet_sha256'] == sha256(png.read_bytes()).hexdigest()
            else:
                assert target.read_bytes() == expected[key]
                assert row['attribution_status'] == 'VERIFIED'
                assert row['sheet_binding_status'] == ('UNVERIFIED' if key == legacy else 'VERIFIED')
                assert row['review_matches_current_pixels'] is (key != legacy)


@pytest.mark.parametrize(('first_name', 'second_name'), [
    ('sbs-proba', 'sbs-proba'),
    ('sbs-proba a', 'sbs-proba-a'),
    ('sbs-proba', 'sbs-Proba'),
])
@pytest.mark.parametrize('has_attribution', [True, False])
def test_run_id_collision_keeps_existing_publication(tmp_path, first_name, second_name, has_attribution):
    states = ('High-clear', 'High-overcast')
    first = fixture_run(tmp_path / 'first', name=first_name, states=states)
    second = fixture_run(tmp_path / 'second', name=second_name, states=states)
    for state in states:
        (second / 'sheets' / state / 'sbs-test.png').write_bytes(b'different-image')
    if not has_attribution:
        (second / 'inputs/sbs_references.json').unlink()

    review = tmp_path / 'review.json'
    review.write_text('{"gate_result":"FAIL"}', encoding='utf-8')
    out = tmp_path / 'out'
    report.build_report([first], out, review)

    def published_hashes():
        return {path.relative_to(out): sha256(path.read_bytes()).hexdigest()
                for path in out.rglob('*') if path.is_file()}

    before = published_hashes()
    assert len(before) == 4
    with pytest.raises(ValueError, match='duplicate report run IDs') as error:
        report.build_report([first, second], out, review)
    assert published_hashes() == before
    assert str(first) in str(error.value)
    assert str(second) in str(error.value)


def test_distinct_runs_publish_sheets_with_matching_provenance(tmp_path):
    first = fixture_run(tmp_path / 'first', name='sbs-run one')
    second = fixture_run(tmp_path / 'second', name='sbs-run-two',
                         captured_at='2026-11-12T22:00:00Z')
    for source, author in ((first, 'First author'), (second, 'Second author')):
        snapshot = source / 'inputs/sbs_references.json'
        references = report.read(snapshot)
        references['references'][0]['author'] = author
        snapshot.write_text(json.dumps(references), encoding='utf-8')
        (source / 'sheets/Low-clear/sbs-test.png').write_bytes(author.encode())

    review = tmp_path / 'review.json'
    review.write_text('{"gate_result":"FAIL"}', encoding='utf-8')
    out = tmp_path / 'out'
    data = report.build_report([second, first], out, review)

    assert len(list(out.rglob('*.png'))) == 2
    assert [run['id'] for run in data['runs']] == ['sbs-run-one', 'sbs-run-two']
    for run, author in zip(data['runs'], ('First author', 'Second author')):
        row = run['states']['Low-clear']['pairs'][0]
        assert row['author'] == author
        assert row['image'] == f"frames/{run['id']}/Low-clear/sbs-test.png"
        assert (out / row['image']).read_bytes() == author.encode()


def test_changed_render_does_not_inherit_old_recognition(tmp_path):
    run=fixture_run(tmp_path);review=tmp_path/'review.json'
    review.write_text(json.dumps({'assessments':[{'camera':'sbs-test','render_sha256':'f'*64}]}))
    data=report.build_report([run],tmp_path/'out',review)
    assert not data['runs'][0]['states']['Low-clear']['pairs'][0]['review_matches_current_pixels']


@pytest.mark.parametrize('camera',['../escape','sbs-../escape','C:/bad','sbs-x\\bad','<script>'])
def test_report_refuses_path_escape(camera):
    with pytest.raises(ValueError):report.safe_camera(camera)


def test_missing_qualified_sheet_is_not_silently_hidden(tmp_path):
    run=fixture_run(tmp_path);(run/'sheets/Low-clear/sbs-test.png').unlink()
    with pytest.raises(ValueError,match='missing report sheet'):report.build_report([run],tmp_path/'out')


def test_resolution_change_is_not_comparable():
    a=pair();b=pair();b['render']['source_size_px']=[640,480]
    assert report.compatibility(a,b)=='RESOLUTION_CHANGED'
    del b['render']['source_size_px']
    assert report.compatibility(a,b)=='MISSING_RESOLUTION'


def test_missing_review_cannot_erase_existing_fail(tmp_path):
    run=fixture_run(tmp_path)
    with pytest.raises(ValueError,match='recognition review file required'):
        report.build_report([run],tmp_path/'out',tmp_path/'typo.json')


def test_diagnostic_cannot_promote_rejected_pose(tmp_path):
    run=fixture_run(tmp_path);diag=run/'diagnostics/Low-clear';diag.mkdir(parents=True)
    p=pair();p['camera']='sbs-rejected'
    metrics=json.loads((run/'sheets/Low-clear/metrics.json').read_text());metrics['pairs']=[p]
    (diag/'metrics.json').write_text(json.dumps(metrics))
    with pytest.raises(ValueError,match='diagnostic cannot promote'):
        report.build_report([run],tmp_path/'out')


def test_diagnostic_requires_same_capture_epoch(tmp_path):
    run=fixture_run(tmp_path);diag=run/'diagnostics/Low-clear';diag.mkdir(parents=True)
    metrics=json.loads((run/'sheets/Low-clear/metrics.json').read_text());metrics['render_captures'][0]['git_sha']='a'*40
    (diag/'metrics.json').write_text(json.dumps(metrics))
    with pytest.raises(ValueError,match='diagnostic provenance differs'):
        report.build_report([run],tmp_path/'out')


def test_changed_photo_does_not_inherit_review_of_same_render(tmp_path):
    run=fixture_run(tmp_path);review=tmp_path/'review.json'
    review.write_text(json.dumps({'assessments':[{'camera':'sbs-test','render_sha256':'b'*64,'comparison_sha256':'f'*64}]}))
    data=report.build_report([run],tmp_path/'out',review)
    assert not data['runs'][0]['states']['Low-clear']['pairs'][0]['review_matches_current_pixels']


def test_gradient_resolution_must_be_known():
    a=pair();b=pair()
    del a['photo']['gradient_width_px'];del b['photo']['gradient_width_px']
    assert report.compatibility(a,b)=='MISSING_RESOLUTION'


def test_history_keeps_old_pixels_attached_to_old_verdict(tmp_path):
    run=fixture_run(tmp_path,bound=True);review=tmp_path/'review.json'
    old={'reviewed_run':'sbs-r1','assessments':[{'camera':'sbs-test','result':'PARTIAL',
         'render_sha256':'b'*64,'comparison_sha256':'a'*64}]}
    latest={'reviewed_run':'sbs-r3','assessments':[{'camera':'sbs-test','result':'RECOGNISABLE',
            'render_sha256':'f'*64,'comparison_sha256':'a'*64}],'history':[old]}
    review.write_text(json.dumps(latest))
    data=report.build_report([run],tmp_path/'out',review)
    row=data['runs'][0]['states']['Low-clear']['pairs'][0]
    assert row['review_matches_current_pixels']
    assert row['last_recognition_review']['result']=='PARTIAL'
    assert row['last_recognition_review']['reviewed_run']=='sbs-r1'
    latest['assessments'][0]['render_sha256']='b'*64
    review.write_text(json.dumps(latest))
    data=report.build_report([run],tmp_path/'out',review)
    assert data['runs'][0]['states']['Low-clear']['pairs'][0]['last_recognition_review']['reviewed_run']=='sbs-r3'


def test_unreviewed_pixels_use_run_snapshot_not_future_reason(tmp_path):
    run=fixture_run(tmp_path);review=tmp_path/'review.json'
    old={'reviewed_run':'sbs-r1','assessments':[{'camera':'sbs-test','reason':'old scene',
         'render_sha256':'c'*64,'comparison_sha256':'a'*64}]}
    (run/'inputs/sbs_recognition.json').write_text(json.dumps(old))
    latest={'reviewed_run':'sbs-r3','assessments':[{'camera':'sbs-test','reason':'future scene',
            'render_sha256':'f'*64,'comparison_sha256':'a'*64}]}
    review.write_text(json.dumps(latest))
    data=report.build_report([run],tmp_path/'out',review)
    row=data['runs'][0]['states']['Low-clear']['pairs'][0]
    assert not row['review_matches_current_pixels']
    assert row['last_recognition_review']['reason']=='old scene'
    assert row['last_recognition_review']['reviewed_run']=='sbs-r1'


@pytest.mark.parametrize(('location', 'version_label'), [
    ('current', 'current review'),
    ('history', 'history[1]'),
    ('snapshot', 'current review'),
    ('snapshot-history', 'history[1]'),
])
@pytest.mark.parametrize('variant', ['partial-first', 'recognisable-first', 'identical'])
def test_duplicate_recognition_preserves_publication(tmp_path, location, version_label, variant):
    run = fixture_run(tmp_path, bound=True)
    review_file = tmp_path / 'recognition.json'
    snapshot_file = run / 'inputs/sbs_recognition.json'
    current = {'gate_result': 'FAIL', 'reviewed_run': 'sbs-r2', 'assessments': [
        {'camera': 'sbs-test', 'result': 'PARTIAL', 'render_sha256': 'b' * 64, 'comparison_sha256': 'a' * 64},
    ]}
    review_file.write_text(json.dumps(current), encoding='utf-8')
    published = tmp_path / 'published'
    data = report.build_report([run], published, review_file)
    assert data['recognition']['gate_result'] == 'FAIL'
    assert data['runs'][0]['states']['Low-clear']['pairs'][0]['review_matches_current_pixels']

    def published_hashes():
        return {path: sha256(path.read_bytes()).hexdigest() for path in published.rglob('*') if path.is_file()}

    before = published_hashes()
    partial = current['assessments'][0]
    recognisable = dict(partial, result='RECOGNISABLE')
    duplicates = {
        'partial-first': [partial, recognisable],
        'recognisable-first': [recognisable, partial],
        'identical': [partial, partial],
    }[variant]
    version = dict(current, assessments=[duplicates[0], {'camera': 'no-sheet'}, duplicates[1]])
    source = snapshot_file if location.startswith('snapshot') else review_file
    if location.endswith('history'):
        version = dict(current, history=[current, version])
    source.write_text(json.dumps(version), encoding='utf-8')

    fresh = tmp_path / 'fresh'
    for output in (fresh, published):
        with pytest.raises(ValueError, match='duplicate recognition camera') as error:
            report.build_report([run], output, review_file)
        for expected in (str(source), version_label, 'sbs-test', 'assessments#1', 'assessments#3'):
            assert expected in str(error.value)
    assert not fresh.exists()
    assert published_hashes() == before


@pytest.mark.parametrize('history',[None,{},[None],['bad']])
def test_malformed_recognition_history_is_rejected(history):
    with pytest.raises(ValueError,match='recognition history'):
        report.recognition_versions({'history':history})


def test_missing_hashes_cannot_match_history():
    p={'camera':'sbs-test'}
    version={'assessments':[{'camera':'sbs-test','result':'PARTIAL'}]}
    assert not report.pixel_match(p,report.review_for_pair(p,[version],version))


@pytest.mark.parametrize('snapshot',[None,{'assessments':[]}])
def test_missing_snapshot_or_camera_does_not_attach_future_review(snapshot):
    p=pair()
    future={'assessments':[{'camera':'sbs-test','reason':'future scene',
                           'render_sha256':'f'*64,'comparison_sha256':'a'*64}]}
    assert report.review_for_pair(p,[future],snapshot) is None

@pytest.mark.parametrize(('folder', 'camera', 'conflict', 'reverse'), [
    ('diagnostics', 'sbs-rejected', True, False),
    ('diagnostics', 'sbs-rejected', True, True),
    ('diagnostics', 'sbs-rejected', False, False),
    ('diagnostics', 'sbs-test', False, False),
    ('sheets', 'sbs-test', False, False),
])
def test_duplicate_metric_camera_preserves_existing_report(tmp_path, folder, camera, conflict, reverse):
    state = 'Low-clear'
    run = fixture_run(tmp_path, bound=True)
    diagnostic = run / 'diagnostics' / state
    diagnostic.mkdir(parents=True)
    snapshot = run / 'inputs/sbs_references.json'
    refs = report.read(snapshot)['references']
    refs.append(dict(refs[0], camera='sbs-rejected'))
    snapshot.write_text(json.dumps({'references': refs}), encoding='utf-8')
    metrics = report.read(run / 'sheets' / state / 'metrics.json')
    payload = b'diagnostic-image'
    (diagnostic / 'sbs-rejected.png').write_bytes(payload)
    metrics['pairs'].append(dict(metrics['pairs'][0], camera='sbs-rejected', pose_confidence='C',
                                 sheet_sha256=sha256(payload).hexdigest()))
    (diagnostic / 'metrics.json').write_text(json.dumps(metrics), encoding='utf-8')

    out = tmp_path / 'out'
    section = report.build_report([run], out)['runs'][0]['states'][state]
    assert section['publication_blockers'] == {}
    assert [row['pose_confidence'] for row in section['pairs']] == ['B', 'C']
    assert len(list(out.rglob('*.png'))) == 2

    def hashes():
        return {path: sha256(path.read_bytes()).hexdigest() for path in out.rglob('*') if path.is_file()}

    before = hashes()
    metric_file = run / folder / state / 'metrics.json'
    metrics = report.read(metric_file)
    index = next(index for index, row in enumerate(metrics['pairs']) if row['camera'] == camera)
    duplicate = dict(metrics['pairs'][index])
    if conflict:
        duplicate['sheet_sha256'] = '0' * 64
    metrics['pairs'].insert(index if reverse else index + 1, duplicate)
    metric_file.write_text(json.dumps(metrics), encoding='utf-8')

    fresh = tmp_path / 'fresh'
    for target in (fresh, out):
        with pytest.raises(ValueError, match='duplicate metric camera') as error:
            report.build_report([run], target)
        for expected in ('sbs-r2', state, str(metric_file), camera, f'pairs#{index + 1}', f'pairs#{index + 2}'):
            assert expected in str(error.value)
    assert not fresh.exists()
    assert hashes() == before
