import argparse
import tempfile, os
import uuid
import random
import numpy as np
from cryptography.hazmat.primitives.asymmetric.ed25519 import Ed25519PrivateKey, Ed25519PublicKey

from vm_project.payload import make_payload, pack_and_sign, verify_and_unpack
from vm_project.image_vm import embed_png, extract_png
from vm_project.audio_vm import embed_wav, extract_wav
from vm_project.video_vm import embed_mp4, extract_mp4
from vm_project.attacks import attack_png, attack_wav


def read_bytes(path: str) -> bytes:
    with open(path, "rb") as f:
        return f.read()


def write_bytes(path: str, b: bytes) -> None:
    with open(path, "wb") as f:
        f.write(b)


def cmd_keygen(args):
    sk = Ed25519PrivateKey.generate()
    pk = sk.public_key()
    write_bytes(args.sk, sk.private_bytes_raw())
    write_bytes(args.pk, pk.public_bytes_raw())
    print("Saved:", args.sk, args.pk)

def load_private_key(path: str) -> Ed25519PrivateKey:
    with open(path, "rb") as f:
        raw = f.read()
    return Ed25519PrivateKey.from_private_bytes(raw)

def load_public_key(path: str) -> Ed25519PublicKey:
    with open(path, "rb") as f:
        raw = f.read()
    return Ed25519PublicKey.from_public_bytes(raw)

def cmd_embed(args):
    sk = load_private_key(args.sk)
    content_id = args.content_id or str(uuid.uuid4())
    owner_id = 1
    recipient_id = int(args.recipient.strip("R")) if args.recipient.startswith("R") else int(args.recipient)
    nonce = random.randint(0, 0xFFFFFFFF)
    raw = make_payload(content_id, owner_id, recipient_id, nonce)



    blob = pack_and_sign(raw, sk)
    pk_test = sk.public_key()
    print("self_verify =", verify_and_unpack(blob, pk_test) is not None)

    write_bytes(args.out + ".blob", blob)
    # важно: extractor должен знать, сколько байт ожидать
    # для MVP просто сохраняем длину рядом
    write_bytes(args.out + ".len", str(len(blob)).encode("utf-8"))

    if args.mode == "png":
        embed_png(args.inp, args.out, blob, delta=args.delta)
    elif args.mode == "wav":
        embed_wav(args.inp, args.out, blob, delta=args.delta_audio)
    elif args.mode == "mp4":
        embed_mp4(args.inp, args.out, blob, every_n_frames=args.every, delta=args.delta)
    else:
        raise ValueError("Unknown mode")

    print("Embedded. payload_len =", len(blob))
    print("Payload:", raw)


def cmd_extract(args):
    pk = load_public_key(args.pk)
    try:
        sk_test = load_private_key("ed25519_sk.bin")
        pk_from_sk = sk_test.public_key().public_bytes_raw()
        pk_file = read_bytes(args.pk)
        print("pk_matches_sk =", (pk_from_sk == pk_file))
    except Exception as e:
        print("pk/sk check failed:", e)
    nbytes = int(read_bytes(args.inp + ".len").decode("utf-8"))

    if args.mode == "png":
        blob = extract_png(args.inp, nbytes=nbytes, delta=args.delta)
        #orig = read_bytes(args.inp + ".blob")
        #print("same_bytes =", blob == orig)

        orig_blob_path = "demo_assets/wm.png.blob"
        if os.path.exists(orig_blob_path):
            orig = read_bytes(orig_blob_path)[:nbytes]
            cur = blob[:nbytes]

            byte_diff = sum(a != b for a, b in zip(orig, cur))

            # bit diff
            ob = np.unpackbits(np.frombuffer(orig, dtype=np.uint8))
            cb = np.unpackbits(np.frombuffer(cur, dtype=np.uint8))
            bit_diff = int(np.sum(ob != cb))
            ber = bit_diff / (nbytes * 8)

            print("byte_diff =", byte_diff, "of", nbytes)
            print("bit_diff  =", bit_diff, "of", nbytes * 8, "BER =", ber)

    elif args.mode == "wav":
        blob = extract_wav(args.inp, nbytes=nbytes, delta=args.delta_audio)
    elif args.mode == "mp4":
        blob = extract_mp4(args.inp, nbytes=nbytes, every_n_frames=args.every, delta=args.delta)
    else:
        raise ValueError("Unknown mode")

    payload = verify_and_unpack(blob, pk)

    if payload is None and args.mode == "png":
        import cv2



        # исходный размер, к которому будем приводить
        img0 = cv2.imread(args.inp, cv2.IMREAD_COLOR)
        H, W = img0.shape[:2]

        # перебор масштабов вокруг 1.0 (можно расширить диапазон)
        scales = [0.5, 0.55, 0.6, 0.65, 0.7, 0.75, 0.8, 0.85, 0.9, 0.95, 1.0, 1.05, 1.1]

        for s in scales:
            # сначала уменьшим/увеличим
            tmp = cv2.resize(img0, (int(W * s), int(H * s)),
                             interpolation=cv2.INTER_AREA if s < 1 else cv2.INTER_LINEAR)
            # потом обратно к (W,H) — чтобы extractor работал как обычно
            tmp = cv2.resize(tmp, (W, H), interpolation=cv2.INTER_LINEAR)

            # сохраним во временный файл и попробуем извлечь
            with tempfile.NamedTemporaryFile(suffix=".png", delete=False) as f:
                tmp_path = f.name
            cv2.imwrite(tmp_path, tmp)

            blob2 = extract_png(tmp_path, nbytes=nbytes, delta=args.delta)
            os.remove(tmp_path)

            payload2 = verify_and_unpack(blob2, pk)
            if payload2 is not None:
                print("VERIFY OK (scale search), scale =", s)
                print(payload2)
                return

        print("VERIFY FAILED (even after scale search)")
        return

    if payload is None:
        print("VERIFY FAILED")
    else:
        print("VERIFY OK")
        print(payload)


def cmd_attack(args):
    if args.mode == "png":
        attack_png(args.inp, args.out,
                   jpeg_quality=args.jpeg,
                   resize_scale=args.resize,
                   crop_scale=args.crop,
                   noise_sigma=args.noise,
                   printscan_sim=args.printscan)
        print("Attacked PNG saved:", args.out)
    elif args.mode == "wav":
        attack_wav(args.inp, args.out, snr_db=args.snr, resample_sr=args.resample)
        print("Attacked WAV saved:", args.out)


def main():
    p = argparse.ArgumentParser()
    sub = p.add_subparsers(dest="cmd", required=True)

    p_key = sub.add_parser("keygen")
    p_key.add_argument("--sk", default="ed25519_sk.bin")
    p_key.add_argument("--pk", default="ed25519_pk.bin")
    p_key.set_defaults(func=cmd_keygen)

    p_emb = sub.add_parser("embed")
    p_emb.add_argument("mode", choices=["png", "wav", "mp4"])
    p_emb.add_argument("--inp", required=True)
    p_emb.add_argument("--out", required=True)
    p_emb.add_argument("--sk", default="ed25519_sk.bin")
    p_emb.add_argument("--owner", default="TEAM")
    p_emb.add_argument("--recipient", default="R1")
    p_emb.add_argument("--content_id", default="")
    p_emb.add_argument("--delta", type=float, default=6.0)
    p_emb.add_argument("--delta_audio", type=float, default=0.02)
    p_emb.add_argument("--every", type=int, default=10)
    p_emb.set_defaults(func=cmd_embed)

    p_ext = sub.add_parser("extract")
    p_ext.add_argument("mode", choices=["png", "wav", "mp4"])
    p_ext.add_argument("--inp", required=True)
    p_ext.add_argument("--pk", default="ed25519_pk.bin")
    p_ext.add_argument("--delta", type=float, default=6.0)
    p_ext.add_argument("--delta_audio", type=float, default=0.02)
    p_ext.add_argument("--every", type=int, default=10)
    p_ext.set_defaults(func=cmd_extract)

    p_att = sub.add_parser("attack")
    p_att.add_argument("mode", choices=["png", "wav"])
    p_att.add_argument("--inp", required=True)
    p_att.add_argument("--out", required=True)
    # png
    p_att.add_argument("--jpeg", type=int, default=40)
    p_att.add_argument("--resize", type=float, default=0.7)
    p_att.add_argument("--crop", type=float, default=0.85)
    p_att.add_argument("--noise", type=float, default=5.0)
    p_att.add_argument("--printscan", action="store_true")
    # wav
    p_att.add_argument("--snr", type=float, default=25.0)
    p_att.add_argument("--resample", type=int, default=16000)
    p_att.set_defaults(func=cmd_attack)

    args = p.parse_args()
    args.func(args)


if __name__ == "__main__":
    main()
