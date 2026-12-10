"""SBS image measurements and hash-bound manual sample annotations (not a D51 gate)."""
from __future__ import annotations
from fractions import Fraction
import hashlib
import json
import math
import numpy as np
from PIL import Image, ImageDraw

DEFINITION = 'srgb-luma-v3-width1280-gradient640-mask-aware'
MIN_SAMPLE_PIXELS = 32
LUMA_WEIGHTS = np.array([0.2126, 0.7152, 0.0722])


def digest_json(value):
    return hashlib.sha256(json.dumps(value,sort_keys=True,separators=(',',':'),ensure_ascii=False).encode('utf-8')).hexdigest()


def valid_sha(value):
    return isinstance(value,str) and len(value)==64 and all(c in '0123456789abcdef' for c in value.lower())


def _has_polygon_area(polygon):
    if len(polygon) < 3 or any(
        len(point) != 2 or any(
            isinstance(value, bool) or not isinstance(value, (int, float))
            or not math.isfinite(value) or not 0 <= value <= 1
            for value in point
        )
        for point in polygon
    ):
        raise ValueError('mask polygons require >=3 normalized finite points')
    # Use the decimal coordinates exactly so cancellation cannot turn a line
    # into a sample or erase the area of a very narrow polygon.
    points = [(Fraction(str(x)), Fraction(str(y))) for x, y in polygon]
    twice_area = sum(
        x0 * y1 - x1 * y0
        for (x0, y0), (x1, y1) in zip(points, points[1:] + points[:1])
    )
    return twice_area != 0


def polygon_mask(polygons,size):
    mask=Image.new('1',size)
    draw=ImageDraw.Draw(mask)
    for polygon in polygons:
        if _has_polygon_area(polygon):
            draw.polygon([(x*(size[0]-1),y*(size[1]-1)) for x,y in polygon],fill=1)
    return np.asarray(mask,dtype=bool)


def roi_stats(luma,mask):
    values=luma[mask]
    if not values.size:return {'pixels':0,'mean':None,'std':None,'p10':None,'p90':None,'rms_contrast':None}
    mean=float(values.mean());std=float(values.std())
    return {'pixels':int(values.size),'mean':round(mean,3),'std':round(std,3),
            'p10':round(float(np.percentile(values,10)),3),'p90':round(float(np.percentile(values,90)),3),
            'rms_contrast':round(std/mean,6) if mean else None}


def _resize_with_valid_pixels(image, size, valid):
    if image.size == size:
        return image, valid
    if valid.all():
        resized = image.resize(size, Image.Resampling.LANCZOS)
        return resized, np.ones((size[1], size[0]), dtype=bool)

    # Normalize each filtered channel by the surviving filter weight. Bilinear
    # weights stay nonnegative even where only a thin sliver of the mask survives.
    weights = np.asarray(Image.fromarray(valid.astype(np.float32)).resize(size, Image.Resampling.BILINEAR))
    supported = weights > 0
    pixels = np.asarray(image)
    resized = np.zeros((*weights.shape, 3), dtype=np.uint8)
    for channel in range(3):
        weighted = Image.fromarray(pixels[:, :, channel].astype(np.float32) * valid)
        sums = np.asarray(weighted.resize(size, Image.Resampling.BILINEAR))
        resized[supported, channel] = np.rint(sums[supported] / weights[supported]).astype(np.uint8)
    return Image.fromarray(resized), supported


def image_measurements(im,horizon,authored_masks=None):
    source_size = im.size
    im = im.convert('RGB')
    masks = authored_masks if authored_masks is not None else {}
    unknown = set(masks) - {'sky', 'asphalt', 'exclude'}
    if unknown:
        raise ValueError(f'unknown mask labels: {sorted(unknown)}')
    exclusions = masks.get('exclude', [])
    source_valid = ~polygon_mask(exclusions, source_size)
    valid = source_valid
    if im.width > 1280:
        size = (1280, max(1, round(im.height * 1280 / im.width)))
        im, supported = _resize_with_valid_pixels(im, size, source_valid)
        valid = ~polygon_mask(exclusions, size) & supported
    if not valid.any():
        raise ValueError('mask excludes every analysis pixel')

    a=np.asarray(im,dtype=float);luma=a@LUMA_WEIGHTS;yy,xx=np.indices(luma.shape)
    sky=(yy<luma.shape[0]*horizon)&(luma>115)&(a[:,:,2]>=a[:,:,0]*0.95)
    asphalt=(yy>luma.shape[0]*max(horizon,0.55))&(xx>luma.shape[1]*0.2)&(xx<luma.shape[1]*0.8)&(np.ptp(a,axis=2)<35)&(luma>25)&(luma<180)
    method='WORKING_VALUE RGB/position heuristic, not semantic ground truth'
    if 'sky' in masks or 'asphalt' in masks:
        sky=polygon_mask(masks.get('sky',[]),im.size)
        asphalt=polygon_mask(masks.get('asphalt',[]),im.size)
        if np.any(sky&asphalt):raise ValueError('sky/asphalt masks overlap')
        method='authored normalized polygons; manual samples, not semantic ground truth'
    elif exclusions:
        method+='; authored exclusions'
    sky=sky&valid;asphalt=asphalt&valid
    hist=np.histogram(luma[valid],bins=32,range=(0,256))[0]
    whole=roi_stats(luma,valid);sky_stats=roi_stats(luma,sky);asphalt_stats=roi_stats(luma,asphalt)
    low,high=[float(v) for v in np.percentile(luma[valid],[5,95])]
    gw=min(640,im.width);gh=max(1,round(im.height*gw/im.width))
    gradient_image, supported = _resize_with_valid_pixels(im, (gw, gh), valid)
    probe = np.asarray(gradient_image, dtype=float) @ LUMA_WEIGHTS
    vmask = np.asarray(Image.fromarray(valid).resize((gw,gh),Image.Resampling.NEAREST), dtype=bool) & supported
    gradient_sum=0.0;gradient_count=0
    for axis in (0,1):
        if probe.shape[axis]<2:continue
        deltas=np.abs(np.diff(probe,axis=axis))
        pairs=(vmask[:-1,:]&vmask[1:,:]) if axis==0 else (vmask[:,:-1]&vmask[:,1:])
        gradient_sum+=float(deltas[pairs].sum());gradient_count+=int(pairs.sum())
    sky_luma=sky_stats['mean'];asphalt_luma=asphalt_stats['mean']
    return {'definition':DEFINITION,'source_size_px':list(source_size),'analysis_size_px':list(im.size),
        'analyzed_pixels':whole['pixels'],'excluded_fraction':round(float((~valid).mean()),6),
        'luma_mean_srgb':whole['mean'],'luma_std_srgb':whole['std'],'luma_p05_srgb':round(low,3),'luma_p95_srgb':round(high,3),
        'rms_contrast_srgb':whole['rms_contrast'],'robust_michelson_srgb':round((high-low)/(high+low),6) if high+low else None,
        'mean_gradient_srgb_640':round(gradient_sum/gradient_count,6) if gradient_count else None,
        'gradient_pair_count':gradient_count,'gradient_width_px':gw,
        'histogram_32':hist.tolist(),'sky_fraction_estimate':round(float(sky.mean()),5),
        'asphalt_fraction_estimate':round(float(asphalt.mean()),5),
        'sky_asphalt_ratio_estimate':round(float(sky.sum()/asphalt.sum()),5) if asphalt.any() else None,
        'sky_asphalt_area_ratio_estimate':round(float(sky.sum()/asphalt.sum()),5) if asphalt.any() else None,
        'sky_luma_mean_srgb_estimate':sky_luma,'asphalt_luma_mean_srgb_estimate':asphalt_luma,
        'sky_asphalt_luma_ratio_estimate':round(sky_luma/asphalt_luma,5) if sky_luma is not None and asphalt_luma else None,
        'sky_samples':sky_stats,'asphalt_samples':asphalt_stats,'mask_method':method}


def _image_pair_key(photo_sha, render_sha):
    if not valid_sha(photo_sha) or not valid_sha(render_sha):
        return None
    return photo_sha.lower(), render_sha.lower()


def _paired_annotation(annotations,ref,render_sha,lighting):
    candidates=[a for a in annotations if a.get('camera')==ref['camera']]
    result={'status':'STALE' if candidates else 'UNANNOTATED','use':False,'masks':None,'mask_signature':None}
    pair = _image_pair_key(ref.get('comparison_sha256'), render_sha)
    if pair is None:return {**result,'status':'UNBOUND_IMAGES'}
    matching = [
        a for a in candidates
        if _image_pair_key(a.get('comparison_sha256'), a.get('render_sha256')) == pair
    ]
    if not matching:return result
    if len(matching)!=1:raise ValueError('duplicate photometry annotation for the same image pair')
    record=matching[0];masks=record.get('masks')
    if not isinstance(masks,dict) or set(masks)!={'photo','render'}:raise ValueError('photometry needs photo/render masks')
    invalid_polygons = []
    for panel in ('photo','render'):
        if not {'sky','asphalt'}<=set(masks[panel]):raise ValueError('photometry needs both sky and asphalt samples')
        for label, polygons in masks[panel].items():
            for index, polygon in enumerate(polygons):
                if not _has_polygon_area(polygon):
                    invalid_polygons.append(f'{panel}.{label}[{index}] has zero area')
    review_note = record.get('review_note', '')
    result.update(masks=masks,mask_signature=digest_json(masks),review_note=review_note)
    if invalid_polygons:
        return {**result, 'status': 'INVALID_MASK_GEOMETRY', 'invalid_polygons': invalid_polygons}
    if ref.get('pose_confidence') not in ('A','B'):return {**result,'status':'EXCLUDED_POSE'}
    if record.get('reviewed') is not True:return {**result,'status':'UNREVIEWED'}
    if not isinstance(review_note, str) or not review_note.strip():
        return {**result, 'status': 'MISSING_REVIEW_NOTE'}
    if lighting not in ('clear','overcast','lowsun','dusk') or record.get('reference_lighting')!=lighting:
        return {**result,'status':'LIGHTING_MISMATCH'}
    return {**result,'status':None}


def paired_photometry(annotations, ref, render_sha, lighting, *, photo, render):
    """Measure both panels and qualify reviewed masks using their measured coverage."""
    annotation = _paired_annotation(annotations, ref, render_sha, lighting)
    masks = annotation['masks'] or ref.get('authored_overrides', {}).get('masks', {})
    horizon = ref['horizon_y_fraction']
    panels = {}
    for panel, image in (('photo', photo), ('render', render)):
        try:
            panels[panel] = image_measurements(image, horizon, masks.get(panel))
        except ValueError as exc:
            raise ValueError(f"{ref['camera']}: {panel}: {exc}") from exc
    if annotation['status'] is None:
        enough_pixels = all(
            panel[sample]['pixels'] >= MIN_SAMPLE_PIXELS
            for panel in panels.values()
            for sample in ('sky_samples', 'asphalt_samples')
        )
        annotation['status'] = 'REVIEWED_SAMPLES' if enough_pixels else 'INSUFFICIENT_SAMPLE_PIXELS'
        annotation['use'] = enough_pixels
    return annotation, panels


def camera_signature(camera):
    if camera is None:return None
    return digest_json({key:camera.get(key) for key in ('pos','look_at','fov_deg','type','seat')})
