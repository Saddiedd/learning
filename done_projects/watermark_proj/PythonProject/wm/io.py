import cv2
import numpy as np

def imread_rgb(path: str) -> np.ndarray:
    bgr = cv2.imread(path, cv2.IMREAD_COLOR)
    if bgr is None:
        raise FileNotFoundError(path)
    rgb = cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB)
    return rgb

def imwrite_rgb(path: str, rgb: np.ndarray, jpeg_quality: int | None = None) -> None:
    bgr = cv2.cvtColor(rgb, cv2.COLOR_RGB2BGR)
    params = []
    if jpeg_quality is not None and path.lower().endswith((".jpg", ".jpeg")):
        params = [int(cv2.IMWRITE_JPEG_QUALITY), int(jpeg_quality)]
    ok = cv2.imwrite(path, bgr, params)
    if not ok:
        raise RuntimeError(f"Failed to write image: {path}")

def rgb_to_y(rgb: np.ndarray) -> np.ndarray:
    # YCrCb in OpenCV expects RGB? We'll convert explicitly.
    ycrcb = cv2.cvtColor(rgb, cv2.COLOR_RGB2YCrCb)
    y = ycrcb[:, :, 0].astype(np.float32)
    return y

def y_to_rgb(rgb: np.ndarray, y_new: np.ndarray) -> np.ndarray:
    ycrcb = cv2.cvtColor(rgb, cv2.COLOR_RGB2YCrCb).astype(np.float32)
    ycrcb[:, :, 0] = np.clip(y_new, 0, 255)
    out = cv2.cvtColor(ycrcb.astype(np.uint8), cv2.COLOR_YCrCb2RGB)
    return out
