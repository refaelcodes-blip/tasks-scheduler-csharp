from datetime import date, datetime, time as dtime, timedelta
from zoneinfo import ZoneInfo
from convertdate import hebrew
from pathlib import Path
import sqlite3, csv, os

# ===== настройки =====
TZ = ZoneInfo("Asia/Jerusalem")
SHIFT_DAYS = -1  # "вход": сдвиг на сутки назад
HEADERS = ["greg_date","hebrew_date","event","Label","Content","Time"]

# путь к БД рядом со скриптом
try:
    SCRIPT_DIR = Path(__file__).resolve().parent
except NameError:
    SCRIPT_DIR = Path.cwd()
DB_PATH = SCRIPT_DIR / "TaskControl.db"

MONTH_NAMES = {
    1:"ניסן",2:"אייר",3:"סיון",4:"תמוז",5:"אב",6:"אלול",
    7:"תשרי",8:"חשון",9:"כסלו",10:"טבת",11:"שבט",
    12:"אדר",13:"אדר ב׳"
}

def heb_month_name(hy, hm):
    if hebrew.leap(hy):
        if hm == 12: return "אדר א׳"
        if hm == 13: return "אדר ב׳"
    else:
        if hm == 12: return "אדר"
    return MONTH_NAMES[hm]

def add_years(d: date, years: int) -> date:
    try:
        return d.replace(year=d.year + years)
    except ValueError:
        return d.replace(month=2, day=28, year=d.year + years)

# ===== праздники =====
def hanukkah_night_index(hy, hm, hd):
    start_jd = hebrew.to_jd(hy, 9, 25)   # 25 кислева
    cur_jd = hebrew.to_jd(hy, hm, hd)
    d = int(round(cur_jd - start_jd))
    return d + 1 if 0 <= d <= 7 else None

def holiday_label_main(hy, hm, hd):
    if hm == 7:
        if hd == 10: return "יום כיפור"
        if hd == 15: return "סוכות"
        if hd == 22: return "שמיני עצרת / שמחת תורה"
    hn = hanukkah_night_index(hy, hm, hd)
    if hn: return f"חנוכה — נר {hn}"
    if hm == 11 and hd == 15: return "ט״ו בשבט"
    adar_purim = 13 if hebrew.leap(hy) else 12
    if hm == adar_purim and hd == 14: return "פורים"
    if hm == 1:
        if hd == 15: return "פסח"
        if hd == 21: return "שביעי של פסח"
    if hm == 2:
        if hd == 14: return "פסח שני"
        if hd == 18: return "ל״ג בעומר"
    if hm == 3 and hd == 6: return "שבועות"
    if hm == 5 and hd == 15: return "ט״ו באב"
    return None

def is_rosh_chodesh_day(hy, hm, hd):  # только 1-е число месяца
    return hd == 1

def heb_date_str(hy, hm, hd):
    return f"{heb_month_name(hy, hm)} {hd}"

def time_str_for_excel(g: date) -> str:
    return f"{g.strftime('%d-%m-%Y')} 10:00"

# ===== построение строк на 20 лет =====
def build_rows_20y(years):
    start = datetime.now(TZ).date()
    end_exclusive = add_years(start, years)
    rows = []  # dict'ы, пригодные и для Excel, и для БД

    cur = start
    while cur < end_exclusive:
        hy, hm, hd = hebrew.from_gregorian(cur.year, cur.month, cur.day)

        # Рош ходеш (только א׳)
        if is_rosh_chodesh_day(hy, hm, hd):
            g = date(*hebrew.to_gregorian(hy, hm, hd)) + timedelta(days=SHIFT_DAYS)
            if start <= g < end_exclusive:
                rows.append(make_row(g, hy, hm, hd, event="ראש חודש",
                                     label="ראש חודש",
                                     content=f"ראש חודש {heb_month_name(hy, hm)}"))

        # Праздники
        lbl = holiday_label_main(hy, hm, hd)
        if lbl:
            g = date(*hebrew.to_gregorian(hy, hm, hd)) + timedelta(days=SHIFT_DAYS)
            if start <= g < end_exclusive:
                rows.append(make_row(g, hy, hm, hd, event=lbl,
                                     label="ПРАЗДНИК",
                                     content=lbl))
        cur += timedelta(days=1)

    rows.sort(key=lambda d: d["greg_date"])
    return rows

def make_row(g: date, hy, hm, hd, event: str, label: str, content: str):
    return {
        "greg_date_date": g,                        # date для xlsx
        "greg_date": g.isoformat(),                 # текст для TSV
        "hebrew_date": heb_date_str(hy, hm, hd),
        "event": event,
        "Label": label,
        "Content": content,
        "Time_dt": datetime.combine(g, dtime(10, 0)),  # datetime для xlsx
        "Time": time_str_for_excel(g),                 # текст для TSV и для БД
        "key": (g.isoformat(), heb_date_str(hy, hm, hd), event)
    }

# ===== экспорт =====
def export_tsv_utf16(rows, path):
    with open(path, "w", encoding="utf-16", newline="") as f:
        f.write("sep=\t\n")  # Excel: табы как разделитель
        w = csv.writer(f, delimiter="\t")
        w.writerow(HEADERS)
        for r in rows:
            w.writerow([r["greg_date"], r["hebrew_date"], r["event"],
                        r["Label"], r["Content"], r["Time"]])

def try_export_xlsx(rows, path):
    try:
        from openpyxl import Workbook, load_workbook
    except Exception:
        return False
    wb = Workbook()
    ws = wb.active
    ws.title = "entrances_20y"
    ws.append(HEADERS)
    for r in rows:
        ws.append([r["greg_date_date"], r["hebrew_date"], r["event"],
                   r["Label"], r["Content"], r["Time_dt"]])
    # форматы дат/времени
    ws["A1"].number_format = "General"
    for i in range(2, ws.max_row + 1):
        ws.cell(row=i, column=1).number_format = "yyyy-mm-dd"
        ws.cell(row=i, column=6).number_format = "dd-mm-yyyy hh:mm"
    wb.save(path)
    return True

# ===== запись в SQLite =====
def ensure_tasks_table(conn):
    conn.execute("""
        CREATE TABLE IF NOT EXISTS "TasksTbl" (
            "Content" TEXT NOT NULL,
            "Label"   TEXT NOT NULL,
            "Time"    TEXT NOT NULL,
            PRIMARY KEY("Content","Label","Time")
        )
    """)

def write_rows_to_sqlite(rows, db_path: Path):
    db_path = Path(db_path)
    db_path.parent.mkdir(parents=True, exist_ok=True)
    with sqlite3.connect(str(db_path)) as conn:
        ensure_tasks_table(conn)
        cur = conn.cursor()
        inserted = 0
        for r in rows:
            cur.execute(
                'INSERT OR IGNORE INTO "TasksTbl" ("Content","Label","Time") VALUES (?,?,?)',
                (r["Content"], r["Label"], r["Time"])
            )
            # rowcount=1 если вставлено, 0 если проигнорировано из-за PK
            if cur.rowcount == 1:
                inserted += 1
        conn.commit()
    print(f"SQLite: добавлено {inserted} строк (остальные уже были). БД: {db_path}")

# ===== main =====
def main():
    rows = build_rows_20y(1)

    # 1) TSV для Excel без «кракозябр»
    export_tsv_utf16(rows, SCRIPT_DIR / "entrances_holidays_roshchodesh_20y.tsv")

    # 2) XLSX (если установлен openpyxl)
    try_export_xlsx(rows, SCRIPT_DIR / "entrances_holidays_roshchodesh_20y.xlsx")

    # 3) Добавляем те же значения в SQLite (Content, Label, Time)
    write_rows_to_sqlite(rows, DB_PATH)

if __name__ == "__main__":
    main()
