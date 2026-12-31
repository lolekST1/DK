// What the workflow lets in: node Tools/n8n/check.mjs
import assert from 'node:assert';
import { readFileSync } from 'node:fs';

const flow = JSON.parse(readFileSync(new URL('grimburrow-raport.json', import.meta.url), 'utf8'));
const run = new Function('$input', '$getWorkflowStaticData', flow.nodes[1].parameters.jsCode);
const kept = {};
const post = body => run({ first: () => ({ json: { body } }) }, () => kept);

const id = 'a'.repeat(32), report = 'Raport z partii, Grimburrow 1\nJaskinia, Leniwy\nPrzegrana\n';
assert.deepEqual(post({ id, report })[0].json, { partia: id, mapa: 'Jaskinia, Leniwy', wynik: 'Przegrana', raport: report });
assert.equal(post({ id, report: 'Play report, Grimburrow 1' }).length, 1);
for (const bad of [undefined, {}, { id }, { id: 'x', report }, { id, report: 'Buy now' }, { id, report: report + 'x'.repeat(60000) }, { id: { a: 1 }, report }])
  assert.equal(post(bad).length, 0);

for (let i = 0; i < 400; i++) post({ id, report });
assert.equal(post({ id, report }).length, 0, 'a day has an end');
kept.day = '2000-01-01';
assert.equal(post({ id, report }).length, 1, 'and the next one starts anew');
console.log('ok');
