#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
taskcontrol.py — build a structured HTML of ALL tasks (no end-date limit).

Adds:
• Clickable index (TOC) at the top linking to each date section.
• Left-to-Right layout, date-only headers (YYYY-MM-DD).
• Fixed column widths for when_str/category across all days.
"""

import os
import sys
import re
import json
import html
import sqlite3
import webbrowser
from collections import OrderedDict
from datetime import datetime, timezone, timedelta
from typing import Any, Dict, List, Optional, Tuple

try:
    import pandas as pd
    HAVE_PANDAS = True
except Exception:
    HAVE_PANDAS = False

try:
    from zoneinfo import ZoneInfo
    IL_TZ = ZoneInfo("Asia/Jerusalem")
except Exception:
    IL_TZ = timezone(timedelta(hours=3))

TITLE_CANDIDATES = ["title","name","task","summary","subject","caption","header","text","todo","item"]
CONTENT_CANDIDATES = ["content","details","description","note","notes","body","message","subject","text"]
DATE_COL_PATTERNS = re.compile(r"(date|due|start|end|when|time|deadline|schedule|scheduled|reminder|at|on|created|updated|timestamp|dt)", re.I)

HEBREW_WEEKDAYS = {
    0: "יום שני",
    1: "יום שלישי",
    2: "יום רביעי",
    3: "יום חמישי",
    4: "יום שישי",
    5: "שבת",
    6: "יום ראשון",
}

def parse_tasks_time_strict(s: Any) -> Optional[datetime]:
    if isinstance(s, (bytes, bytearray)):
        try:
            s = s.decode("utf-8", errors="ignore")
        except Exception:
            s = str(s)
    if not isinstance(s, str):
        return None
    s = s.strip()
    if not s:
        return None
    try:
        dt = datetime.strptime(s, "%d-%m-%Y %H:%M")
        return dt.replace(tzinfo=IL_TZ)
    except Exception:
        return None

def parse_generic_dt(val: Any) -> Optional[datetime]:
    if HAVE_PANDAS:
        try:
            if val is None:
                return None
            if isinstance(val, datetime):
                return val if val.tzinfo else val.replace(tzinfo=IL_TZ)
            if isinstance(val, (int, float)):
                try:
                    if abs(val) > 1e12:
                        return datetime.fromtimestamp(val/1000.0, tz=timezone.utc).astimezone(IL_TZ)
                    elif abs(val) > 1e5:
                        return datetime.fromtimestamp(val, tz=timezone.utc).astimezone(IL_TZ)
                except Exception:
                    pass
            if isinstance(val, (bytes, bytearray)):
                try:
                    val = val.decode("utf-8", errors="ignore")
                except Exception:
                    val = str(val)
            if isinstance(val, str):
                s = val.strip()
                if not s:
                    return None
                s_norm = s.replace("T", " ").replace("/", "-")
                try:
                    ts = pd.to_datetime(s_norm, errors="raise", utc=False, dayfirst=True)
                    if isinstance(ts, pd.Timestamp):
                        if ts.tzinfo is None:
                            return ts.to_pydatetime().replace(tzinfo=IL_TZ)
                        return ts.tz_convert(IL_TZ).to_pydatetime()
                except Exception:
                    pass
                for fmt in ("%Y-%m-%d %H:%M", "%d-%m-%Y %H:%M", "%Y-%m-%d", "%d-%m-%Y", "%d.%m.%Y", "%Y.%m.%d"):
                    try:
                        dt = datetime.strptime(s_norm, fmt)
                        return dt.replace(tzinfo=IL_TZ)
                    except Exception:
                        continue
        except Exception:
            return None
        return None
    if val is None:
        return None
    if isinstance(val, datetime):
        return val if val.tzinfo else val.replace(tzinfo=IL_TZ)
    if isinstance(val, (int, float)):
        try:
            if abs(val) > 1e12:
                return datetime.fromtimestamp(val/1000.0, tz=timezone.utc).astimezone(IL_TZ)
            elif abs(val) > 1e5:
                return datetime.fromtimestamp(val, tz=timezone.utc).astimezone(IL_TZ)
        except Exception:
            pass
    if isinstance(val, (bytes, bytearray)):
        try:
            val = val.decode("utf-8", errors="ignore")
        except Exception:
            val = str(val)
    if isinstance(val, str):
        s = val.strip()
        if not s:
            return None
        s_norm = s.replace("T", " ").replace("/", "-")
        for fmt in ("%Y-%m-%d %H:%M", "%d-%m-%Y %H:%M", "%Y-%m-%d", "%d-%m-%Y", "%d.%m.%Y", "%Y.%m.%d"):
            try:
                dt = datetime.strptime(s_norm, fmt)
                return dt.replace(tzinfo=IL_TZ)
            except Exception:
                continue
    return None

def build_records(conn: sqlite3.Connection) -> List[Dict[str, Any]]:
    cur = conn.cursor()
    cur.execute("SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name;")
    tables = [r[0] for r in cur.fetchall()]

    records: List[Dict[str, Any]] = []

    for t in tables:
        try:
            cur.execute(f"SELECT * FROM '{t}'")
            cols = [d[0] for d in cur.description]
            rows = cur.fetchall()
        except Exception:
            continue
        if not rows:
            continue

        candidate_cols = [c for c in cols if DATE_COL_PATTERNS.search(c or "")]
        if "Time" in cols and "Time" not in candidate_cols:
            candidate_cols.append("Time")

        title_col = next((c for c in TITLE_CANDIDATES if c in cols), None)
        is_tasks_tbl = (t == "TasksTbl")

        for row_vals in rows:
            row = dict(zip(cols, row_vals))

            chosen_dt: Optional[datetime] = None
            display_when: Optional[str] = None

            if is_tasks_tbl and ("Time" in cols):
                dt = parse_tasks_time_strict(row.get("Time"))
                if dt:
                    chosen_dt = dt
                    display_when = row.get("Time", "").strip() if isinstance(row.get("Time"), str) else dt.strftime("%d-%m-%Y %H:%M")

            if chosen_dt is None:
                for c in candidate_cols:
                    if is_tasks_tbl and c == "Time":
                        continue
                    dt = parse_generic_dt(row.get(c, None))
                    if not dt:
                        continue
                    if (chosen_dt is None) or (dt < chosen_dt):
                        chosen_dt = dt
                        display_when = dt.strftime("%d-%m-%Y %H:%M")

            if chosen_dt is None:
                continue

            category = None
            if title_col:
                v = row.get(title_col, None)
                if isinstance(v, str) and v.strip():
                    category = v.strip()
            if not category:
                for c in cols:
                    v = row.get(c, None)
                    if isinstance(v, str) and v.strip() and not DATE_COL_PATTERNS.search(c or ""):
                        category = v.strip()
                        break

            content_val = None
            for k in cols:
                if k.lower() == "content":
                    v = row.get(k, None)
                    if isinstance(v, str) and v.strip():
                        content_val = v.strip()
                        break
            if content_val is None:
                for key in CONTENT_CANDIDATES:
                    if key in cols:
                        v = row.get(key, None)
                        if isinstance(v, str) and v.strip():
                            content_val = v.strip()
                            break
            if content_val is None:
                try:
                    content_val = json.dumps(row, ensure_ascii=False)[:300]
                except Exception:
                    content_val = "(no content)"

            records.append({
                "when_dt": chosen_dt,
                "when_str": display_when or chosen_dt.strftime("%d-%m-%Y %H:%M"),
                "category": category or "",
                "content": content_val or "",
            })

    records.sort(key=lambda r: r["when_dt"]) 
    return records

def group_by_date(records: List[Dict[str, Any]]) -> List[Tuple[str, List[Dict[str, Any]]]]:
    groups: "OrderedDict[str, List[Dict[str, Any]]]" = OrderedDict()
    dates: List[datetime.date] = []
    for r in records:
        dt = r["when_dt"].astimezone(IL_TZ) if r["when_dt"].tzinfo else r["when_dt"].replace(tzinfo=IL_TZ)
        d = dt.date()
        if d not in dates:
            dates.append(d)
    for d in dates:
        weekday_he = HEBREW_WEEKDAYS[datetime(d.year, d.month, d.day).weekday()]

        header = f"{weekday_he}, {d.strftime('%Y-%m-%d')}"
        groups[header] = []
    for r in records:
        dt = r["when_dt"].astimezone(IL_TZ) if r["when_dt"].tzinfo else r["when_dt"].replace(tzinfo=IL_TZ)
        header = f"{HEBREW_WEEKDAYS[dt.weekday()]}, {dt.strftime('%Y-%m-%d')}"
        groups[header].append(r)
    return list(groups.items())

def save_html_grouped(groups: List[Tuple[str, List[Dict[str, Any]]]], out_path: str) -> None:
    all_rows: List[Dict[str, Any]] = [r for _, rows in groups for r in rows]
    width_ch_when = max((len(str(r.get("when_str",""))) for r in all_rows), default=10) + 1
    width_ch_cat  = max((len(str(r.get("category",""))) for r in all_rows), default=8) + 10

    def esc(s: Any) -> str:
        return html.escape(str(s)) if s is not None else ""

    def display_date(h: Any) -> str:
        s = str(h)
        m = re.search(r"(\d{4}-\d{2}-\d{2})", s)
        return m.group(1) if m else s

    def make_id(h: str) -> str:
        return "d-" + re.sub(r"[^A-Za-z0-9]+", "-", h).strip("-")

    anchors = [(header, rows, make_id(header)) for header, rows in groups]

    css = f"""
:root {{
  --w-when: {width_ch_when}ch;
  --w-cat:  {width_ch_cat}ch;
}}
body {{
  font-family: system-ui, -apple-system, Segoe UI, Roboto, Arial, sans-serif;
  margin: 24px; line-height: 1.45; direction: ltr; text-align: left;
}}
h2 {{ margin: 28px 0 8px; text-align: center; }}
table {{ border-collapse: collapse; width: 100%; table-layout: fixed; }}
th, td {{ border: 1px solid #ddd; padding: 8px 10px; vertical-align: top; }}
th {{ text-align: left; background: #f6f6f6; }}
tr:nth-child(even) td {{ background: #fafafa; }}
.muted {{ color: #666; font-size: 12px; margin-bottom: 16px; }}

.toc {{ margin-bottom: 16px; }}
.toc-title {{ font-weight: 600; margin: 0 0 6px; }}
.toc-list {{ list-style: none; padding: 0; margin: 0; display: flex; flex-wrap: wrap; gap: 8px; }}
.toc-list a {{ text-decoration: none; border: 1px solid #ddd; padding: 4px 8px; border-radius: 6px; }}
.toc-list a:hover {{ background: #f6f6f6; }}

col.c-when {{ width: var(--w-when); }}
col.c-cat  {{ width: var(--w-cat); }}
col.c-content {{ width: auto; }}
td.when, th.when, td.cat, th.cat {{ white-space: nowrap; }}
td.content, th.content {{ white-space: normal; }}
"""

    parts: List[str] = []
    parts.append("""<!DOCTYPE html>
<html lang="he" dir="ltr">
<head>
<meta charset="utf-8" />
<title>משימות — תצוגה מרוכזת</title>
<meta name="viewport" content="width=device-width, initial-scale=1" />
<style>
""")
    parts.append(css)
    parts.append("""
</style>
</head>
<body>
<div class="muted">מופק באזור זמן Asia/Jerusalem</div>
""")

    parts.append('<nav class="toc">')
    parts.append('<div class="toc-title">Dates</div>')
    parts.append('<ul class="toc-list">')
    for header, _, aid in anchors:
        parts.append(f'<li><a href="#{aid}">{esc(display_date(header))}</a></li>')
    parts.append('</ul></nav>')

    for header, rows, aid in anchors:
        parts.append(f'<h2 id="{aid}">{esc(header)}</h2>\n')
        parts.append('<table>\n<colgroup><col class="c-when"><col class="c-cat"><col class="c-content"></colgroup>\n')
        parts.append('<thead><tr><th class="when">when_str</th><th class="cat">category</th><th class="content">content</th></tr></thead>\n<tbody>\n')
        for r in rows:
            parts.append(
                f'<tr><td class="when">{esc(r["when_str"])}</td>'
                f'<td class="cat">{esc(r["category"])}</td>'
                f'<td class="content">{esc(r["content"])}</td></tr>\n'
            )
        parts.append("</tbody>\n</table>\n")

    parts.append("</body>\n</html>\n")

    html_text = "".join(parts)
    with open(out_path, "w", encoding="utf-8") as f:
        f.write(html_text)

    try:
        #webbrowser.open_new_tab("file://" + os.path.abspath(out_path))
        webbrowser.open_new_tab(out_path)
    except Exception:
        pass

def main() -> None:
    db_path = sys.argv[1] if len(sys.argv) > 1 else None
    script_dir = os.path.dirname(os.path.abspath(__file__))
    if not db_path:
        db_path = os.path.join(script_dir, "TaskControl.db")

    if not os.path.exists(db_path):
        print(f"ERROR: DB not found: {db_path}")
        sys.exit(1)

    conn = sqlite3.connect(db_path)
    conn.row_factory = sqlite3.Row

    records = build_records(conn)
    groups = group_by_date(records)

    out_path = os.path.join(script_dir, "TaskControl_structured.html")
    save_html_grouped(groups, out_path)
    print(f"OK: {out_path}")

if __name__ == "__main__":
    main()
