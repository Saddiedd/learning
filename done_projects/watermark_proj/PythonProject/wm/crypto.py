from cryptography.hazmat.primitives.asymmetric.ed25519 import Ed25519PrivateKey, Ed25519PublicKey
from cryptography.hazmat.primitives import serialization

def gen_keypair():
    sk = Ed25519PrivateKey.generate()
    pk = sk.public_key()
    return sk, pk

def sign(sk: Ed25519PrivateKey, message: bytes) -> bytes:
    return sk.sign(message)

def verify(pk: Ed25519PublicKey, message: bytes, sig: bytes) -> bool:
    try:
        pk.verify(sig, message)
        return True
    except Exception:
        return False

def save_private_key_pem(path: str, sk: Ed25519PrivateKey) -> None:
    pem = sk.private_bytes(
        encoding=serialization.Encoding.PEM,
        format=serialization.PrivateFormat.PKCS8,
        encryption_algorithm=serialization.NoEncryption(),
    )
    with open(path, "wb") as f:
        f.write(pem)

def save_public_key_pem(path: str, pk: Ed25519PublicKey) -> None:
    pem = pk.public_bytes(
        encoding=serialization.Encoding.PEM,
        format=serialization.PublicFormat.SubjectPublicKeyInfo,
    )
    with open(path, "wb") as f:
        f.write(pem)

def load_private_key_pem(path: str) -> Ed25519PrivateKey:
    with open(path, "rb") as f:
        data = f.read()
    return serialization.load_pem_private_key(data, password=None)

def load_public_key_pem(path: str) -> Ed25519PublicKey:
    with open(path, "rb") as f:
        data = f.read()
    return serialization.load_pem_public_key(data)
