import time
import uuid
from typing import Optional, Dict, Any

from cryptography.hazmat.primitives.asymmetric.ed25519 import Ed25519PrivateKey, Ed25519PublicKey
from reedsolo import RSCodec

# СИЛЬНЫЙ ECC, но без раздувания, потому что тело короткое
RS_NSYM = 160  # исправляет до 80 байт ошибок на блок (очень много)


def make_payload(content_id: str, owner_id: int, recipient_id: int, nonce: int, ts: Optional[int] = None) -> bytes:
    """
    Возвращает RAW payload (28 bytes).
    """
    if ts is None:
        ts = int(time.time())

    cid = uuid.UUID(content_id).bytes  # 16 bytes

    if not (0 <= owner_id <= 65535):
        raise ValueError("owner_id must fit uint16")
    if not (0 <= recipient_id <= 65535):
        raise ValueError("recipient_id must fit uint16")
    if not (0 <= nonce <= 0xFFFFFFFF):
        raise ValueError("nonce must fit uint32")

    return (
        cid +
        owner_id.to_bytes(2, "big") +
        recipient_id.to_bytes(2, "big") +
        int(ts).to_bytes(4, "big") +
        int(nonce).to_bytes(4, "big")
    )


def unpack_payload(raw: bytes) -> Dict[str, Any]:
    """
    RAW (28 bytes) -> dict для красивого вывода.
    """
    if len(raw) != 28:
        raise ValueError("bad raw payload length")
    raw = bytes(raw)
    cid = uuid.UUID(bytes=raw[0:16])
    owner_id = int.from_bytes(raw[16:18], "big")
    recipient_id = int.from_bytes(raw[18:20], "big")
    ts = int.from_bytes(raw[20:24], "big")
    nonce = int.from_bytes(raw[24:28], "big")

    return {
        "content_id": str(cid),
        "owner_id": owner_id,
        "recipient_id": recipient_id,
        "ts": ts,
        "nonce": nonce,
        "v": 1,
    }


def pack_and_sign(raw_payload: bytes, private_key: Ed25519PrivateKey) -> bytes:
    """
    Формат body: [len_raw:2][raw][sig(64)]
    Потом RS encode на всё body.
    """
    if len(raw_payload) > 65535:
        raise ValueError("payload too large")

    sig = private_key.sign(raw_payload)
    body = len(raw_payload).to_bytes(2, "big") + raw_payload + sig

    rsc = RSCodec(RS_NSYM)
    return rsc.encode(body)


def verify_and_unpack(blob: bytes, public_key: Ed25519PublicKey):
    try:
        rsc = RSCodec(RS_NSYM)

        decoded = rsc.decode(blob)[0]      # decoded = bytearray
        body = bytes(decoded)              # <-- ВАЖНО

        n = int.from_bytes(body[:2], "big")
        raw = body[2:2+n]                  # raw = bytes
        sig = body[2+n:2+n+64]             # sig = bytes

        public_key.verify(sig, raw)
        return unpack_payload(raw)
    except Exception as e:
        #print("verify_and_unpack error:", type(e).__name__, str(e))
        return None
