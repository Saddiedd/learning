import numpy as np

# =========================================================
# SVD + QIM watermarking backend (compatible with your CLI)
# =========================================================

# Block size (keep 8 while cli.py searches ox/oy in range(0, 8))
BS = 8

# Centering improves numerical behavior (like your DCT code)
CENTER = 128.0

# Repeat each bit REP times in different blocks (robustness vs capacity)
REP = 4

# Which singular values to embed into (0 is the largest; usually avoid 0)
# Start small for stability; you can later expand to [1,2,3,4] if needed.
S_IDX = [0, 1]

# Extraction needs delta too, but cli.py calls extract_y_svd_corrs without delta.
# So we keep it as a module-global which cli.py sets before extraction:
#   import wm.svd_qim as sq
#   sq.DELTA = args.delta
DELTA = 8.0


def _block_view(img: np.ndarray, bs: int = BS, ox: int = 0, oy: int = 0):
    """
    View into bs×bs blocks with pixel shift (ox, oy) in [0..bs-1]
    to help resynchronization after crop/resize.
    """
    h, w = img.shape
    ox = int(max(0, min(int(ox), bs - 1)))
    oy = int(max(0, min(int(oy), bs - 1)))

    img2 = img[oy:, ox:]
    h2 = (img2.shape[0] // bs) * bs
    w2 = (img2.shape[1] // bs) * bs
    core = img2[:h2, :w2]

    # shape: (nbh, nbw, bs, bs)
    blocks = core.reshape(h2 // bs, bs, w2 // bs, bs).swapaxes(1, 2)
    return blocks, h2, w2


def _qim_quantize(x: float, delta: float, offset: float) -> float:
    """
    Quantize x to a delta-grid with phase offset (0 or delta/2).
    """
    return float(delta * np.round((x - offset) / delta) + offset)


def _dither(key: int, i: int, si: int, delta: float) -> float:
    rng = np.random.default_rng((key * 1000003 + i * 9176 + si * 1315423911) & 0xFFFFFFFF)
    return float(rng.random() * delta)  # [0, delta)

def embed_y_svd_qim(
    y: np.ndarray,
    bits: np.ndarray,
    key: int = 12345,
    delta: float = 8.0,  # QIM step (will also update global DELTA)
    uv: tuple[int, int] = (2, 3),  # unused, kept for CLI compatibility
) -> np.ndarray:
    """
    Embed bits into Y channel using SVD + QIM on selected singular values.
    Each bit is embedded REP times in different pseudo-random blocks.

    PN (±1) per singular index is used as a per-coefficient bit inversion:
      b_eff = b XOR (pn<0)
    so extractor must "un-invert" similarly.
    """
    global DELTA
    DELTA = float(delta)

    if DELTA <= 0:
        raise ValueError("delta must be > 0")

    y_in = y.astype(np.float32)
    y_out = y_in.copy()

    blocks, h2, w2 = _block_view(y_in, BS, ox=0, oy=0)
    nbh, nbw = blocks.shape[0], blocks.shape[1]
    nblocks = nbh * nbw

    bits_u8 = bits.astype(np.uint8).ravel()
    needed = int(bits_u8.size) * int(REP)
    print("[DEBUG] SVD blocks:", nblocks, "needed:", needed, "BS:", BS, "REP:", REP, "bits:", bits_u8.size)
    if needed > nblocks:
        raise ValueError(
            f"Not enough blocks: need {needed}, have {nblocks}. "
            f"Reduce payload or REP."
        )

    rng = np.random.default_rng(key)
    idx = np.arange(nblocks)
    rng.shuffle(idx)

    for j, b in enumerate(bits_u8):
        b = int(b)

        for rrep in range(int(REP)):
            i = j * int(REP) + rrep
            bi = int(idx[i])
            rr = bi // nbw
            cc = bi % nbw

            # --- IMPORTANT: SVD in float64 for stability ---
            block = blocks[rr, cc].astype(np.float64) - CENTER

            U, S, Vt = np.linalg.svd(block, full_matrices=False)

            # PN depends on (key, i) => must match extraction
            pn = np.ones(len(S_IDX), dtype=np.int8)

            # QIM embed into selected S indices
            for k, si in enumerate(S_IDX):
                if si < 0 or si >= S.size:
                    continue

                # invert bit depending on PN sign for this coefficient
                b_eff = b ^ (1 if pn[k] < 0 else 0)
                off = 0.5 * DELTA if b_eff == 1 else 0.0
                d = _dither(key, i, si, DELTA)
                x = float(S[si]) + d
                S[si] = _qim_quantize(x, DELTA, off) - d

            block_wm = (U @ np.diag(S) @ Vt) + CENTER
            blocks[rr, cc] = np.clip(block_wm, 0, 255).astype(np.float32)

    core_out = blocks.swapaxes(1, 2).reshape(h2, w2)
    y_out[:h2, :w2] = core_out
    return y_out


def extract_y_svd_corrs(
    y: np.ndarray,
    nbits: int,
    key: int = 12345,
    ox: int = 0,
    oy: int = 0,
) -> np.ndarray:
    """
    Return correlation-like float scores of length nbits.

    In cli.py, these scores are thresholded using the PREAMBLE stats,
    and ox/oy are searched to find best alignment.

    NOTE: Uses global DELTA (must match embedding / CLI --delta).
    """
    if float(DELTA) <= 0:
        raise ValueError("DELTA must be > 0 (set wm.svd_qim.DELTA before extraction)")

    y_in = y.astype(np.float32)
    blocks, _, _ = _block_view(y_in, BS, ox=ox, oy=oy)

    nbh, nbw = blocks.shape[0], blocks.shape[1]
    nblocks = nbh * nbw

    needed = int(nbits) * int(REP)
    if needed > nblocks:
        raise ValueError(
            f"Not enough blocks: need {needed}, have {nblocks}. "
            f"Reduce nbits or REP."
        )

    rng = np.random.default_rng(key)
    idx = np.arange(nblocks)
    rng.shuffle(idx)

    corrs_rep = np.zeros(needed, dtype=np.float32)

    for i in range(needed):
        bi = int(idx[i])
        rr = bi // nbw
        cc = bi % nbw

        # --- IMPORTANT: SVD in float64 for stability ---
        block = blocks[rr, cc].astype(np.float64) - CENTER
        _, S, _ = np.linalg.svd(block, full_matrices=False)

        pn = np.ones(len(S_IDX), dtype=np.int8)
        # Stable hard-decision based score:
        # For each selected S[si], decide which lattice (offset 0 or delta/2) is closer,
        # then "un-invert" using PN (since embed used XOR), and vote +1/-1.
        corr = 0.0
        d = float(DELTA)

        for k, si in enumerate(S_IDX):
            if si < 0 or si >= S.size:
                continue

            dith = _dither(key, i, si, d)
            x = float(S[si]) + dith

            q0 = _qim_quantize(x, d, 0.0)
            q1 = _qim_quantize(x, d, 0.5 * d)

            soft = float(abs(x - q0) - abs(x - q1))  # >0 => ближе к "1"
            if pn[k] < 0:
                soft = -soft
            corr += soft

        corrs_rep[i] = float(corr)

    corrs = corrs_rep.reshape(int(nbits), int(REP)).mean(axis=1)
    return corrs.astype(np.float32)
