import { createHash } from 'node:crypto';
import { mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

const languageNames = new Intl.DisplayNames(['en'], { type: 'language', fallback: 'none' });

export function flatten(node, prefix = '', output = {}) {
  for (const [name, value] of Object.entries(node)) {
    const key = prefix ? `${prefix}/${name}` : name;
    if (value !== null && typeof value === 'object') flatten(value, key, output);
    else output[key] = value === null ? '' : String(value);
  }
  return output;
}

function placeholders(text) {
  return [...new Set([...text.matchAll(/\{(\d+)[^{}]*\}/g)].map((match) => match[1]))].sort().join(',');
}

function hasBrokenBraces(text) {
  return /[{}]/.test(text.replace(/\{\{|\}\}/g, '').replace(/\{\d+[^{}]*\}/g, ''));
}

export function validate(languages) {
  const errors = [];
  const codes = Object.keys(languages);
  if (codes.length === 0) return ['The source contains no languages'];

  const reference = new Map();
  for (const code of codes) {
    if (!/^[a-z]{2}$/.test(code) || !languageNames.of(code)) errors.push(`${code}: not an ISO 639-1 language code`);

    const seen = new Set();
    for (const [key, text] of Object.entries(languages[code])) {
      const id = key.toLowerCase();
      if (seen.has(id)) errors.push(`${code}: duplicate key ${key}`);
      seen.add(id);
      if (!reference.has(id)) reference.set(id, { key, code, text });
    }
  }

  for (const code of codes) {
    const texts = new Map(Object.entries(languages[code]).map(([key, text]) => [key.toLowerCase(), text]));
    for (const [id, expected] of reference) {
      const text = texts.get(id);
      if (text === undefined || text.trim() === '') errors.push(`${code}: ${expected.key} is not translated`);
      else if (hasBrokenBraces(text)) errors.push(`${code}: ${expected.key} has a broken placeholder`);
      else if (placeholders(text) !== placeholders(expected.text))
        errors.push(`${code}: ${expected.key} placeholders differ from ${expected.code}`);
    }
  }
  return errors;
}

export function build(source, outputFolder) {
  const languages = Object.fromEntries(Object.entries(source).map(([code, node]) => [code, flatten(node)]));
  const errors = validate(languages);
  if (errors.length > 0) throw new Error(errors.join('\n'));

  const stringsFolder = join(outputFolder, 'strings');
  rmSync(stringsFolder, { recursive: true, force: true });
  mkdirSync(stringsFolder, { recursive: true });

  const manifest = {};
  for (const [code, strings] of Object.entries(languages)) {
    const json = JSON.stringify(strings);
    manifest[code] = createHash('sha256').update(json).digest('hex').slice(0, 16);
    writeFileSync(join(stringsFolder, `${code}.${manifest[code]}.json`), json);
  }
  writeFileSync(join(outputFolder, 'manifest.json'), JSON.stringify(manifest));
  return manifest;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const [input, output] = process.argv.slice(2);
  try {
    console.log('Built', build(JSON.parse(readFileSync(input, 'utf8')), output));
  } catch (error) {
    console.error(`Localization is invalid:\n${error.message}`);
    process.exit(1);
  }
}
