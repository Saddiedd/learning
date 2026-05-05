import cv2
import numpy as np
from skimage.metrics import structural_similarity as ssim


def psnr(img_a_path: str, img_b_path: str) -> float:
    a = cv2.imread(img_a_path, cv2.IMREAD_COLOR)
    b = cv2.imread(img_b_path, cv2.IMREAD_COLOR)
    a = a.astype(np.float32)
    b = b.astype(np.float32)
    mse = np.mean((a - b) ** 2) + 1e-12
    return 10.0 * np.log10((255.0 ** 2) / mse)


def ssim_rgb(img_a_path: str, img_b_path: str) -> float:
    a = cv2.imread(img_a_path, cv2.IMREAD_COLOR)
    b = cv2.imread(img_b_path, cv2.IMREAD_COLOR)
    a = cv2.cvtColor(a, cv2.COLOR_BGR2RGB)
    b = cv2.cvtColor(b, cv2.COLOR_BGR2RGB)
    return float(ssim(a, b, channel_axis=2, data_range=255))
