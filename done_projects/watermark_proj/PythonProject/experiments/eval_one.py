import numpy as np

from wm.io import imread_rgb, rgb_to_y, y_to_rgb
from wm.bits import bytes_to_bits, bits_to_bytes
from wm.ecc import RSECC
from wm.crypto import sign, verify, load_private_key_pem, load_public_key_pem
from wm.attack import attack_jpeg, attack_resize, attack_crop
from wm.metrics import ber, psnr_rgb, ssim_rgb

# из cli.py: rs_encoded_len + build_payload (можно импортнуть, или продублировать)
import math, json

def build_payload(owner, content_id, user_id, nonce):
    obj = {"owner": owner, "content_id": content_id, "user_id": user_id, "nonce": nonce}
    return json.dumps(obj, separators=(",", ":"), ensure_ascii=False).encode("utf-8")

def rs_encoded_len(msg_len: int, nsym: int) -> int:
    k = 255 - nsym
    blocks = math.ceil(msg_len / k)
    return msg_len + blocks * nsym

def get_backend(backend: str):
    backend = backend.lower()
    if backend == "dct":
        from wm.dct_qim import embed_y_dct_qim as embed_fn
        from wm.dct_qim import extract_y_dct_corrs as corrs_fn
        return embed_fn, corrs_fn
    elif backend == "svd":
        from wm.svd_qim import embed_y_svd_qim as embed_fn
        from wm.svd_qim import extract_y_svd_corrs as corrs_fn
        return embed_fn, corrs_fn
    else:
        raise ValueError("backend must be dct or svd")

def extract_bits_from_rgb(
    rgb_attacked: np.ndarray,
    backend: str,
    key: int,
    nsym: int,
    payload_bytes: int,
    sig_len: int = 64,
    scale_search: bool = True,
    scales=(0.98, 1.00, 1.02),
):
    embed_fn, corrs_fn = get_backend(backend)
    y0 = rgb_to_y(rgb_attacked).astype(np.float32)

    PREAMBLE_LEN = 256
    preamble = np.tile(np.array([1,0], dtype=np.uint8), PREAMBLE_LEN // 2)

    msg_len = 2 + payload_bytes + sig_len
    codeword_len = rs_encoded_len(msg_len, nsym)
    code_bits = codeword_len * 8
    nbits_total = PREAMBLE_LEN + code_bits

    # ox/oy search (0..7) – как у тебя в cli.py
    best = None
    for s in (scales if scale_search else (1.0,)):
        if abs(s - 1.0) < 1e-9:
            y = y0
        else:
            import cv2
            h, w = y0.shape
            nh, nw = max(8, int(round(h*s))), max(8, int(round(w*s)))
            tmp = cv2.resize(y0, (nw, nh), interpolation=cv2.INTER_CUBIC)
            y = cv2.resize(tmp, (w, h), interpolation=cv2.INTER_CUBIC).astype(np.float32)

        for oy in range(8):
            for ox in range(8):
                corrs = corrs_fn(y, nbits_total, key=key, ox=ox, oy=oy)
                corr_pre = corrs[:PREAMBLE_LEN]
                corr_pay = corrs[PREAMBLE_LEN:]

                mu1 = float(np.mean(corr_pre[preamble == 1]))
                mu0 = float(np.mean(corr_pre[preamble == 0]))
                tau = (mu0 + mu1) / 2.0
                invert = mu1 < mu0

                if not invert:
                    bits_pre = (corr_pre > tau).astype(np.uint8)
                    bits_pay = (corr_pay > tau).astype(np.uint8)
                else:
                    bits_pre = (corr_pre < tau).astype(np.uint8)
                    bits_pay = (corr_pay < tau).astype(np.uint8)

                pre_err = int(np.sum(bits_pre != preamble))
                if best is None or pre_err < best["pre_err"]:
                    best = {"pre_err": pre_err, "bits_pay": bits_pay}

    return best["bits_pay"]

def eval_one(
    img_path: str,
    backend: str,
    sk_path: str,
    pk_path: str,
    key: int,
    delta: float,
    nsym: int,
    payload_bytes: int,
    attacks: list[dict],
):
    embed_fn, _ = get_backend(backend)

    sk = load_private_key_pem(sk_path)
    pk = load_public_key_pem(pk_path)

    rgb = imread_rgb(img_path)
    y = rgb_to_y(rgb)

    payload = build_payload("team","demo1","userA",1)
    payload = payload[:payload_bytes]
    payload_padded = payload + b"\x00" * (payload_bytes - len(payload))
    header = len(payload).to_bytes(2, "big")
    to_sign = header + payload_padded
    sig = sign(sk, to_sign)
    assert verify(pk, to_sign, sig)

    msg = to_sign + sig
    ecc = RSECC(nsym=nsym)
    codeword = ecc.encode(msg)
    bits = bytes_to_bits(codeword)

    PREAMBLE_LEN = 256
    preamble = np.tile(np.array([1,0], dtype=np.uint8), PREAMBLE_LEN // 2)
    bits_all = np.concatenate([preamble, bits])

    y_wm = embed_fn(y, bits_all, key=key, delta=delta)
    rgb_wm = y_to_rgb(rgb, y_wm)

    # Невидимость
    psnr0 = psnr_rgb(rgb, rgb_wm)
    ssim0 = ssim_rgb(rgb, rgb_wm)

    # Устойчивость
    bers = []
    for a in attacks:
        out = rgb_wm
        if "jpeg" in a:   out = attack_jpeg(out, a["jpeg"])
        if "resize" in a: out = attack_resize(out, a["resize"])
        if "crop" in a:   out = attack_crop(out, a["crop"])

        bits_hat = extract_bits_from_rgb(
            out, backend=backend, key=key, nsym=nsym, payload_bytes=payload_bytes
        )
        bers.append(ber(bits, bits_hat))  # сравниваем только payload-биты (без preamble)

    return {
        "psnr": psnr0,
        "ssim": ssim0,
        "ber_mean": float(np.mean(bers)),
        "ber_max": float(np.max(bers)),
        "payload_bits": int(bits.size),
    }
