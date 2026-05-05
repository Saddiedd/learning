from openpyxl import Workbook
from openpyxl.styles import Font, Alignment, PatternFill, Border, Side
from openpyxl.utils import get_column_letter


def create_catalog_with_collapsible_groups(filename: str = "catalog_collapsible.xlsx") -> None:
    # -----------------------------
    # 1) Данные (до 3 уровней)
    # -----------------------------
    data = [
        {
            "name": "Колёса",
            "children": [
                {
                    "name": 'Колёса 27"',
                    "children": [
                        {
                            "name": 'Колёса передние 27"',
                            "products": [
                                {"image": "wheel_front_27_a.jpg", "sku": "WH-F27-001", "name": 'Колесо переднее 27", алюминий', "price": 5500},
                                {"image": "wheel_front_27_b.jpg", "sku": "WH-F27-002", "name": 'Колесо переднее 27", усиленное', "price": 6200},
                            ],
                        },
                        {
                            "name": 'Колёса задние 27"',
                            "products": [
                                {"image": "wheel_rear_27_a.jpg", "sku": "WH-R27-001", "name": 'Колесо заднее 27", кассета 8ск', "price": 6900},
                            ],
                        },
                    ],
                },
                {
                    "name": 'Колёса 28"',
                    "children": [
                        {
                            "name": 'Колёса передние 28"',
                            "products": [
                                {"image": "wheel_front_28_a.jpg", "sku": "WH-F28-001", "name": 'Колесо переднее 28", дорожное', "price": 5800},
                            ],
                        },
                        {
                            "name": 'Колёса задние 28"',
                            "products": [
                                {"image": "wheel_rear_28_a.jpg", "sku": "WH-R28-001", "name": 'Колесо заднее 28", втулка пром', "price": 7400},
                            ],
                        },
                    ],
                },
            ],
        },
        {
            "name": "Покрышки",
            "children": [
                {
                    "name": 'Покрышки 27"',
                    "children": [
                        {
                            "name": "Городские",
                            "products": [
                                {"image": "tire_27_city.jpg", "sku": "TR-27-CITY-01", "name": 'Покрышка 27" городская, 1.75', "price": 1800},
                            ],
                        }
                    ],
                }
            ],
        },
    ]

    # -----------------------------
    # 2) Книга / лист
    # -----------------------------
    wb = Workbook()
    ws = wb.active
    ws.title = "Каталог"

    headers = [
        "Изображение товара",
        "Артикул",
        "Номенклатура",
        "Оптовая цена",
        "Кол-во к заказу",
        "Сумма заказа",
    ]

    # Ширины
    widths = {"A": 24, "B": 16, "C": 50, "D": 14, "E": 16, "F": 16, "H": 22, "I": 18}
    for i in range(1, 10):
        col = get_column_letter(i)
        ws.column_dimensions[col].width = widths.get(col, 12)

    # -----------------------------
    # 3) Стили
    # -----------------------------
    bold = Font(bold=True)
    white_bold = Font(bold=True, color="FFFFFF")
    center = Alignment(horizontal="center", vertical="center", wrap_text=True)
    left = Alignment(horizontal="left", vertical="center", wrap_text=True)

    header_fill = PatternFill("solid", fgColor="1F4E78")
    cat_fill = PatternFill("solid", fgColor="D9E1F2")
    subcat_fill = PatternFill("solid", fgColor="EAF2FF")
    subsub_fill = PatternFill("solid", fgColor="F5F9FF")

    thin = Side(style="thin", color="D0D0D0")
    border = Border(left=thin, right=thin, top=thin, bottom=thin)

    # -----------------------------
    # 4) Шапка
    # -----------------------------
    header_row = 2
    for col_idx, h in enumerate(headers, start=1):
        c = ws.cell(row=header_row, column=col_idx, value=h)
        c.font = white_bold
        c.alignment = center
        c.fill = header_fill
        c.border = border

    ws.row_dimensions[header_row].height = 26

    # Блок общей суммы справа
    ws["H2"] = "Общая сумма заказа:"
    ws["H2"].font = bold
    ws["H2"].alignment = center
    ws["H2"].fill = cat_fill
    ws["H2"].border = border

    ws["I2"] = 0
    ws["I2"].font = bold
    ws["I2"].alignment = center
    ws["I2"].number_format = '#,##0.00'
    ws["I2"].border = border

    # Для корректной работы outline в Excel
    ws.sheet_properties.outlinePr.summaryBelow = False  # строка-группа выше дочерних строк

    current_row = header_row + 1
    first_product_row = None
    last_product_row = None

    def style_group_row(r: int, text: str, fill: PatternFill):
        ws.merge_cells(start_row=r, start_column=1, end_row=r, end_column=6)
        c = ws.cell(row=r, column=1, value=text)
        c.font = bold
        c.alignment = left
        c.fill = fill
        for col in range(1, 7):
            cc = ws.cell(row=r, column=col)
            cc.fill = fill
            cc.border = border

    def style_product_row(r: int):
        for col in range(1, 7):
            c = ws.cell(row=r, column=col)
            c.border = border
            c.alignment = left if col in (1, 3) else center

    def add_products(products: list, level: int):
        nonlocal current_row, first_product_row, last_product_row

        start = current_row
        for p in products:
            ws.cell(row=current_row, column=1, value=p["image"])
            ws.cell(row=current_row, column=2, value=p["sku"])
            ws.cell(row=current_row, column=3, value=p["name"])
            ws.cell(row=current_row, column=4, value=p["price"])
            ws.cell(row=current_row, column=5, value=None)  # пользователь вводит количество
            ws.cell(row=current_row, column=6, value=f"=D{current_row}*E{current_row}")

            ws.cell(row=current_row, column=4).number_format = '#,##0.00'
            ws.cell(row=current_row, column=6).number_format = '#,##0.00'
            style_product_row(current_row)

            # Товары делаем на уровень глубже родителя
            ws.row_dimensions[current_row].outlineLevel = min(level, 7)

            if first_product_row is None:
                first_product_row = current_row
            last_product_row = current_row

            current_row += 1

        return start, current_row - 1

    # -----------------------------
    # 5) Построение дерева + группировка
    # -----------------------------
    for category in data:
        cat_row = current_row
        style_group_row(cat_row, f"Категория: {category['name']}", cat_fill)
        ws.row_dimensions[cat_row].outlineLevel = 1
        current_row += 1

        cat_children_start = current_row

        for subcat in category.get("children", []):
            sub_row = current_row
            style_group_row(sub_row, f"Подкатегория: {subcat['name']}", subcat_fill)
            ws.row_dimensions[sub_row].outlineLevel = 2
            current_row += 1

            sub_children_start = current_row

            for subsub in subcat.get("children", []):
                subsub_row = current_row
                style_group_row(subsub_row, f"Под-подкатегория: {subsub['name']}", subsub_fill)
                ws.row_dimensions[subsub_row].outlineLevel = 3
                current_row += 1

                prod_start, prod_end = add_products(subsub.get("products", []), level=4)

                # При открытии файла товары свернуты под под-подкатегорией
                if prod_start <= prod_end:
                    for r in range(prod_start, prod_end + 1):
                        ws.row_dimensions[r].hidden = True
                    ws.row_dimensions[subsub_row].collapsed = True

            # Сворачиваем блок подкатегории (включает под-подкатегории и товары)
            sub_children_end = current_row - 1
            if sub_children_start <= sub_children_end:
                for r in range(sub_children_start, sub_children_end + 1):
                    ws.row_dimensions[r].hidden = True
                ws.row_dimensions[sub_row].collapsed = True

        # Сворачиваем блок категории (включает все нижние уровни)
        cat_children_end = current_row - 1
        if cat_children_start <= cat_children_end:
            for r in range(cat_children_start, cat_children_end + 1):
                ws.row_dimensions[r].hidden = True
            ws.row_dimensions[cat_row].collapsed = True

    # Если нет товаров
    if first_product_row is None:
        first_product_row = header_row + 1
        last_product_row = header_row + 1

    # Общая сумма справа
    ws["I2"] = f"=SUM(F{first_product_row}:F{last_product_row})"
    ws["I2"].number_format = '#,##0.00'

    # Удобства
    ws.freeze_panes = "A3"
    ws.auto_filter.ref = f"A{header_row}:F{max(last_product_row, header_row + 1)}"

    # Высота строк
    for r in range(1, current_row + 1):
        if ws.row_dimensions[r].height is None:
            ws.row_dimensions[r].height = 22

    wb.save(filename)
    print(f"Создан файл: {filename}")


if __name__ == "__main__":
    create_catalog_with_collapsible_groups("catalog_collapsible.xlsx")
