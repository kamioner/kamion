"""B-238: offline publication requires a nonblank photo author."""
import json

from test_sbs_report import fixture_run, report


def test_report_withdraws_pair_when_snapshot_author_is_whitespace(tmp_path):
    run = fixture_run(tmp_path)
    snapshot = run / 'inputs/sbs_references.json'
    review = tmp_path / 'review.json'
    review.write_text('{"gate_result":"FAIL"}', encoding='utf-8')
    out = tmp_path / 'out'

    def publish(author):
        ref = {'camera': 'sbs-test', 'author': author, 'license': 'CC0',
               'page_url': 'https://example.com/photo'}
        snapshot.write_text(json.dumps({'references': [ref]}), encoding='utf-8')
        data = report.build_report([run], out, review)
        return data['runs'][0]['states']['Low-clear']

    def target_pair(state):
        return next(row for row in state['pairs'] if row['camera'] == 'sbs-test')

    published = target_pair(publish('Autor testowy'))
    assert (published['author'], published['license'], published['source_url']) == (
        'Autor testowy', 'CC0', 'https://example.com/photo',
    )
    frame = out / published['image']
    assert frame.is_file()

    state = publish('  \t ')
    assert state['publication_blockers'] == {'sbs-test': ['MISSING_AUTHOR']}
    blocked = target_pair(state)
    assert blocked['image'] is None
    assert not frame.exists()
