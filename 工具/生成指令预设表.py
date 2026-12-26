from __future__ import annotations

import csv
import json
from collections import Counter
from pathlib import Path

from openpyxl import Workbook, load_workbook
from openpyxl.chart import BarChart, Reference
from openpyxl.formatting.rule import FormulaRule
from openpyxl.styles import Alignment, Border, Font, PatternFill, Side
from openpyxl.worksheet.table import Table, TableStyleInfo
from PIL import Image, ImageDraw, ImageFont


PROJECT_ROOT = Path(__file__).resolve().parents[1]
CSV_PATH = PROJECT_ROOT / "指令预设.csv"
OUTPUT_DIR = PROJECT_ROOT / "outputs" / "2026-11-22-instruction-presets"
OUTPUT_PATH = OUTPUT_DIR / "CS2一键绑键指令预设表.xlsx"
PREVIEW_PATH = OUTPUT_DIR / "指令预设_预览.png"


def read_rows() -> tuple[list[str], list[list[str]]]:
    with CSV_PATH.open("r", encoding="utf-8-sig", newline="") as handle:
        rows = list(csv.reader(handle))
    header = rows[0]
    data = [row for row in rows[1:] if row and row[0].strip()]
    if len(header) != 8:
        raise ValueError(f"CSV 列数错误：{len(header)}")
    if any(len(row) != 8 for row in data):
        raise ValueError("CSV 存在列数不一致的行")
    return header, data


def style_title(sheet, end_column: str) -> None:
    sheet.merge_cells(f"A1:{end_column}1")
    title = sheet["A1"]
    title.value = "CS2 一键绑键指令预设表"
    title.fill = PatternFill("solid", fgColor="1F4E78")
    title.font = Font(name="Microsoft YaHei", size=16, bold=True, color="FFFFFF")
    title.alignment = Alignment(horizontal="left", vertical="center")
    sheet.row_dimensions[1].height = 38

    sheet.merge_cells(f"A2:{end_column}2")
    note = sheet["A2"]
    note.value = "本地维护 · 程序与表格使用同一份分类预设 · 来源：用户参考 CSV、本地指令大全、项目补充"
    note.fill = PatternFill("solid", fgColor="EAF2F8")
    note.font = Font(name="Microsoft YaHei", size=10, color="475569")
    note.alignment = Alignment(horizontal="left", vertical="center")
    sheet.row_dimensions[2].height = 25


def build_presets_sheet(workbook: Workbook, header: list[str], rows: list[list[str]]) -> None:
    sheet = workbook.active
    sheet.title = "指令预设"
    sheet.sheet_view.showGridLines = False
    style_title(sheet, "H")

    header_row = 3
    first_data_row = 4
    last_data_row = first_data_row + len(rows) - 1
    for column, value in enumerate(header, 1):
        sheet.cell(header_row, column, value)
    for row_index, row in enumerate(rows, first_data_row):
        for column, value in enumerate(row, 1):
            sheet.cell(row_index, column, value)

    header_fill = PatternFill("solid", fgColor="1F4E78")
    header_font = Font(name="Microsoft YaHei", size=10, bold=True, color="FFFFFF")
    body_font = Font(name="Microsoft YaHei", size=10, color="1F2937")
    thin = Side(style="thin", color="D9E2EC")
    border = Border(left=thin, right=thin, top=thin, bottom=thin)

    for cell in sheet[header_row]:
        cell.fill = header_fill
        cell.font = header_font
        cell.alignment = Alignment(horizontal="center", vertical="center")
        cell.border = border
    sheet.row_dimensions[header_row].height = 28

    for row in sheet.iter_rows(min_row=first_data_row, max_row=last_data_row, max_col=8):
        sheet.row_dimensions[row[0].row].height = 23
        for cell in row:
            cell.font = body_font
            cell.alignment = Alignment(vertical="center", wrap_text=cell.column in (3, 4, 5, 6))
            cell.border = border
        row[2].font = Font(name="Consolas", size=9, color="0F172A")
        row[6].alignment = Alignment(horizontal="center", vertical="center")

    widths = {"A": 12, "B": 16, "C": 34, "D": 28, "E": 22, "F": 14, "G": 10, "H": 18}
    for column, width in widths.items():
        sheet.column_dimensions[column].width = width

    table = Table(displayName="InstructionPresetTable", ref=f"A{header_row}:H{last_data_row}")
    table.tableStyleInfo = TableStyleInfo(
        name="TableStyleMedium2",
        showFirstColumn=False,
        showLastColumn=False,
        showRowStripes=True,
        showColumnStripes=False,
    )
    sheet.add_table(table)
    sheet.freeze_panes = "A4"
    sheet.auto_filter.ref = f"A{header_row}:H{last_data_row}"

    risk_range = f"F{first_data_row}:F{last_data_row}"
    sheet.conditional_formatting.add(
        risk_range,
        FormulaRule(
            formula=[f'ISNUMBER(SEARCH("高风险",F{first_data_row}))'],
            fill=PatternFill("solid", fgColor="FEE2E2"),
            font=Font(color="991B1B", bold=True),
        ),
    )
    sheet.conditional_formatting.add(
        risk_range,
        FormulaRule(
            formula=[f'ISNUMBER(SEARCH("需要sv_cheats",F{first_data_row}))'],
            fill=PatternFill("solid", fgColor="FEF3C7"),
            font=Font(color="92400E"),
        ),
    )
    sheet.print_title_rows = f"1:{header_row}"
    sheet.page_setup.orientation = "landscape"
    sheet.page_setup.fitToWidth = 1
    sheet.sheet_properties.pageSetUpPr.fitToPage = True


def build_summary_sheet(workbook: Workbook, rows: list[list[str]], last_data_row: int) -> None:
    sheet = workbook.create_sheet("分类统计")
    sheet.sheet_view.showGridLines = False
    style_title(sheet, "D")
    sheet["A4"] = "分类"
    sheet["B4"] = "数量"
    sheet["C4"] = "占比"
    categories = ["购买类", "操作类", "跑图类", "作弊类", "Demo类", "显示类", "其他类"]
    counts = Counter(row[0] for row in rows)
    total = len(rows)
    for index, category in enumerate(categories, 5):
        sheet.cell(index, 1, category)
        sheet.cell(index, 2, counts.get(category, 0))
        sheet.cell(index, 3, counts.get(category, 0) / total)
    sheet.cell(12, 1, "合计")
    sheet.cell(12, 2, total)
    sheet.cell(12, 3, 1)

    for cell in sheet[4][:3]:
        cell.fill = PatternFill("solid", fgColor="1F4E78")
        cell.font = Font(name="Microsoft YaHei", size=10, bold=True, color="FFFFFF")
        cell.alignment = Alignment(horizontal="center", vertical="center")
    thin = Side(style="thin", color="D9E2EC")
    border = Border(left=thin, right=thin, top=thin, bottom=thin)
    for row in sheet.iter_rows(min_row=5, max_row=12, min_col=1, max_col=3):
        for cell in row:
            cell.border = border
            cell.font = Font(name="Microsoft YaHei", size=10, color="1F2937")
            cell.alignment = Alignment(
                horizontal="right" if cell.column > 1 else "left",
                vertical="center",
            )
    for cell in sheet[12][:3]:
        cell.fill = PatternFill("solid", fgColor="EAF2F8")
        cell.font = Font(name="Microsoft YaHei", size=10, bold=True, color="1F2937")
    for row in range(5, 13):
        sheet.cell(row, 3).number_format = "0.0%"
    sheet.column_dimensions["A"].width = 18
    sheet.column_dimensions["B"].width = 12
    sheet.column_dimensions["C"].width = 12
    sheet.column_dimensions["D"].width = 12
    sheet.freeze_panes = "A5"

    chart = BarChart()
    chart.title = "预设数量"
    chart.y_axis.title = "条数"
    chart.height = 8
    chart.width = 14
    data = Reference(sheet, min_col=2, min_row=4, max_row=11)
    cats = Reference(sheet, min_col=1, min_row=5, max_row=11)
    chart.add_data(data, titles_from_data=True)
    chart.set_categories(cats)
    chart.legend = None
    sheet.add_chart(chart, "E4")


def verify(path: Path, data_count: int) -> dict:
    workbook = load_workbook(path, read_only=False, data_only=False)
    presets = workbook["指令预设"]
    summary = workbook["分类统计"]
    result = {
        "sheets": workbook.sheetnames,
        "preset_rows": presets.max_row - 3,
        "expected_rows": data_count,
        "summary_total": summary["B12"].value,
        "table_count": len(presets.tables),
        "freeze": presets.freeze_panes,
        "headers": [presets.cell(3, column).value for column in range(1, 9)],
    }
    if result["preset_rows"] != data_count:
        raise AssertionError(f"预设行数不一致：{result}")
    if result["summary_total"] != data_count:
        raise AssertionError(f"分类统计总数不一致：{result}")
    if result["table_count"] != 1:
        raise AssertionError(f"表格对象数量错误：{result}")
    return result


def load_font(size: int, bold: bool = False):
    candidates = [
        Path(r"C:\Windows\Fonts\msyhbd.ttc" if bold else r"C:\Windows\Fonts\msyh.ttc"),
        Path(r"C:\Windows\Fonts\simhei.ttf"),
        Path(r"C:\Windows\Fonts\arial.ttf"),
    ]
    for candidate in candidates:
        if candidate.exists():
            return ImageFont.truetype(str(candidate), size)
    return ImageFont.load_default()


def draw_fit(draw, box, text, font, fill, align="left"):
    x1, y1, x2, y2 = box
    value = str(text or "")
    while value and draw.textbbox((0, 0), value, font=font)[2] > x2 - x1 - 16:
        value = value[:-1]
        if len(value) > 1:
            value = value[:-1] + "…"
    bbox = draw.textbbox((0, 0), value, font=font)
    text_width = bbox[2] - bbox[0]
    text_height = bbox[3] - bbox[1]
    x = x1 + 8 if align == "left" else x1 + max(8, (x2 - x1 - text_width) // 2)
    y = y1 + max(3, (y2 - y1 - text_height) // 2 - 1)
    draw.text((x, y), value, font=font, fill=fill)


def render_preview(path: Path) -> None:
    workbook = load_workbook(path, read_only=True, data_only=True)
    sheet = workbook["指令预设"]
    headers = [sheet.cell(3, column).value for column in range(1, 9)]
    rows = [
        [sheet.cell(row, column).value for column in range(1, 9)]
        for row in range(4, min(sheet.max_row, 22) + 1)
    ]
    widths = [120, 155, 350, 285, 225, 145, 105, 175]
    margin = 24
    title_height = 62
    note_height = 36
    header_height = 44
    row_height = 42
    image_width = sum(widths) + margin * 2
    image_height = margin * 2 + title_height + note_height + header_height + row_height * len(rows)
    image = Image.new("RGB", (image_width, image_height), "#F4F6F9")
    draw = ImageDraw.Draw(image)
    title_font = load_font(28, True)
    note_font = load_font(17)
    header_font = load_font(17, True)
    body_font = load_font(16)

    draw.rounded_rectangle(
        (margin - 10, margin - 10, image_width - margin + 10, image_height - margin + 10),
        radius=12,
        fill="#FFFFFF",
        outline="#D9E2EC",
        width=2,
    )
    draw.text((margin, margin), "CS2 一键绑键指令预设表", font=title_font, fill="#1F2937")
    draw.text(
        (margin, margin + title_height - 12),
        f"本地维护 · 共 {sheet.max_row - 3} 条预设 · 来源：用户参考 CSV、本地指令大全、项目补充",
        font=note_font,
        fill="#64748B",
    )
    x = margin
    y = margin + title_height + note_height
    for index, header in enumerate(headers):
        box = (x, y, x + widths[index], y + header_height)
        draw.rectangle(box, fill="#1F4E78")
        draw_fit(draw, box, header, header_font, "#FFFFFF", "center")
        x += widths[index]

    y += header_height
    for row_index, row in enumerate(rows):
        x = margin
        fill = "#FFFFFF" if row_index % 2 == 0 else "#F8FAFC"
        for column_index, value in enumerate(row):
            box = (x, y, x + widths[column_index], y + row_height)
            draw.rectangle(box, fill=fill, outline="#D9E2EC", width=1)
            color = "#1F2937"
            if column_index == 5 and "高风险" in str(value):
                color = "#991B1B"
            elif column_index == 5 and "需要sv_cheats" in str(value):
                color = "#92400E"
            draw_fit(
                draw,
                box,
                value,
                body_font,
                color,
                "center" if column_index == 6 else "left",
            )
            x += widths[column_index]
        y += row_height
    image.save(PREVIEW_PATH, "PNG")


def main() -> None:
    header, rows = read_rows()
    workbook = Workbook()
    build_presets_sheet(workbook, header, rows)
    build_summary_sheet(workbook, rows, len(rows) + 3)
    workbook.calculation.fullCalcOnLoad = True
    workbook.calculation.forceFullCalc = True
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    workbook.save(OUTPUT_PATH)
    result = verify(OUTPUT_PATH, len(rows))
    render_preview(OUTPUT_PATH)
    result["path"] = str(OUTPUT_PATH)
    result["preview"] = str(PREVIEW_PATH)
    print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
