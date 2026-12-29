import assert from 'node:assert/strict';
import { mkdtempSync, readFileSync, readdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { build, flatten, validate } from './build-localization.mjs';

test('flattens nested groups', () => {
  assert.deepEqual(flatten({ Menu: { Play: 'Go', Sub: { A: 1 } } }), { 'Menu/Play': 'Go', 'Menu/Sub/A': '1' });
});

test('accepts matching languages', () => {
  assert.deepEqual(validate({ en: { a: 'Hi {0} {1:N0}' }, uk: { A: '{1} привіт {0}' } }), []);
});

test('reports every kind of mistake', () => {
  assert.match(validate({ ua: { a: 'x' } })[0], /ISO 639-1/);
  assert.match(validate({ en: { a: 'x', b: 'y' }, uk: { a: 'x' } })[0], /uk: b is not translated/);
  assert.match(validate({ en: { a: 'x' }, uk: { a: ' ' } })[0], /not translated/);
  assert.match(validate({ en: { a: '{0}' }, uk: { a: '{1}' } })[0], /placeholders differ/);
  assert.match(validate({ en: { a: '{0' } })[0], /broken placeholder/);
  assert.match(validate({ en: { a: 'x', A: 'y' } })[0], /duplicate key/);
  assert.match(validate({})[0], /no languages/);
});

test('changes only the hash of the edited language', () => {
  const folder = mkdtempSync(join(tmpdir(), 'loc-'));
  const first = build({ en: { a: 'x' }, uk: { a: 'y' } }, folder);
  const second = build({ en: { a: 'x' }, uk: { a: 'z' } }, folder);
  assert.equal(first.en, second.en);
  assert.notEqual(first.uk, second.uk);
  assert.deepEqual(readdirSync(join(folder, 'strings')).sort(), [`en.${second.en}.json`, `uk.${second.uk}.json`]);
  assert.deepEqual(JSON.parse(readFileSync(join(folder, 'manifest.json'), 'utf8')), second);
});
