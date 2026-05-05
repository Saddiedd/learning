

class ImageService:

    def __init__(self, deps):
        self.d = deps

    def show_img(self, img_bin): # img_bin - двумерный массив (изобрежение - бинарное)
        # Конвертируем массив из 0 и 1 обратно в формат uint8 (0-255)
        np = self.d.np
        Image = self.d.Image

        img_uint8 = (np.clip(img_bin, 0, 1) * 255).astype(np.uint8) # clip вычленит всё что между 0 и 1 и умножит на 255
        img_pil = Image.fromarray(img_uint8, mode='L') # получаем изображение
        img_pil.show()