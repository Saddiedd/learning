import numpy as np
import librosa
import soundfile as sf


def _bytes_to_bits(data: bytes) -> np.ndarray:
    return np.unpackbits(np.frombuffer(data, dtype=np.uint8))


def _bits_to_bytes(bits: np.ndarray) -> bytes:
    bits = bits.astype(np.uint8)
    if bits.size % 8 != 0:
        pad = 8 - (bits.size % 8)
        bits = np.pad(bits, (0, pad), mode="constant")
    return np.packbits(bits).tobytes()


def embed_wav(in_path: str, out_path: str, payload_bytes: bytes,
              n_fft: int = 2048, hop: int = 512, delta: float = 0.02,
              fbin_start: int = 30, fbin_step: int = 3) -> None:
    x, sr = librosa.load(in_path, sr=None, mono=True)
    S = librosa.stft(x, n_fft=n_fft, hop_length=hop)
    mag = np.abs(S)
    phase = np.angle(S)

    bits = _bytes_to_bits(payload_bytes)

    # Встраиваем по времени и по частотным биннам (разреженно)
    t_max = mag.shape[1]
    k = 0
    for t in range(0, t_max):
        f = fbin_start + (t % 50) * fbin_step
        if f >= mag.shape[0]:
            continue
        if k >= bits.size:
            break

        # QIM по амплитуде
        a = mag[f, t]
        b = float(bits[k])
        q = np.round(a / (2 * delta)) * (2 * delta) + b * delta
        mag[f, t] = q
        k += 1

    S_wm = mag * np.exp(1j * phase)
    y = librosa.istft(S_wm, hop_length=hop, length=len(x))
    sf.write(out_path, y, sr)


def extract_wav(in_path: str, nbytes: int,
                n_fft: int = 2048, hop: int = 512, delta: float = 0.02,
                fbin_start: int = 30, fbin_step: int = 3) -> bytes:
    x, sr = librosa.load(in_path, sr=None, mono=True)
    S = librosa.stft(x, n_fft=n_fft, hop_length=hop)
    mag = np.abs(S)

    nbits = nbytes * 8
    bits = np.zeros(nbits, dtype=np.uint8)

    t_max = mag.shape[1]
    k = 0
    for t in range(0, t_max):
        f = fbin_start + (t % 50) * fbin_step
        if f >= mag.shape[0]:
            continue
        if k >= nbits:
            break

        a = mag[f, t]
        r = np.mod(a, 2 * delta)
        bits[k] = 1 if r > delta / 2 else 0
        k += 1

    return _bits_to_bytes(bits)[:nbytes]
