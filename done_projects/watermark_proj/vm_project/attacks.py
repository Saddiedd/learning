import numpy as np
import cv2
import librosa
import soundfile as sf


def attack_png(in_path: str, out_path: str,
               jpeg_quality: int = 40, resize_scale: float = 0.7,
               crop_scale: float = 0.85, noise_sigma: float = 5.0,
               printscan_sim: bool = False) -> None:
    img = cv2.imread(in_path, cv2.IMREAD_COLOR)
    if img is None:
        raise ValueError("Cannot read image")

    h, w = img.shape[:2]

    # crop
    ch, cw = int(h * crop_scale), int(w * crop_scale)
    y0 = (h - ch) // 2
    x0 = (w - cw) // 2
    img = img[y0:y0 + ch, x0:x0 + cw]

    # resize down & up
    img = cv2.resize(img, (int(cw * resize_scale), int(ch * resize_scale)), interpolation=cv2.INTER_AREA)
    img = cv2.resize(img, (cw, ch), interpolation=cv2.INTER_LINEAR)

    # noise
    noise = np.random.randn(*img.shape).astype(np.float32) * noise_sigma
    img = np.clip(img.astype(np.float32) + noise, 0, 255).astype(np.uint8)

    if printscan_sim:
        # blur + slight gamma/contrast-ish
        img = cv2.GaussianBlur(img, (5, 5), 0)
        img = np.clip(1.05 * img + 3, 0, 255).astype(np.uint8)

    # jpeg save
    cv2.imwrite(out_path, img, [int(cv2.IMWRITE_JPEG_QUALITY), int(jpeg_quality)])


def attack_wav(in_path: str, out_path: str, snr_db: float = 25.0, resample_sr: int = 16000) -> None:
    x, sr = librosa.load(in_path, sr=None, mono=True)

    # resample down/up
    y = librosa.resample(x, orig_sr=sr, target_sr=resample_sr)
    y = librosa.resample(y, orig_sr=resample_sr, target_sr=sr)

    # add noise by SNR
    sig_power = np.mean(y ** 2) + 1e-12
    noise_power = sig_power / (10 ** (snr_db / 10))
    noise = np.random.randn(len(y)) * np.sqrt(noise_power)
    y2 = y + noise

    sf.write(out_path, y2, sr)
