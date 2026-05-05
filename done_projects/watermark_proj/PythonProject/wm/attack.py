import cv2
import numpy as np



def attack_jpeg(rgb: np.ndarray, quality: int) -> np.ndarray:
    bgr = cv2.cvtColor(rgb, cv2.COLOR_RGB2BGR) # конвертировать в BGR - cv2 работает именно с таким форматом
    encode_param = [int(cv2.IMWRITE_JPEG_QUALITY), int(quality)] # задать параметры сжатия [int(jpeg), int(качество)]
    ok, enc = cv2.imencode(".jpg", bgr, encode_param)  # успех, байты = cv2.imencode(куда, bgr - исходное изображение, параметры сжатия) - сжать изображение
    if not ok:
        raise RuntimeError("JPEG encode failed")
    dec = cv2.imdecode(enc, cv2.IMREAD_COLOR)  # декодирование изображения с цветом (cv2.IMREAD_COLOR) cv.imdecode(enc - байты, cv2.IMREAD_COLOR)
    return cv2.cvtColor(dec, cv2.COLOR_BGR2RGB)  # конвертировать обратно

def attack_resize(rgb: np.ndarray, scale: float) -> np.ndarray:
    h, w = rgb.shape[:2] # - размер исходного изображения
    nh, nw = max(1, int(h * scale)), max(1, int(w * scale))
    tmp = cv2.resize(rgb, (nw, nh), interpolation=cv2.INTER_AREA)
    back = cv2.resize(tmp, (w, h), interpolation=cv2.INTER_CUBIC)
    return back

def attack_crop(rgb: np.ndarray, keep: float) -> np.ndarray:
    # keep in (0,1], center crop then resize back
    if not (0 < keep <= 1.0):
        raise ValueError("keep must be in (0,1]")
    h, w = rgb.shape[:2]
    ch, cw = max(1, int(h * keep)), max(1, int(w * keep))
    y0 = (h - ch) // 2
    x0 = (w - cw) // 2
    crop = rgb[y0:y0+ch, x0:x0+cw].copy()
    back = cv2.resize(crop, (w, h), interpolation=cv2.INTER_CUBIC)
    return back
