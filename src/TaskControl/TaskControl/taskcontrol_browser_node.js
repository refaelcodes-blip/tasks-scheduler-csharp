#!/usr/bin/env node
/* TaskControl → Structured HTML (Node.js, no browser fetch issues)
 * - Reads SQLite DB (default: TaskControl.db or argv[2])
 * - Asia/Jerusalem timezone
 * - TasksTbl.Time parsed strictly dd-MM-yyyy HH:mm
 * - Other tables: generic date detection
 * - category: prefers Label, then title-like candidates
 * - content: plain text ONLY (no JSON); Content/content or candidates; else join all non-date text fields
 */

const fs = require('fs');
const path = require('path');
const Database = require('better-sqlite3');
const { DateTime } = require('luxon');

const IL_ZONE = 'Asia/Jerusalem';

const TITLE_CANDIDATES = ["title","name","task","summary","subject","caption","header","text","todo","item"];
const CONTENT_CANDIDATES = ["content","details","description","note","notes","body","message","subject","text"];
const DATE_COL_PATTERNS = /(date|due|start|end|when|time|deadline|schedule|scheduled|reminder|at|on|created|updated|timestamp|dt)/i;

const HEBREW_WEEKDAYS = {
  1: "יום שני",
  2: "יום שלישי",
  3: "יום רביעי",
  4: "יום חמישי",
  5: "יום שישי",
  6: "שבת",
  7: "יום ראשון",
};

function esc(s) {
  if (s == null) return '';
  return String(s).replace(/[&<>\"']/g, m => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[m]));
}

function toStr(v) {
  if (v == null) return '';
  if (Buffer.isBuffer(v)) return v.toString('utf8');
  return String(v);
}

function parseTasksTimeStrict(value) {
  if (value == null) return null;
  const s = toStr(value).trim();
  if (!s) return null;
  const dt = DateTime.fromFormat(s, 'dd-MM-yyyy HH:mm', { zone: IL_ZONE, setZone: true, locale: 'ru' });
  return dt.isValid ? dt : null;
}

function parseGenericDt(value) {
  if (value == null) return null;

  if (typeof value === 'number') {
    try {
      if (Math.abs(value) > 1e12) {
        const dt = DateTime.fromMillis(value, { zone: 'utc' }).setZone(IL_ZONE);
        if (dt.isValid) return dt;
      } else if (Math.abs(value) > 1e5) {
        const dt = DateTime.fromSeconds(value, { zone: 'utc' }).setZone(IL_ZONE);
        if (dt.isValid) return dt;
      }
    } catch {}
  }

  const raw = toStr(value).trim();
  if (!raw) return null;

  const isoTry = DateTime.fromISO(raw, { zone: IL_ZONE, setZone: true });
  if (isoTry.isValid) return isoTry;

  const s = raw.replace('T',' ').replace(/\//g,'-');
  const fmts = ['yyyy-MM-dd HH:mm','dd-MM-yyyy HH:mm','yyyy-MM-dd','dd-MM-yyyy','dd.MM.yyyy','yyyy.MM.dd'];
  for (const f of fmts) {
    const dt = DateTime.fromFormat(s, f, { zone: IL_ZONE, setZone: true, locale: 'ru' });
    if (dt.isValid) return dt;
  }
  return null;
}

function formatDDMMYYYY_HHMM(dt) {
  return dt.setZone(IL_ZONE).toFormat('dd-MM-yyyy HH:mm');
}

function findColCI(cols, name) {
  const n = name.toLowerCase();
  for (const c of cols) if (toStr(c).toLowerCase() === n) return c;
  return null;
}
function findAnyCI(cols, names) {
  for (const n of names) {
    const c = findColCI(cols, n);
    if (c) return c;
  }
  return null;
}

function buildRecords(db) {
  const tables = db.prepare(
    "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name;"
  ).all().map(r => r.name);

  const records = [];

  for (const t of tables) {
    let rows, cols;
    try {
      const stmt = db.prepare(`SELECT * FROM '${t}'`);
      rows = stmt.raw(true).all();                // rows as arrays
      cols = stmt.columns().map(c => c.name);     // column names
    } catch { continue; }

    if (!rows || !rows.length) continue;

    const candidateCols = cols.filter(c => DATE_COL_PATTERNS.test(toStr(c) || ''));
    const timeCol = findColCI(cols, 'Time');
    if (timeCol && !candidateCols.includes(timeCol)) candidateCols.push(timeCol);

    const title_col = findAnyCI(cols, ['label', ...TITLE_CANDIDATES]);
    const isTasksTbl = (t === 'TasksTbl');

    for (const rowArr of rows) {
      const row = Object.fromEntries(cols.map((c, i) => [c, rowArr[i]]));

      let chosen_dt = null;
      let display_when = null;

      if (isTasksTbl && timeCol) {
        const dt = parseTasksTimeStrict(row[timeCol]);
        if (dt) {
          chosen_dt = dt;
          const s = toStr(row[timeCol]).trim();
          display_when = s || formatDDMMYYYY_HHMM(dt);
        }
      }

      if (!chosen_dt) {
        for (const c of candidateCols) {
          if (isTasksTbl && c === timeCol) continue;
          const dt = parseGenericDt(row[c]);
          if (!dt) continue;
          if (!chosen_dt || dt < chosen_dt) {
            chosen_dt = dt;
            display_when = formatDDMMYYYY_HHMM(dt);
          }
        }
      }

      if (!chosen_dt) continue;

      // category
      let category = '';
      if (title_col) {
        const v = toStr(row[title_col]).trim();
        if (v) category = v;
      }
      if (!category) {
        for (const c of cols) {
          if (DATE_COL_PATTERNS.test(toStr(c) || '')) continue;
          const v = toStr(row[c]).trim();
          if (v) { category = v; break; }
        }
      }

      // content — только текст
      let content_val = '';
      const contentCol = findAnyCI(cols, CONTENT_CANDIDATES);
      if (contentCol) {
        const v = toStr(row[contentCol]).trim();
        if (v) content_val = v;
      }
      if (!content_val) {
        const parts = [];
        for (const c of cols) {
          if (DATE_COL_PATTERNS.test(toStr(c) || '')) continue;
          const v = toStr(row[c]).trim();
          if (v) parts.push(v);
        }
        content_val = parts.join(' ').trim();
      }

      records.push({
        when_dt: chosen_dt,
        when_str: display_when || formatDDMMYYYY_HHMM(chosen_dt),
        category: category || '',
        content: content_val || ''
      });
    }
  }

  // Sort ascending
  records.sort((a,b) => a.when_dt - b.when_dt);
  return records;
}

function groupByDate(records) {
  const map = new Map(); // header -> rows
  const order = [];

  for (const r of records) {
    const dt = r.when_dt.setZone(IL_ZONE);
    const header = `${HEBREW_WEEKDAYS[dt.weekday]}, ${dt.toFormat('yyyy-MM-dd')}`;
    if (!map.has(header)) { map.set(header, []); order.push(header); }
    map.get(header).push(r);
  }

  return order.map(h => [h, map.get(h)]);
}

function saveHtmlGrouped(groups, outPath) {
  const allRows = groups.flatMap(([_, rows]) => rows);
  let width_when = 10, width_cat = 8;
  for (const r of allRows) {
    width_when = Math.max(width_when, (toStr(r.when_str)).length + 1);
    width_cat  = Math.max(width_cat,  (toStr(r.category)).length + 10);
  }

  const css = `
:root { --w-when: ${width_when}ch; --w-cat: ${width_cat}ch; }
body { font-family: system-ui,-apple-system,Segoe UI,Roboto,Arial,sans-serif; margin: 24px; line-height: 1.45; direction: ltr; text-align: left; }
h2 { margin: 28px 0 8px; text-align: center; }
table { border-collapse: collapse; width: 100%; table-layout: fixed; }
th, td { border: 1px solid #ddd; padding: 8px 10px; vertical-align: top; }
th { text-align: left; background: #f6f6f6; }
tr:nth-child(even) td { background: #fafafa; }
.muted { color: #666; font-size: 12px; margin-bottom: 16px; }
.toc { margin-bottom: 16px; }
.toc-title { font-weight: 600; margin: 0 0 6px; }
.toc-list { list-style: none; padding: 0; margin: 0; display: flex; flex-wrap: wrap; gap: 8px; }
.toc-list a { text-decoration: none; border: 1px solid #ddd; padding: 4px 8px; border-radius: 6px; }
.toc-list a:hover { background: #f6f6f6; }
col.c-when { width: var(--w-when); }
col.c-cat  { width: var(--w-cat); }
col.c-content { width: auto; }
td.when, th.when, td.cat, th.cat { white-space: nowrap; }
td.content, th.content { white-space: normal; }
`;

  const anchors = groups.map(([header, rows]) => ({
    header,
    rows,
    aid: 'd-' + header.replace(/[^A-Za-z0-9]+/g, '-').replace(/^-+|-+$/g,'')
  }));

  let html = [];
  html.push(`<!DOCTYPE html>
<html lang="he" dir="ltr">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1" />
<title>משימות — תצוגה מרוכזת</title>
<style>${css}</style>
</head>
<body>
<div class="muted">Марк-ап сгенерирован в зоне Asia/Jerusalem</div>
<nav class="toc"><div class="toc-title">Dates</div><ul class="toc-list">`);

  for (const {header, aid} of anchors) {
    const m = header.match(/(\d{4}-\d{2}-\d{2})/);
    const disp = m ? m[1] : header;
    html.push(`<li><a href="#${aid}">${esc(disp)}</a></li>`);
  }
  html.push(`</ul></nav>`);

  for (const {header, rows, aid} of anchors) {
    html.push(`<h2 id="${aid}">${esc(header)}</h2>`);
    html.push(`<table>
<colgroup><col class="c-when"><col class="c-cat"><col class="c-content"></colgroup>
<thead><tr><th class="when">when_str</th><th class="cat">category</th><th class="content">content</th></tr></thead>
<tbody>`);
    for (const r of rows) {
      html.push(`<tr>
<td class="when">${esc(r.when_str)}</td>
<td class="cat">${esc(r.category)}</td>
<td class="content">${esc(r.content)}</td>
</tr>`);
    }
    html.push(`</tbody></table>`);
  }

  html.push(`</body></html>`);
  fs.writeFileSync(outPath, html.join('\n'), { encoding: 'utf8' });
}

function main() {
  const scriptDir = process.cwd();
  const dbPath = process.argv[2] ? path.resolve(process.argv[2]) : path.join(scriptDir, 'TaskControl.db');
  if (!fs.existsSync(dbPath)) {
    console.error(`ERROR: DB not found: ${dbPath}`);
    process.exit(1);
  }

  const db = new Database(dbPath, { readonly: true });
  const records = buildRecords(db);
  const groups = groupByDate(records);
  const outPath = path.join(scriptDir, 'TaskControl_structured.html');
  saveHtmlGrouped(groups, outPath);
  console.log(`OK: ${outPath}`);
}

if (require.main === module) main();
