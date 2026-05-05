import numpy as np
import cv2

def ber(a: np.ndarray, b: np.ndarray) -> float:
    a = a.astype(np.uint8).ravel()
    b = b.astype(np.uint8).ravel()
    if a.size != b.size:
        raise ValueError("size mismatch")
    return float(np.mean(a != b))

def psnr_rgb(a: np.ndarray, b: np.ndarray) -> float:
    a = a.astype(np.float32)
    b = b.astype(np.float32)
    mse = float(np.mean((a - b) ** 2))
    if mse <= 1e-12:
        return 99.0
    return 10.0 * np.log10((255.0 ** 2) / mse)

def ssim_rgb(a: np.ndarray, b: np.ndarray) -> float:
    # OpenCV SSIM нет “из коробки”, делаем стандартный приближённый вариант
    # через Y (яркость), чтобы было быстро и стабильно.
    a = a.astype(np.uint8)
    b = b.astype(np.uint8)
    a_y = cv2.cvtColor(a, cv2.COLOR_RGB2YCrCb)[:, :, 0].astype(np.float32)
    b_y = cv2.cvtColor(b, cv2.COLOR_RGB2YCrCb)[:, :, 0].astype(np.float32)

    C1 = (0.01 * 255) ** 2
    C2 = (0.03 * 255) ** 2

    mu1 = cv2.GaussianBlur(a_y, (11, 11), 1.5)
    mu2 = cv2.GaussianBlur(b_y, (11, 11), 1.5)

    mu1_sq = mu1 * mu1
    mu2_sq = mu2 * mu2
    mu1_mu2 = mu1 * mu2

    sigma1_sq = cv2.GaussianBlur(a_y * a_y, (11, 11), 1.5) - mu1_sq
    sigma2_sq = cv2.GaussianBlur(b_y * b_y, (11, 11), 1.5) - mu2_sq
    sigma12   = cv2.GaussianBlur(a_y * b_y, (11, 11), 1.5) - mu1_mu2

    ssim_map = ((2 * mu1_mu2 + C1) * (2 * sigma12 + C2)) / ((mu1_sq + mu2_sq + C1) * (sigma1_sq + sigma2_sq + C2))
    return float(np.mean(ssim_map))
