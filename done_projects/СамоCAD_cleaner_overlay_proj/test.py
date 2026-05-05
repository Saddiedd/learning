
from pathlib import Path
import cv2
import numpy as np



class OverlayCreator:
    def __init__(self, area_thr: int = 20, width: int = 1):
        self.area_thr = area_thr
        self.width = width



    def set_images(self, input_image: np.ndarray, output_image: np.ndarray ):
        self.input_image = input_image
        self.output_image = output_image



    def thick_binarize(self, gray: Path) -> np.ndarray:
        gray = self.read_gray(gray)
        # 1) Легко сгладим шум
        gray = cv2.GaussianBlur(gray, (3, 3), 0)

        # 2) Бинаризация: линии -> белые (инверсия), фон -> черный
        _, bw = cv2.threshold(gray, 0, 255, cv2.THRESH_BINARY_INV + cv2.THRESH_OTSU)

        # 3) Склеим маленькие разрывы в линиях
        k_close = cv2.getStructuringElement(cv2.MORPH_RECT, (3, 3))
        bw = cv2.morphologyEx(bw, cv2.MORPH_CLOSE, k_close, iterations=1)

        # 4) Утолщим линии
        k_dil = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * self.width + 1, 2 * self.width + 1))
        bw = cv2.dilate(bw, k_dil, iterations=1)

        # 5) Вернем формат "черные линии на белом фоне"
        result = 255 - bw

        return result




    @staticmethod
    def read_gray(path: Path) -> np.ndarray:
        """1) Прочитать изображение в grayscale."""
        # TODO: cv2.imread(...)
        img = cv2.imread(str(path), cv2.IMREAD_GRAYSCALE)
        if img is None:
            raise FileNotFoundError(f"Не удалось прочитать: {path}")
        #cv2.imwrite('new_deb.png', img)
        return img


    def binarize(self, image_path: Path) -> np.ndarray:
        gray = self.read_gray(image_path)
        """2) Бинаризация Otsu."""
        _, bw = cv2.threshold(gray, 0, 255, cv2.THRESH_BINARY + cv2.THRESH_OTSU)
        return bw


    def diff_percent(self, a_bin: np.ndarray, b_bin: np.ndarray) -> tuple[np.ndarray, float]:
        """3) XOR + процент отличий."""
        # TODO: diff = cv2.bitwise_xor(...)
        # TODO: pct = ...
        print(type(a_bin), type(b_bin))
        if a_bin.shape != b_bin.shape:
            b_bin = cv2.resize(b_bin, (a_bin.shape[1], a_bin.shape[0]), interpolation=cv2.INTER_NEAREST)
        diff = cv2.bitwise_xor(a_bin, b_bin)
        changed = (diff>0).sum()

        pct = 100 * (changed / diff.size)
        print("changed_pct: ", pct)


        return diff, pct





    @staticmethod
    def small_components_count(self, bin_img: np.ndarray) -> int:
        """
        Считает количество маленьких связных компонент (объектов) на бинарном изображении.

        Параметры:
        - bin_img: бинарное изображение (обычно 0/255 или 0/1), 2D (H, W)
                   ВАЖНО: объект должен быть "светлым" (не 0), фон = 0.
        - area_thr: порог площади (в пикселях). Всё, что меньше — считаем "мелкой компонентой".

        Возвращает:
        - int: число компонент с площадью < area_thr
        """
        # 1) Проверяем, что изображение действительно 2D (чёрно-белое, не цветное)
        if bin_img.ndim != 2:
            raise ValueError("bin_img должен быть 2D (grayscale/binary), а не цветным.")

        # 2) Приводим к формату 0/1 (uint8), где:
        #    0 = фон, 1 = объект
        bw = (bin_img > 0).astype(np.uint8)

        # 3) Находим связные компоненты и их статистику
        #    connectivity=8: пиксели считаются связанными и по диагонали тоже
        #    Возвращает:
        #    - num_labels: сколько меток всего (включая фон с меткой 0)
        #    - labels: матрица меток (номер компоненты для каждого пикселя)
        #    - stats: таблица параметров каждой компоненты (x, y, w, h, area)
        #    - centroids: центры компонент (здесь не нужен)
        num_labels, labels, stats, centroids = cv2.connectedComponentsWithStats(bw, connectivity=8)
        # print("num_labels: ", num_labels)
        # print("stats: ", stats)
        # print("centroids: ", centroids)
        # print("labels: ", labels)

        # 4) Если метка только одна (фон), объектов нет
        if num_labels <= 1:
            return 0

        # 5) Берём площади всех компонент, КРОМЕ фона (строка 0 в stats = фон)
        areas = stats[1:, cv2.CC_STAT_AREA]

        # 6) Считаем, сколько площадей меньше порога
        small_count = int(np.sum(areas < self.area_thr))

        return small_count

# sc = small_components_count(bin_th_img) # количество компонент, которые меньше минимальной выбранной площади (20 пикселей)
#
    def make_overlay(self, input_image, output_image) -> np.ndarray:
        if isinstance(input_image, Path) and isinstance(output_image, Path):
            binin = self.read_gray(input_image)
            binout = self.read_gray(output_image)

        elif isinstance(input_image, np.ndarray) and isinstance(output_image, Path):
            binin = input_image
            binout = self.read_gray(output_image)

        elif isinstance(input_image, Path) and isinstance(output_image, np.ndarray):
            binin = self.read_gray(input_image)
            binout = output_image

        elif isinstance(input_image, np.ndarray) and isinstance(output_image, np.ndarray):
            binin = input_image
            binout = output_image

        else:
            raise TypeError("input_image/output_image должны быть Path или np.ndarray")

        if binin.shape != binout.shape:
            binout = cv2.resize(binout, (binin.shape[1], binin.shape[0]), interpolation=cv2.INTER_NEAREST)

        diff, _ = self.diff_percent(binin, binout)

        after_color = cv2.cvtColor(binout, cv2.COLOR_GRAY2BGR)
        change_mask = (diff > 0).astype(np.uint8) * 255
        cv2.imwrite("diff.png", diff)
        overlay = np.zeros_like(after_color)
        overlay[change_mask > 0] = (0, 0, 255)

        result = cv2.addWeighted(after_color, 1.0, overlay, 0.6, 0)
        return result, overlay


def main():
    OC = OverlayCreator()
    inp = Path("input/9.jpg")
    out = Path("output/9.jpg")


    bin_out = OC.read_gray(out)
    bin_th_img = OC.thick_binarize(inp)



    OC.set_images(bin_th_img, bin_out)


    result, overlay = OC.make_overlay(bin_th_img, bin_out)
    cv2.imwrite("thicken_lines.png", bin_th_img)
    cv2.imwrite("overlay.png", overlay)
    cv2.imwrite("result.png", result)


if __name__ == "__main__":
    main()

