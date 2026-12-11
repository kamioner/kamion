"""Offline SBS report: recognition remains authoritative; photometric trends use matched samples only."""
from __future__ import annotations
from collections import Counter
from datetime import datetime,timezone
from hashlib import sha256
import json
import math
from pathlib import Path
import re
import shutil
import statistics
from tempfile import TemporaryDirectory
from urllib.parse import urlsplit
from sbs_photometry import valid_sha

ROOT=Path(__file__).resolve().parents[2]
STATES=('Low-overcast','Low-clear','High-overcast','High-clear')
REVISION_FIELDS=('git_sha','main_sha')
REPORT_SCHEMA = 'kamion/sbs-report/2'
CAPTURE_TIME = re.compile(r'([0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2})(?:\.([0-9]{1,7}))?(?:Z|\+00:00)')


def capture_time_key(value):
    match = CAPTURE_TIME.fullmatch(value) if isinstance(value, str) else None
    if match is None:
        return None
    seconds, fraction = match.groups()
    try:
        instant = datetime.fromisoformat(seconds).replace(tzinfo=timezone.utc)
    except ValueError:
        return None
    # Unity's PowerShell wrapper uses .NET round-trip format with 100 ns ticks.
    # datetime alone would truncate the seventh fractional digit.
    return instant, int((fraction or '').ljust(7, '0'))


def read(path):return json.loads(Path(path).read_text(encoding='utf-8-sig'))


def compatibility(before,after):
    if any(row.get('pose_confidence') not in ('A','B') for row in (before,after)):return 'EXCLUDED_POSE'
    for key in ('comparison_sha256','pose_signature'):
        if not all(valid_sha(row.get(key)) for row in (before,after)):return 'MISSING_IDENTITY'
        if before[key]!=after[key]:return 'SOURCE_CHANGED' if key=='comparison_sha256' else 'POSE_CHANGED'
    if not before.get('metric_definition') or before.get('metric_definition')!=after.get('metric_definition'):return 'METRIC_DEFINITION_CHANGED'
    if not before.get('tier') or not before.get('lighting') or any(before.get(k)!=after.get(k) for k in ('tier','lighting')):return 'RENDER_STATE_CHANGED'
    for panel in ('photo','render'):
        for key in ('source_size_px','analysis_size_px'):
            values=[row.get(panel,{}).get(key) for row in (before,after)]
            if any(not isinstance(v,list) or len(v)!=2 or any(isinstance(x,bool) or not isinstance(x,int) or x<=0 for x in v) for v in values):return 'MISSING_RESOLUTION'
            if values[0]!=values[1]:return 'RESOLUTION_CHANGED'
        gradients=[row.get(panel,{}).get('gradient_width_px') for row in (before,after)]
        if any(isinstance(x,bool) or not isinstance(x,int) or x<=0 for x in gradients):return 'MISSING_RESOLUTION'
        if gradients[0]!=gradients[1]:return 'RESOLUTION_CHANGED'
    if not all(row.get('photometric_use') is True and row.get('photometry',{}).get('status')=='REVIEWED_SAMPLES' for row in (before,after)):return 'UNQUALIFIED_SAMPLES'
    if not all(valid_sha(row.get('mask_signature')) for row in (before,after)):return 'MISSING_MASK_IDENTITY'
    if before['mask_signature']!=after['mask_signature']:return 'MASK_CHANGED'
    return 'COMPARABLE'


def number(value):return isinstance(value,(int,float)) and not isinstance(value,bool) and math.isfinite(value)


def sample_error(pair,key):
    photo=pair.get('photo',{}).get(key);render=pair.get('render',{}).get(key)
    return abs(render-photo) if number(photo) and number(render) else None


def trend_between(before,after):
    previous={p['camera']:p for p in before};current={p['camera']:p for p in after}
    skipped=Counter()
    camera_ids=[]
    changes={'histogram_l1_change':[], 'asphalt_luma_error_change':[], 'contrast_error_change':[]}
    for camera in sorted(set(previous)|set(current)):
        if camera not in previous or camera not in current:
            skipped['COHORT_CHANGED']+=1;continue
        a,b=previous[camera],current[camera];status=compatibility(a,b)
        if status!='COMPARABLE':skipped[status]+=1;continue
        camera_ids.append(camera)
        if number(a.get('histogram_l1_distance')) and number(b.get('histogram_l1_distance')):
            changes['histogram_l1_change'].append(b['histogram_l1_distance']-a['histogram_l1_distance'])
        for key,label in (('asphalt_luma_mean_srgb_estimate','asphalt_luma_error_change'),('rms_contrast_srgb','contrast_error_change')):
            first,last=sample_error(a,key),sample_error(b,key)
            if first is not None and last is not None:changes[label].append(last-first)
    pairs=len(camera_ids)
    medians={key:round(statistics.median(values),6) for key,values in changes.items() if values}
    metric_samples={key:{'used':len(values),'missing':pairs-len(values)} for key,values in changes.items()}
    return {'status':'COMPARABLE_SAMPLES' if pairs else 'NO_COMPARABLE_SAMPLES','pairs':pairs,'camera_ids':camera_ids,
            'skipped':dict(skipped),'median_changes':medians,'metric_samples':metric_samples,
            'note':'Diagnostic image samples, not D51 recognition or a measured material albedo.'}


def safe_camera(camera):
    if not isinstance(camera,str) or not re.fullmatch(r'sbs-[A-Za-z0-9_-]+',camera):raise ValueError('unsafe camera ID')
    return camera


def run_id(path):
    name=path.name if path.name.startswith('sbs-') else path.parent.name
    name=re.sub(r'[^A-Za-z0-9_-]','-',name)
    if not name or name in ('.','..'):raise ValueError('invalid report run name')
    return name


def git_revision(value):
    if isinstance(value,str) and re.fullmatch(r'(?:[0-9a-f]{40}|[0-9a-f]{64})',value,re.IGNORECASE):
        return value.lower()
    return None


def common_revision(captures,key):
    values={capture[key] for capture in captures}
    return next(iter(values)) if len(values)==1 else None


def attribution_issues(ref, record_count):
    if record_count == 0:
        return ['MISSING_REFERENCE_RECORD']
    if record_count > 1:
        return ['DUPLICATE_REFERENCE_RECORD']
    issues = [
        f'MISSING_{field.upper()}'
        for field in ('author', 'license')
        if not isinstance(ref.get(field), str) or not ref[field].strip()
    ]
    url = ref.get('page_url')
    if not isinstance(url, str) or not url.strip():
        return [*issues, 'MISSING_SOURCE_URL']
    try:
        parts = urlsplit(url)
        if parts.scheme in ('http', 'https') and parts.hostname:
            return issues
    except ValueError:
        pass
    return [*issues, 'INVALID_SOURCE_URL']


def attribution_binding(ref, pair, captures, snapshot_sha):
    camera = pair['camera']
    matched = [capture for capture in captures if camera in (capture.get('cameras') or [])]
    # Older captures can declare a snapshot without naming the cameras it covers.
    unscoped = [capture for capture in captures if not capture.get('cameras')]
    issues = []
    if any(valid_sha(digest) and digest.lower() != snapshot_sha
           for digest in (capture.get('references_sha256') for capture in matched + unscoped)):
        issues.append('REFERENCE_SNAPSHOT_SHA_MISMATCH')

    verified = len(matched) == 1 and valid_sha(matched[0].get('references_sha256'))
    for pair_key, ref_key, reason in (
        ('photo_sha256', 'sha256', 'ORIGINAL_PHOTO_SHA_MISMATCH'),
        ('comparison_sha256', 'comparison_sha256', 'COMPARISON_PHOTO_SHA_MISMATCH'),
    ):
        recorded, declared = pair.get(pair_key), ref.get(ref_key)
        if valid_sha(recorded) and valid_sha(declared):
            if recorded.lower() != declared.lower():
                issues.append(reason)
        else:
            verified = False
    return issues, verified


def verify_render_state(run, state, metric_file, metrics):
    expected = dict(zip(('tier', 'lighting'), state.split('-')))
    captures = metrics.get('render_captures', [])
    verified = bool(captures)
    for collection in ('pairs', 'render_captures'):
        for index, record in enumerate(metrics.get(collection, []), 1):
            for field, value in expected.items():
                declared = record.get(field)
                if declared is None:
                    verified = False
                elif declared != value:
                    raise ValueError(
                        f"SBS render state mismatch in run {run!r}, {metric_file}, "
                        f"{collection}#{index}: expected {state} ({field}={value!r}), "
                        f"read {field}={declared!r}"
                    )
    return verified


def verify_unique_metric_cameras(run, state, metric_file, metrics):
    positions = {}
    for index, pair in enumerate(metrics.get('pairs', []), 1):
        camera = pair['camera']
        if camera in positions:
            raise ValueError(
                f"duplicate metric camera {camera!r} in SBS run {run!r}, {state}, "
                f"{metric_file}, pairs#{positions[camera]} and pairs#{index}"
            )
        positions[camera] = index


def collect_run(path, staged_frames, staging):
    path=Path(path);name=run_id(path);states={};times=[];revisions=[]
    time_issues = []
    ref_path=path/'inputs/sbs_references.json'
    snapshot = ref_path.read_bytes() if ref_path.exists() else None
    snapshot_sha = sha256(snapshot).hexdigest() if snapshot is not None else None
    references = json.loads(snapshot.decode('utf-8-sig')).get('references', []) if snapshot is not None else []
    refs={r['camera']:r for r in references}
    reference_counts = Counter(r['camera'] for r in references)
    for state in STATES:
        metric_file=path/'sheets'/state/'metrics.json'
        if not metric_file.exists():continue
        metrics=read(metric_file)
        captures=metrics.get('render_captures',[])
        state_verified=verify_render_state(name,state,metric_file,metrics)
        if metrics.get('missing_renders'):raise ValueError(f'incomplete SBS run: {path} {state}')
        verify_unique_metric_cameras(name, state, metric_file, metrics)
        rejected={r['camera']:r.get('reason','') for r in metrics.get('rejected_poses',[])}
        records={p['camera']:{**p,'sheet_root':path/'sheets'/state} for p in metrics.get('pairs',[])}
        if set(records)&set(rejected):raise ValueError('qualified metrics overlap excluded roster')
        diagnostic_file=path/'diagnostics'/state/'metrics.json'
        if diagnostic_file.exists():
            diagnostic=read(diagnostic_file)
            verify_unique_metric_cameras(name, state, diagnostic_file, diagnostic)
            diagnostic_verified=verify_render_state(name,state,diagnostic_file,diagnostic)
            state_verified=state_verified and diagnostic_verified
            for key in ('render_captures','cameras_sha256','metric_definition'):
                if diagnostic.get(key)!=metrics.get(key):raise ValueError('diagnostic provenance differs from qualified metrics')
            for p in diagnostic.get('pairs',[]):
                if p['camera'] in records:continue
                if p['camera'] not in rejected or p.get('pose_confidence')!='C':raise ValueError('diagnostic cannot promote rejected or unknown pose')
                records[p['camera']]={**p,'sheet_root':path/'diagnostics'/state}
        rejected={r['camera']:r.get('reason','') for r in metrics.get('rejected_poses',[])}
        for camera,reason in rejected.items():records.setdefault(camera,{'camera':camera,'pose_confidence':'C','pose_reason':reason})
        pairs=[]
        publication_blockers = {}
        for camera,record in records.items():
            safe_camera(camera);ref=refs.get(camera,{})
            pair={**record,'author':ref.get('author',''),'license':ref.get('license',''),'source_url':ref.get('page_url','')}
            sheet_root=pair.pop('sheet_root',None);pair['image']=None
            if sheet_root is not None:
                source=sheet_root/(camera+'.png')
                if not source.is_file():raise ValueError(f'missing report sheet: {source}')
                relative=Path('frames')/name/state/(camera+'.png')
                if relative in staged_frames:
                    raise ValueError(f'duplicate SBS publication path: {relative}')
                issues = attribution_issues(ref, reference_counts[camera])
                verified = False
                if reference_counts[camera] == 1:
                    binding_issues, verified = attribution_binding(ref, pair, captures, snapshot_sha)
                    issues.extend(binding_issues)
                staged = staging / relative
                pair['sheet_binding_status'] = 'UNVERIFIED'
                if 'sheet_sha256' in pair and not valid_sha(pair['sheet_sha256']):
                    issues.append('INVALID_SHEET_SHA256')
                    pair['sheet_binding_status'] = 'BLOCKED'
                if not issues:
                    staged.parent.mkdir(parents=True, exist_ok=True)
                    shutil.copy2(source, staged)
                    if 'sheet_sha256' in pair:
                        observed = sha256(staged.read_bytes()).hexdigest()
                        if observed == pair['sheet_sha256'].lower():
                            pair['sheet_binding_status'] = 'VERIFIED'
                        else:
                            pair['sheet_binding_status'] = 'BLOCKED'
                            pair['observed_sheet_sha256'] = observed
                            issues.append('SHEET_SHA256_MISMATCH')
                if issues:
                    pair['attribution_status'] = 'BLOCKED'
                    publication_blockers[camera] = issues
                    for field in ('author', 'license', 'source_url'):
                        pair[field] = ''
                else:
                    pair['attribution_status'] = 'VERIFIED' if verified else 'UNVERIFIED'
                    staged_frames[relative] = staged
                    pair['image']=relative.as_posix()
            if pair.get('pose_confidence') not in ('A','B','C'):raise ValueError('invalid report pose confidence')
            pairs.append(pair)
        state_revisions=[]
        if not captures:
            time_issues.append({'state': state, 'status': 'NO_CAPTURES'})
        for index,capture in enumerate(captures,1):
            value = capture.get('captured_at_utc')
            key = capture_time_key(value)
            if key is None:
                status = 'MISSING_TIMESTAMP' if value is None else 'INVALID_TIMESTAMP'
                time_issues.append({'state': state, 'capture_index': index, 'status': status})
            else:
                times.append((key, value))
            revision={key:git_revision(capture.get(key)) for key in REVISION_FIELDS}
            state_revisions.append({'state':state,'capture_index':index,'cameras':capture.get('cameras',[]),**revision})
        revisions.extend(state_revisions)
        states[state]={'pairs':pairs,'publication_blockers':publication_blockers,
            'render_state_status':'VERIFIED' if state_verified else 'UNVERIFIED',
            'eligible':sum(p.get('pose_confidence') in ('A','B') for p in pairs),
            'excluded':sum(p.get('pose_confidence')=='C' for p in pairs),'photometric_samples':sum(p.get('photometric_use') is True for p in pairs),
            'provenance_status':metrics.get('provenance_status','UNVERIFIED'),'metric_definition':metrics.get('metric_definition'),
            'render_revisions':state_revisions,'render_git_sha':common_revision(state_revisions,'git_sha'),
            'main_base_sha':common_revision(state_revisions,'main_sha')}
    if not states:raise ValueError(f'no SBS metrics found: {path}')
    missing_states=[state for state in STATES if state not in states]
    known={key:{capture[key] for capture in revisions if capture[key]} for key in REVISION_FIELDS}
    conflicts=[key for key,values in known.items() if len(values)>1]
    revision_status='UNVERIFIED'
    if conflicts:
        revision_status='MIXED_REVISIONS'
    elif all(state['render_git_sha'] and state['main_base_sha'] for state in states.values()):
        revision_status='CONSISTENT'
    return {'id':name,'captured_at_utc':None if time_issues else max(times)[1],
            'capture_time_issues':time_issues,'render_git_shas':sorted(known['git_sha']),
            'revision_status':revision_status,'revision_conflicts':conflicts,'states':states,
            'state_coverage':{'status':'INCOMPLETE' if missing_states else 'COMPLETE','missing_states':missing_states},
            'reference_snapshot':'CAPTURED_INPUTS' if references else 'MISSING_REFERENCE_SNAPSHOT'}


def recognition_versions(recognition):
    history=recognition.get('history',[])
    if not isinstance(history,list) or any(not isinstance(entry,dict) for entry in history):
        raise ValueError('recognition history must be a list of reviews')
    return [recognition,*history]


def load_recognition_versions(path):
    versions = recognition_versions(read(path))
    for history_index, version in enumerate(versions, start=-1):
        label = 'current review' if history_index == -1 else f'history[{history_index}]'
        positions = {}
        for position, row in enumerate(version.get('assessments', []), start=1):
            camera = row['camera']
            if camera in positions:
                raise ValueError(
                    f"duplicate recognition camera {camera!r} in {path}, {label}, "
                    f"assessments#{positions[camera]} and assessments#{position}"
                )
            positions[camera] = position
    return versions


def pixel_match(pair,review):
    return bool(review and all(valid_sha(pair.get(key)) and valid_sha(review.get(key)) and review[key]==pair[key]
                               for key in ('render_sha256','comparison_sha256')))


def review_for_pair(pair,versions,fallback):
    def assessment(version):
        if version is None:return None
        found=next((row for row in version.get('assessments',[]) if row['camera']==pair['camera']),None)
        if found is None:return None
        return {**found,'reviewed_run':version.get('reviewed_run'),'reviewed_state':version.get('reviewed_state'),
                'review_date':version.get('review_date'),'recorded_at':version.get('recorded_at'),
                'source_review':version.get('source_review')}
    for version in versions:
        row=assessment(version)
        if pixel_match(pair,row):return row
    return assessment(fallback)


def build_report(run_paths,outdir,recognition_file=None):
    paths = [Path(path) for path in run_paths]
    seen = {}
    for path in paths:
        name = run_id(path)
        # Report frame directories must also stay distinct on Windows.
        key = name.casefold()
        if key in seen:
            raise ValueError(f'duplicate report run IDs for {name!r}: {seen[key]} and {path}')
        seen[key] = path

    outdir = Path(outdir).resolve()
    # Keep verified copies on the destination volume until every run passes validation.
    staging_parent = next(parent for parent in (outdir, *outdir.parents) if parent.is_dir())
    with TemporaryDirectory(prefix='.sbs-report-', dir=staging_parent) as directory:
        return _build_report(paths, outdir, recognition_file, Path(directory))


def published_frames(manifest):
    if not manifest.exists():
        return set()
    data = read(manifest)
    if data.get('schema') != REPORT_SCHEMA:
        return set()
    frames = set()
    for run in data['runs']:
        name = run['id']
        if not re.fullmatch(r'[A-Za-z0-9_-]+', name):
            raise ValueError(f'invalid run ID in previous SBS report: {name!r}')
        for state, section in run['states'].items():
            if state not in STATES:
                raise ValueError(f'invalid state in previous SBS report: {state!r}')
            for pair in section['pairs']:
                image = pair['image']
                if image is None:
                    continue
                relative = Path('frames') / name / state / (safe_camera(pair['camera']) + '.png')
                if image != relative.as_posix():
                    raise ValueError(f'invalid image link in previous SBS report: {image!r}')
                frames.add(relative)
    return frames


def publish_report(outdir, staging, frames, metadata):
    outdir.mkdir(parents=True, exist_ok=True)
    lock = outdir / '.sbs-report.lock'
    with lock.open('x'):
        pass
    try:
        manifest = outdir / 'data.json'
        if manifest.resolve() != manifest:
            raise ValueError(f'linked SBS publication path: {manifest}')
        previous = published_frames(manifest)
        obsolete = sorted(previous - frames.keys())
        updates = dict.fromkeys(obsolete)
        updates.update(frames)
        updates.update(metadata)

        # Check the whole write set before replacing anything. Keep backups on the destination volume.
        backups = {}
        for index, (relative, source) in enumerate(updates.items()):
            target = outdir / relative
            if target.resolve() != target or (target.exists() and not target.is_file()):
                raise ValueError(f'invalid SBS publication path: {target}')
            if target.exists():
                if relative in frames and relative not in previous:
                    raise ValueError(f'SBS sheet path occupied by an unowned file: {target}')
                if source is not None:
                    backup = staging / f'backup-{index}'
                    shutil.copy2(target, backup)
                    backups[relative] = backup

        applied = []
        try:
            for index, (relative, source) in enumerate(updates.items()):
                target = outdir / relative
                if source is None:
                    if not target.exists():
                        continue
                    backup = staging / f'retired-{index}'
                    target.replace(backup)
                    backups[relative] = backup
                else:
                    target.parent.mkdir(parents=True, exist_ok=True)
                    source.replace(target)
                applied.append(relative)
        except OSError:
            for relative in reversed(applied):
                target = outdir / relative
                if relative in backups:
                    backups[relative].replace(target)
                else:
                    target.unlink()
            raise
    finally:
        lock.unlink()


def _build_report(paths, outdir, recognition_file, staging):
    recognition_path = (Path(recognition_file) if recognition_file is not None
                        else ROOT / 'Data/Regions/bialystok-industrial-c/sbs_recognition.json')
    if not recognition_path.is_file():
        raise ValueError('recognition review file required; refusing to hide existing D51 verdict')
    versions = load_recognition_versions(recognition_path)
    recognition = versions[0]
    snapshots = {}
    for path in paths:
        snapshot_path = path / 'inputs/sbs_recognition.json'
        if snapshot_path.is_file():
            snapshots[run_id(path)] = load_recognition_versions(snapshot_path)[0]

    staged_frames = {}
    runs=[collect_run(path, staged_frames, staging) for path in paths]
    time_keys = {run['id']: capture_time_key(run['captured_at_utc']) for run in runs}
    runs.sort(key=lambda run: (time_keys[run['id']] is not None, time_keys[run['id']], run['id']))
    unknown = [run['id'] for run in runs if time_keys[run['id']] is None]
    counts = Counter(key for key in time_keys.values() if key is not None)
    tied = [run['id'] for run in runs if counts[time_keys[run['id']]] > 1]
    chronology = {'status': 'UNDETERMINED' if unknown or tied else 'ORDERED',
                  'unknown_time_runs': unknown, 'tied_time_runs': tied}
    for run in runs:
        for state in run['states'].values():
            for pair in state['pairs']:
                review=review_for_pair(pair,versions,snapshots.get(run['id']))
                pair['last_recognition_review']=review
                pair['review_matches_current_pixels'] = (
                    bool(pair['image']) and pair.get('sheet_binding_status') == 'VERIFIED'
                    and pixel_match(pair, review)
                )
    trends=[]
    adjacent_runs = zip(runs, runs[1:]) if chronology['status'] == 'ORDERED' else ()
    for first,last in adjacent_runs:
        unqualified=[run['id'] for run in (first,last) if run['revision_status']!='CONSISTENT']
        for state in STATES:
            if state in first['states'] and state in last['states']:
                trend={'from':first['id'],'to':last['id'],'state':state}
                if unqualified:
                    trend.update(status='UNQUALIFIED_REVISIONS',pairs=0,unqualified_runs=unqualified)
                else:
                    trend.update(trend_between(first['states'][state]['pairs'],last['states'][state]['pairs']))
                trends.append(trend)
    data={'schema':REPORT_SCHEMA,'generated_at_utc':datetime.now(timezone.utc).isoformat(),'timezone':'Europe/Warsaw',
        'gate_note':'D51 recognisability is independent of image contrast, sky, grass tone and textures. Metrics never grant gate PASS.',
        'recognition':recognition,'runs':runs,'chronology':chronology,'trends':trends}
    serialized=json.dumps(data,ensure_ascii=False,indent=2,allow_nan=False)
    template=Path(__file__).with_name('sbs_report_template.html').read_text(encoding='utf-8-sig')
    page=template.replace('__SBS_DATA_JSON__',serialized.replace('<',r'\u003c'))
    (staging / 'data.json').write_text(serialized+'\n',encoding='utf-8')
    (staging / 'index.html').write_text(page,encoding='utf-8')
    metadata = {Path(name): staging / name for name in ('data.json', 'index.html')}
    publish_report(outdir, staging, staged_frames, metadata)
    blocked = sum(len(state['publication_blockers']) for run in runs for state in run['states'].values())
    print(f'Report: {len(runs)} runs, {len(trends)} state comparisons, {blocked} blocked sheets; {outdir / "index.html"}')
    return data
