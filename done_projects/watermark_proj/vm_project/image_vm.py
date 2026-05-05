import numpy as np
import cv2
import pywt


def _bytes_to_bits(data: bytes) -> np.ndarray:
    return np.unpackbits(np.frombuffer(data, dtype=np.uint8))


def _bits_to_bytes(bits: np.ndarray) -> bytes:
    bits = bits.astype(np.uint8)
    # добьём до кратности 8
    if bits.size % 8 != 0:
        pad = 8 - (bits.size % 8)
        bits = np.pad(bits, (0, pad), mode="constant")
    return np.packbits(bits).tobytes()


def _qim_embed(coeffs: np.ndarray, bits: np.ndarray, delta: float, offset: int = 0) -> np.ndarray:
    flat = coeffs.flatten()
    start = offset
    end = min(start + bits.size, flat.size)
    n = end - start
    if n <= 0:
        return coeffs

    x = flat[start:end]
    b = bits[:n].astype(np.float32)

    q = np.round(x / (2 * delta)) * (2 * delta) + b * delta
    flat[start:end] = q
    return flat.reshape(coeffs.shape)


def _qim_extract(coeffs: np.ndarray, nbits: int, delta: float, offset: int = 0) -> np.ndarray:
    flat = coeffs.flatten()
    start = offset
    end = min(start + nbits, flat.size)
    n = end - start
    if n <= 0:
        return np.zeros(nbits, dtype=np.uint8)

    x = flat[start:end]
    r = np.mod(x, 2 * delta)
    bits = ((r > (delta / 2)) & (r < (3 * delta / 2))).astype(np.uint8)

    if n < nbits:
        bits = np.pad(bits, (0, nbits - n), mode="constant")
    return bits



def _select_positions_prng(arr: np.ndarray, n: int, seed: int = 1234, skip: int = 64) -> np.ndarray:
    total = arr.size
    if skip >= total:
        skip = 0

    rng = np.random.default_rng(seed)
    candidates = np.arange(total, dtype=np.int64)[skip:]

    if n > candidates.size:
        raise ValueError(f"Not enough capacity after skip: need {n}, have {candidates.size}")

    return rng.choice(candidates, size=n, replace=False)



def _qim_embed_sparse(coeffs: np.ndarray, bits: np.ndarray, delta: float, pos: np.ndarray) -> np.ndarray:
    flat = coeffs.flatten()
    n = min(bits.size, pos.size)
    x = flat[pos[:n]]
    b = bits[:n].astype(np.float32)

    q = np.round(x / (2 * delta)) * (2 * delta) + b * delta
    flat[pos[:n]] = q
    return flat.reshape(coeffs.shape)



def _qim_extract_sparse(coeffs: np.ndarray, nbits: int, delta: float, pos: np.ndarray) -> np.ndarray:
    flat = coeffs.flatten()
    x = flat[pos[:nbits]]

    r = np.mod(x, 2 * delta)
    bits = ((r > (delta / 2)) & (r < (3 * delta / 2))).astype(np.uint8)
    return bits




def _repeat_bits(bits: np.ndarray, R: int) -> np.ndarray:
    return np.repeat(bits.astype(np.uint8), R)

def _vote_bits(bits_rep: np.ndarray, R: int) -> np.ndarray:
    bits_rep = bits_rep.astype(np.uint8)
    n = bits_rep.size // R
    bits_rep = bits_rep[: n * R]
    blocks = bits_rep.reshape(n, R)
    return (np.mean(blocks, axis=1) > 0.5).astype(np.uint8)



def embed_png(in_path: str, out_path: str, payload_bytes: bytes, delta: float = 18.0) -> None:
    """
    2-level DWT, QIM, PRNG positions, repeat+vote, embed into LL2+HL2.
    """
    img = cv2.imread(in_path, cv2.IMREAD_COLOR)
    if img is None:
        raise ValueError("Cannot read image")

    ycrcb = cv2.cvtColor(img, cv2.COLOR_BGR2YCrCb)
    Y = ycrcb[:, :, 0].astype(np.float32)

    # pad to multiple of 4 for 2-level DWT
    h0, w0 = Y.shape
    H = (h0 + 3) // 4 * 4
    W = (w0 + 3) // 4 * 4
    Yp = np.pad(Y, ((0, H - h0), (0, W - w0)), mode="edge")

    bits = _bytes_to_bits(payload_bytes)

    # redundancy
    R = 21  # попробуйте 7/9/11/13; важно в extract тоже тот же
    bits_rep = _repeat_bits(bits, R)
    need_bits = bits_rep.size

    # 2-level DWT
    LL1, (LH1, HL1, HH1) = pywt.dwt2(Yp, "haar")
    LL2, (LH2, HL2, HH2) = pywt.dwt2(LL1, "haar")

    # capacity (LL2 + HL2)
    capacity_bits = LL2.size + HL2.size
    print("capacity_bits =", capacity_bits, "need_bits =", need_bits)
    if need_bits > capacity_bits:
        raise ValueError(f"Payload too big: need {need_bits} bits, capacity {capacity_bits} bits")

    # split stream into two bands
    half = need_bits // 2
    b1 = bits_rep[:half]
    b2 = bits_rep[half:]

    # deterministic PRNG positions
    pos1 = _select_positions_prng(LL2, b1.size, seed=1234, skip=64)
    pos2 = _select_positions_prng(HL2, b2.size, seed=5678, skip=64)

    LL2_wm = _qim_embed_sparse(LL2, b1, delta, pos1)
    HL2_wm = _qim_embed_sparse(HL2, b2, delta, pos2)

    # inverse DWT
    LL1_wm = pywt.idwt2((LL2_wm, (LH2, HL2_wm, HH2)), "haar")
    Y_wm = pywt.idwt2((LL1_wm, (LH1, HL1, HH1)), "haar")

    # crop back
    Y_wm = Y_wm[:h0, :w0]
    Y_wm = np.clip(Y_wm, 0, 255).astype(np.uint8)

    ycrcb[:, :, 0] = Y_wm
    out = cv2.cvtColor(ycrcb, cv2.COLOR_YCrCb2BGR)
    cv2.imwrite(out_path, out)



def extract_png(in_path: str, nbytes: int, delta: float = 18.0) -> bytes:
    """
    Extract for the embed_png above (must match R, seeds, skip, bands).
    """
    img = cv2.imread(in_path, cv2.IMREAD_COLOR)
    if img is None:
        raise ValueError("Cannot read image")

    ycrcb = cv2.cvtColor(img, cv2.COLOR_BGR2YCrCb)
    Y = ycrcb[:, :, 0].astype(np.float32)

    # pad to multiple of 4 for 2-level DWT (must match embed)
    h0, w0 = Y.shape
    H = (h0 + 3) // 4 * 4
    W = (w0 + 3) // 4 * 4
    Yp = np.pad(Y, ((0, H - h0), (0, W - w0)), mode="edge")

    nbits = nbytes * 8

    # redundancy (must match embed)
    R = 21
    nbits_rep = nbits * R

    # 2-level DWT
    LL1, (LH1, HL1, HH1) = pywt.dwt2(Yp, "haar")
    LL2, (LH2, HL2, HH2) = pywt.dwt2(LL1, "haar")

    # split stream exactly as in embed
    half = nbits_rep // 2
    n1 = half
    n2 = nbits_rep - half

    pos1 = _select_positions_prng(LL2, n1, seed=1234, skip=64)
    pos2 = _select_positions_prng(HL2, n2, seed=5678, skip=64)

    b1 = _qim_extract_sparse(LL2, n1, delta, pos1)
    b2 = _qim_extract_sparse(HL2, n2, delta, pos2)

    bits_rep = np.concatenate([b1, b2], axis=0)
    bits = _vote_bits(bits_rep, R)

    return _bits_to_bytes(bits)[:nbytes]
