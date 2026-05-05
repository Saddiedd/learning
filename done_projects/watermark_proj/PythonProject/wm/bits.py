import numpy as np

def bytes_to_bits(data: bytes) -> np.ndarray:
    arr = np.frombuffer(data, dtype=np.uint8)
    bits = np.unpackbits(arr)
    return bits.astype(np.uint8)

def bits_to_bytes(bits: np.ndarray) -> bytes:
    bits = bits.astype(np.uint8)
    if bits.size % 8 != 0:
        raise ValueError("bits length must be multiple of 8")
    arr = np.packbits(bits)
    return arr.tobytes()

