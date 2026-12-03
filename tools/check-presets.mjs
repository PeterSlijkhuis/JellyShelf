// Runs the seasonal preset words from configPage.html against real TVDB movies (tools/preset-fixtures.json).
// Same rule as RuleEvaluator: title/tag words OR plot words, each matched at the start of a word, case-insensitive.
// Usage: node tools/check-presets.mjs
import { readFileSync } from 'node:fs';

const html = readFileSync('Jellyfin.Plugin.JellyShelf/Configuration/configPage.html', 'utf8');
const m = html.match(/var PRESETS = (\[[\s\S]*?\n {16}\]);/);
if (!m) { console.error('PRESETS not found in configPage.html'); process.exit(2); }
const presets = new Function('return ' + m[1])().filter(p => p.title || p.plot);
const fixtures = JSON.parse(readFileSync('tools/preset-fixtures.json', 'utf8'));

const esc = w => w.trim().replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
const starts = (text, words) => (words || []).some(w => new RegExp('\\b' + esc(w), 'i').test(text || ''));

let bad = 0;
for (const f of fixtures) {
  const got = presets.filter(p => starts(f.title, p.title) || starts(f.overview, p.plot)).map(p => p.label).sort();
  const want = [...f.expect].sort();
  if (JSON.stringify(got) !== JSON.stringify(want)) {
    bad++;
    console.log(`MISMATCH tvdb ${f.tvdb} ${f.title}: want [${want}] got [${got}]${f.note ? ' (' + f.note + ')' : ''}`);
  }
}
console.log(`${fixtures.length - bad}/${fixtures.length} fixtures as expected`);
process.exit(bad ? 1 : 0);
