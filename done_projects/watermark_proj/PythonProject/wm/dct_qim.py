import numpy as np
import cv2

BS = 8
CENTER = 128.0

# Средние частоты (можно расширять список)
COEFFS = [
    (1,2),(2,1),(2,2),
    (1,3),(3,1),(2,3),(3,2),
    (2,4),(4,2),(3,3),
    (1,4),(4,1),(3,4),(4,3),
    (2,5),(5,2),(3,5),(5,3),
]
# <<< ВОТ ЭТО ГЛАВНОЕ >>>
REP = 3  # повторяем каждый бит REP раз в разных блоках

def _block_view(img: np.ndarray, bs: int = BS, ox: int = 0, oy: int = 0):
    """
    Делает view на 8x8 блоки, но с пиксельным сдвигом (ox, oy) в пределах [0..bs-1].
    Это нужно для "пересинхронизации" после crop/resize.
    """
    h, w = img.shape
    ox = int(ox); oy = int(oy)
    ox = max(0, min(ox, bs - 1))
    oy = max(0, min(oy, bs - 1))

    img2 = img[oy:, ox:]
    h2, w2 = (img2.shape[0] // bs) * bs, (img2.shape[1] // bs) * bs
    core = img2[:h2, :w2]
    blocks = core.reshape(h2 // bs, bs, w2 // bs, bs).swapaxes(1, 2)
    return blocks, h2, w2



def extract_y_dct_corrs(y: np.ndarray, nbits: int, key: int = 12345, ox: int = 0, oy: int = 0) -> np.ndarray:
    y_in = y.astype(np.float32)
    blocks, _, _ = _block_view(y_in, BS, ox=ox, oy=oy)

    nbh, nbw = blocks.shape[0], blocks.shape[1]
    nblocks = nbh * nbw

    needed = nbits * REP
    if needed > nblocks:
        raise ValueError(f"Not enough blocks: need {needed}, have {nblocks}.")

    rng = np.random.default_rng(key)
    idx = np.arange(nblocks)
    rng.shuffle(idx)

    corrs_rep = np.zeros(needed, dtype=np.float32)

    for i in range(needed):
        bi = idx[i]
        rr = bi // nbw
        cc = bi % nbw

        block = blocks[rr, cc].astype(np.float32)
        block_c = block - CENTER
        dct = cv2.dct(block_c)

        rng_i = np.random.default_rng((key * 1000003 + i) & 0xFFFFFFFF)
        pn = rng_i.choice([-1.0, 1.0], size=len(COEFFS)).astype(np.float32)

        corr = 0.0
        for k, (u, v) in enumerate(COEFFS):
            corr += float(dct[u, v]) * float(pn[k])

        corrs_rep[i] = corr

    corrs = corrs_rep.reshape(nbits, REP).mean(axis=1)
    return corrs.astype(np.float32)

def embed_y_dct_qim(  # имя оставили, чтобы cli.py не менять
    y: np.ndarray,
    bits: np.ndarray,
    key: int = 12345,
    delta: float = 16.0,  # используем как alpha
    uv: tuple[int, int] = (2, 3),  # не используется, оставлено для совместимости
) -> np.ndarray:
    alpha = float(delta)

    y_in = y.astype(np.float32)
    y_out = y_in.copy()

    blocks, h2, w2 = _block_view(y_in, BS)
    nbh, nbw = blocks.shape[0], blocks.shape[1]
    nblocks = nbh * nbw

    needed = bits.size * REP
    if needed > nblocks:
        raise ValueError(f"Not enough blocks: need {needed}, have {nblocks}. "
                         f"Reduce payload or REP.")

    rng = np.random.default_rng(key)
    idx = np.arange(nblocks)
    rng.shuffle(idx)

    # Встраиваем каждый бит REP раз
    for j, b in enumerate(bits):
        sgn = 1.0 if int(b) == 1 else -1.0

        for rrep in range(REP):
            i = j * REP + rrep  # глобальный индекс "встраивания"
            bi = idx[i]
            rr = bi // nbw
            cc = bi % nbw

            block = blocks[rr, cc].astype(np.float32)
            block_c = block - CENTER

            dct = cv2.dct(block_c)

            # PN зависит от (key, i) — должен совпасть на извлечении
            rng_i = np.random.default_rng((key * 1000003 + i) & 0xFFFFFFFF)
            pn = rng_i.choice([-1.0, 1.0], size=len(COEFFS)).astype(np.float32)

            for k, (u, v) in enumerate(COEFFS):
                dct[u, v] += sgn * alpha * pn[k]

            idct = cv2.idct(dct) + CENTER
            idct = np.clip(idct, 0, 255)
            blocks[rr, cc] = idct

    core_out = blocks.swapaxes(1, 2).reshape(h2, w2)
    y_out[:h2, :w2] = core_out
    return y_out


def extract_y_dct_qim(  # имя оставили, чтобы cli.py не менять
    y: np.ndarray,
    nbits: int,
    key: int = 12345,
    delta: float = 16.0,  # alpha не нужен на извлечении
    uv: tuple[int, int] = (2, 3),  # не используется
) -> np.ndarray:
    y_in = y.astype(np.float32)
    blocks, _, _ = _block_view(y_in, BS)

    nbh, nbw = blocks.shape[0], blocks.shape[1]
    nblocks = nbh * nbw

    needed = nbits * REP
    if needed > nblocks:
        raise ValueError(f"Not enough blocks: need {needed}, have {nblocks}. "
                         f"Reduce nbits or REP.")

    rng = np.random.default_rng(key)
    idx = np.arange(nblocks)
    rng.shuffle(idx)

    # Считаем корреляции для каждого повторения
    corrs_rep = np.zeros(needed, dtype=np.float32)

    for i in range(needed):
        bi = idx[i]
        rr = bi // nbw
        cc = bi % nbw

        block = blocks[rr, cc].astype(np.float32)
        block_c = block - CENTER
        dct = cv2.dct(block_c)

        rng_i = np.random.default_rng((key * 1000003 + i) & 0xFFFFFFFF)
        pn = rng_i.choice([-1.0, 1.0], size=len(COEFFS)).astype(np.float32)

        corr = 0.0
        for k, (u, v) in enumerate(COEFFS):
            corr += float(dct[u, v]) * float(pn[k])

        corrs_rep[i] = corr

    # Агрегируем REP повторов на 1 бит
    corrs = corrs_rep.reshape(nbits, REP).mean(axis=1)

    # Адаптивный порог (убирает смещение)
    tau = float(np.median(corrs))
    bits = (corrs > tau).astype(np.uint8)
    return bits
