"""SBS metric semantics: contrast, exclusions and exact pixel-bound sample eligibility."""
from pathlib import Path
import sys
import numpy as np
import pytest
from PIL import Image
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'tools/refs'))
import sbs_photometry as photometry
from sbs_report import trend_between


def annotation():
    top=[[0,0],[1,0],[1,0.3],[0,0.3]]
    bottom=[[0,0.7],[1,0.7],[1,1],[0,1]]
    return {'camera':'sbs-test','comparison_sha256':'a'*64,'render_sha256':'b'*64,'reference_lighting':'clear',
            'reviewed':True,'review_note':'Manual image check, diagnostic samples only.',
            'masks':{side:{'sky':[top],'asphalt':[bottom]} for side in ('photo','render')}}


def measure_pair(records, ref, render_sha='b'*64, lighting='clear', size=(100, 100)):
    photo = Image.new('RGB', size, 'gray')
    render = Image.new('RGB', size, 'silver')
    return photometry.paired_photometry(
        records, {**ref, 'horizon_y_fraction': 0.5}, render_sha, lighting, photo=photo, render=render,
    )


def test_uniform_frame_has_no_contrast_or_gradient():
    result=photometry.image_measurements(Image.new('RGB',(100,100),(128,128,128)),0.5)
    assert result['luma_mean_srgb']==128 and result['rms_contrast_srgb']==0
    assert result['robust_michelson_srgb']==0 and result['mean_gradient_srgb_640']==0
    assert result['gradient_pair_count'] == 2 * 100 * 99
    assert sum(result['histogram_32'])==10000


@pytest.mark.parametrize(('size', 'band_width', 'native_pairs', 'sample_counts'), [
    ((640, 40), 1, 0, (10, 11)),
    ((1280, 80), 2, 159, (40, 42)),
])
def test_missing_gradient_pairs_preserve_sky_and_asphalt(size, band_width, native_pairs, sample_counts):
    width, height = size
    left = 200
    right = left + band_width

    def normalized(points):
        return [(min(x + 0.125, width - 1) / (width - 1),
                 min(y + 0.125, height - 1) / (height - 1)) for x, y in points]

    masks = {
        'exclude': [
            normalized([(0, 0), (left - 1, 0), (left + height - 2, height - 1), (0, height - 1)]),
            normalized([(right, 0), (width - 1, 0), (width - 1, height - 1), (right + height - 1, height - 1)]),
        ],
        'sky': [[(0, 0), (1, 0), (1, 0.25), (0, 0.25)]],
        'asphalt': [[(0, 0.75), (1, 0.75), (1, 1), (0, 1)]],
    }
    valid = ~photometry.polygon_mask(masks['exclude'], size)
    assert (valid[:-1] & valid[1:]).sum() + (valid[:, :-1] & valid[:, 1:]).sum() == native_pairs

    image = Image.new('RGB', size, (100, 100, 100))
    result = photometry.image_measurements(image, 0.5, masks)
    assert result['analysis_size_px'] == list(size)
    assert result['gradient_width_px'] == 640
    assert result['gradient_pair_count'] == 0
    assert result['mean_gradient_srgb_640'] is None
    assert result['analyzed_pixels'] == height * band_width
    assert (result['sky_samples']['pixels'], result['asphalt_samples']['pixels']) == sample_counts


def test_two_level_frame_has_measurable_contrast():
    pixels=np.zeros((100,100,3),dtype='uint8');pixels[:50]=255
    result=photometry.image_measurements(Image.fromarray(pixels),0.5)
    assert result['rms_contrast_srgb']==1 and result['robust_michelson_srgb']==1
    assert result['mean_gradient_srgb_640']>0


def test_vehicle_hood_exclusion_removes_histogram_and_gradient_bias():
    pixels=np.zeros((100,100,3),dtype='uint8');pixels[:60]=200
    exclude=[[0,0.6],[1,0.6],[1,1],[0,1]]
    result=photometry.image_measurements(Image.fromarray(pixels),0.5,{'exclude':[exclude]})
    assert result['luma_mean_srgb']==200 and result['rms_contrast_srgb']==0
    assert result['mean_gradient_srgb_640']==0
    assert 0.38<=result['excluded_fraction']<=0.42
    assert sum(result['histogram_32'])==result['analyzed_pixels']


@pytest.mark.parametrize('width', [960, 1600])
def test_excluded_source_pixels_cannot_affect_resampled_metrics(width):
    size = (width, 240)
    neutral = Image.new('RGB', size, (100, 100, 100))
    cutoff = width // 2
    x = cutoff / (width - 1)
    masks = {
        'exclude': [[(x, 0), (1, 0), (1, 1), (x, 1)]],
        'sky': [[(0, 0), (1, 0), (1, 0.3), (0, 0.3)]],
        'asphalt': [[(0, 0.7), (1, 0.7), (1, 1), (0, 1)]],
    }
    changed = neutral.copy()
    changed.paste((255, 255, 255), (cutoff, 0, width, size[1]))
    baseline = photometry.image_measurements(neutral, 0.5, masks)
    assert photometry.image_measurements(changed, 0.5, masks) == baseline
    assert baseline['mean_gradient_srgb_640'] == 0
    assert baseline['analyzed_pixels'] > 0

    changed.paste((180, 180, 180), (0, 0, cutoff // 2, size[1]))
    result = photometry.image_measurements(changed, 0.5, masks)
    assert result['analyzed_pixels'] == baseline['analyzed_pixels']
    assert result['luma_mean_srgb'] > baseline['luma_mean_srgb']
    assert result['mean_gradient_srgb_640'] > baseline['mean_gradient_srgb_640']


@pytest.mark.parametrize('size', [(10, 10), (1600, 240)])
def test_excluding_every_pixel_is_an_error(size):
    with pytest.raises(ValueError,match='every analysis pixel'):
        photometry.image_measurements(Image.new('RGB', size, 'white'),0.5,{'exclude':[[[0,0],[1,0],[1,1],[0,1]]]})


def test_large_input_uses_declared_common_analysis_resolution():
    result=photometry.image_measurements(Image.new('RGB',(2560,1440),(100,100,100)),0.5)
    assert result['analysis_size_px']==[1280,720] and result['gradient_width_px']==640
    assert result['definition']==photometry.DEFINITION


def test_reviewed_matching_samples_are_diagnostics_not_pose_approval():
    ref={'camera':'sbs-test','comparison_sha256':'a'*64,'pose_confidence':'B','photometric_use':False}
    result, panels = measure_pair([annotation()], ref)
    assert result['status']=='REVIEWED_SAMPLES' and result['use']
    assert len(result['mask_signature'])==64
    assert ref['pose_confidence']=='B' and ref['photometric_use'] is False
    for panel in panels.values():
        assert panel['sky_samples']['pixels'] == 3000
        assert panel['asphalt_samples']['pixels'] == 3100


@pytest.mark.parametrize('lighting', ['clear', 'overcast'])
@pytest.mark.parametrize(('note_field', 'eligible'), [
    ({}, False),
    ({'review_note': ''}, False),
    ({'review_note': ' \t\r\n'}, False),
    ({'review_note': '\u00a0'}, False),
    ({'review_note': None}, False),
    ({'review_note': True}, False),
    ({'review_note': False}, False),
    ({'review_note': 1}, False),
    ({'review_note': []}, False),
    ({'review_note': ['checked']}, False),
    ({'review_note': {'text': 'checked'}}, False),
    ({'review_note': 'checked'}, True),
    ({'review_note': '\u00a0 checked \t\n'}, True),
])
def test_review_note_must_be_nonblank_text(lighting, note_field, eligible):
    ref = {'camera': 'sbs-test', 'comparison_sha256': 'a' * 64, 'pose_confidence': 'B'}
    record = {**annotation(), 'reference_lighting': lighting}
    baseline, baseline_panels = measure_pair([record], ref, lighting=lighting)
    assert baseline['status'] == 'REVIEWED_SAMPLES' and baseline['use'] is True
    del record['review_note']
    record.update(note_field)

    result, panels = measure_pair([record], ref, lighting=lighting)

    assert panels == baseline_panels
    assert result['mask_signature'] == baseline['mask_signature']
    assert result['status'] == ('REVIEWED_SAMPLES' if eligible else 'MISSING_REVIEW_NOTE')
    assert result['use'] is eligible


@pytest.mark.parametrize(('photo_sha', 'render_sha'), [
    ('A'*64, 'b'*64),
    ('a'*64, 'B'*64),
    ('Aa'*32, 'bB'*32),
])
def test_digest_case_preserves_reviewed_masks(photo_sha, render_sha):
    ref = {'camera': 'sbs-test', 'comparison_sha256': 'a'*64, 'pose_confidence': 'B'}
    baseline = measure_pair([annotation()], ref)
    assert baseline[0]['status'] == 'REVIEWED_SAMPLES'

    record = {**annotation(), 'comparison_sha256': photo_sha, 'render_sha256': render_sha}
    assert measure_pair([record], ref) == baseline
    assert measure_pair([annotation()], {**ref, 'comparison_sha256': photo_sha}, render_sha) == baseline


@pytest.mark.parametrize('field', ['comparison_sha256', 'render_sha256'])
@pytest.mark.parametrize('digest', ['1' + 'a'*63, 'g'*64, None])
def test_changed_or_invalid_annotation_digest_is_stale(field, digest):
    ref = {'camera': 'sbs-test', 'comparison_sha256': 'a'*64, 'pose_confidence': 'B'}
    record = {**annotation(), field: digest}
    result, _ = measure_pair([record], ref)
    assert result['status'] == 'STALE'
    assert result['mask_signature'] is None


@pytest.mark.parametrize('side', ['photo', 'render'])
@pytest.mark.parametrize('failure', ['empty', 'excluded'])
def test_reviewed_samples_require_coverage_in_each_panel(side, failure):
    ref = {'camera': 'sbs-test', 'comparison_sha256': 'a'*64, 'pose_confidence': 'B'}
    record = annotation()
    masks = record['masks'][side]
    if failure == 'empty':
        masks['sky'] = []
        masks['asphalt'] = []
    else:
        masks['exclude'] = masks['asphalt']
    result, panels = measure_pair([record], ref)
    assert result['status'] == 'INSUFFICIENT_SAMPLE_PIXELS'
    assert result['use'] is False
    assert panels[side]['asphalt_samples']['pixels'] == 0
    assert panels[side]['sky_samples']['pixels'] == (0 if failure == 'empty' else 3000)
    other_side = 'render' if side == 'photo' else 'photo'
    assert panels[other_side]['asphalt_samples']['pixels'] == 3100


@pytest.mark.parametrize(('side', 'label', 'polygon'), [
    ('photo', 'sky', [(0.2, 0.1), (0.4, 0.2), (0.6, 0.3)]),
    ('render', 'asphalt', [(0.2, 0.8), (0.4, 0.8), (0.6, 0.8)]),
    ('photo', 'asphalt', [(0.3, 0.8)] * 3),
    ('render', 'sky', [(0.3, 0.2)] * 3),
])
def test_zero_area_authored_polygon_cannot_enter_trend(side, label, polygon):
    ref = {'camera': 'sbs-test', 'comparison_sha256': 'a'*64, 'pose_confidence': 'B'}
    record = annotation()
    record['masks'][side][label] = [polygon]
    rows = []
    for render_sha in ('b'*64, 'c'*64):
        bound_record = {**record, 'render_sha256': render_sha}
        result, panels = measure_pair([bound_record], ref, render_sha)
        assert result['status'] == 'INVALID_MASK_GEOMETRY'
        assert result['use'] is False
        assert result['invalid_polygons'] == [f'{side}.{label}[0] has zero area']
        assert panels[side][f'{label}_samples']['pixels'] == 0
        other_side = 'render' if side == 'photo' else 'photo'
        assert panels[other_side][f'{label}_samples']['pixels'] >= photometry.MIN_SAMPLE_PIXELS
        rows.append({
            **ref, **panels, 'pose_signature': 'd'*64, 'metric_definition': photometry.DEFINITION,
            'tier': 'High', 'lighting': 'clear', 'photometric_use': result['use'],
            'photometry': result, 'mask_signature': result['mask_signature'],
        })
    trend = trend_between([rows[0]], [rows[1]])
    assert trend['pairs'] == 0
    assert trend['skipped'] == {'UNQUALIFIED_SAMPLES': 1}


def test_very_narrow_polygon_with_reverse_winding_can_qualify():
    ref = {'camera': 'sbs-test', 'comparison_sha256': 'a'*64, 'pose_confidence': 'B'}
    record = annotation()
    record['masks']['photo']['asphalt'] = [[(0.4375, 0.875), (0.5625, 0.875),
                                           (0.5625, 0.8749999999999999), (0.4375, 0.8749999999999999)]]
    result, panels = measure_pair([record], ref, size=(1280, 720))
    assert result['status'] == 'REVIEWED_SAMPLES'
    assert panels['photo']['asphalt_samples']['pixels'] == 161


@pytest.mark.parametrize('coverage, eligible', [(31, False), (32, True)])
def test_reviewed_sample_threshold_uses_resized_analysis_pixels(coverage, eligible):
    ref = {'camera': 'sbs-test', 'comparison_sha256': 'a'*64, 'pose_confidence': 'B'}
    record = annotation()
    # This rectangle spans exactly one raster row at 1280 × 72.
    x0, x1 = 0.25 / 1279, (coverage + 5.25) / 1279
    y0, y1 = 0.25 / 71, 0.75 / 71
    record['masks']['photo']['sky'] = [[[x0,y0], [x1,y0], [x1,y1], [x0,y1]]]
    assert photometry.polygon_mask(record['masks']['photo']['sky'], (1280, 72)).sum() == coverage + 6
    cutoff = (coverage + 0.5) / 1279
    record['masks']['photo']['exclude'] = [[[cutoff, 0], [1, 0], [1, 1], [cutoff, 1]]]
    result, panels = measure_pair([record], ref, size=(2560, 144))
    assert panels['photo']['analysis_size_px'] == [1280, 72]
    assert panels['photo']['sky_samples']['pixels'] == coverage
    assert result['use'] is eligible
    assert result['status'] == ('REVIEWED_SAMPLES' if eligible else 'INSUFFICIENT_SAMPLE_PIXELS')


@pytest.mark.parametrize('condition,expected',[('pose','EXCLUDED_POSE'),('lighting','LIGHTING_MISMATCH'),('review','UNREVIEWED'),('note','MISSING_REVIEW_NOTE'),('pixels','STALE')])
def test_ineligible_samples_do_not_enter_photometric_trends(condition,expected):
    ref={'camera':'sbs-test','comparison_sha256':'a'*64,'pose_confidence':'B'};record=annotation();lighting='clear';render='b'*64
    if condition=='pose':ref['pose_confidence']='C'
    if condition=='lighting':lighting='overcast'
    if condition=='review':record['reviewed']=False
    if condition=='note':record['review_note']=''
    if condition=='pixels':render='c'*64
    result, _ = measure_pair([record], ref, render, lighting)
    assert result['status']==expected and not result['use']


@pytest.mark.parametrize(('photo_sha', 'render_sha'), [
    ('a'*64, 'b'*64),
    ('A'*64, 'b'*64),
    ('a'*64, 'B'*64),
    ('Aa'*32, 'bB'*32),
])
def test_duplicate_samples_are_rejected(photo_sha, render_sha):
    ref={'camera':'sbs-test','comparison_sha256':'a'*64,'pose_confidence':'B'}
    record = {**annotation(), 'comparison_sha256': photo_sha, 'render_sha256': render_sha}
    with pytest.raises(ValueError, match='duplicate photometry annotation for the same image pair'):
        measure_pair([annotation(), record], ref)


def test_camera_fingerprint_tracks_geometry_not_labels():
    camera={'pos':[1,2,3],'look_at':[4,5,6],'fov_deg':60,'type':'persp','seat':'file','pose_confidence':'C'}
    before=photometry.camera_signature(camera)
    camera['pose_confidence']='B';assert photometry.camera_signature(camera)==before
    camera['pos']=[2,2,3];assert photometry.camera_signature(camera)!=before
