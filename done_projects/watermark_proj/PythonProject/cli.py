import argparse
import os
import json
import math
import numpy as np
import cv2

from wm.io import imread_rgb, imwrite_rgb, rgb_to_y, y_to_rgb
from wm.bits import bytes_to_bits, bits_to_bytes
from wm.ecc import RSECC
from wm.crypto import (
    gen_keypair,
    sign,
    verify,
    save_private_key_pem,
    save_public_key_pem,
    load_private_key_pem,
    load_public_key_pem,
)

# --- DCT backend (always present in your project) ---
from wm.dct_qim import embed_y_dct_qim, extract_y_dct_qim, extract_y_dct_corrs

# --- optional SVD backend (if you add wm/svd_qim.py) ---
try:
    from wm.svd_qim import embed_y_svd_qim, extract_y_svd_corrs  # type: ignore
    _HAS_SVD = True
except Exception:
    embed_y_svd_qim = None
    extract_y_svd_corrs = None
    _HAS_SVD = False

from wm.attack import attack_jpeg, attack_resize, attack_crop


def build_payload(owner: str, content_id: str, user_id: str, nonce: int) -> bytes:
    obj = {"o": owner, "c": content_id, "u": user_id, "n": nonce}
    return json.dumps(obj, separators=(",", ":"), ensure_ascii=False).encode("utf-8")


def rs_encoded_len(msg_len: int, nsym: int) -> int:
    """
    reedsolo.RSCodec кодирует блоками по (255 - nsym) байт,
    к каждому блоку добавляет nsym байт паритета.
    """
    k = 255 - nsym
    blocks = math.ceil(msg_len / k)
    return msg_len + blocks * nsym


def _rescale_y_back_to_same(y: np.ndarray, s: float) -> np.ndarray:
    """
    Рескейлим в s раз и возвращаем обратно к исходному размеру.
    Это нужно для небольшого scale-search при crop/print-scan.
    """
    h, w = y.shape
    nh = max(8, int(round(h * s)))
    nw = max(8, int(round(w * s)))
    tmp = cv2.resize(y, (nw, nh), interpolation=cv2.INTER_CUBIC)
    back = cv2.resize(tmp, (w, h), interpolation=cv2.INTER_CUBIC)
    return back.astype(np.float32)


def _get_backend(backend: str):
    """
    Returns (embed_fn, extract_corrs_fn).
    embed_fn: (y, bits, key, delta) -> y_wm
    extract_corrs_fn: (y, nbits_total, key, ox, oy) -> corrs
    """
    backend = (backend or "dct").lower().strip()
    if backend == "dct":
        return embed_y_dct_qim, extract_y_dct_corrs

    if backend == "svd":

        if not _HAS_SVD or embed_y_svd_qim is None or extract_y_svd_corrs is None:
            raise RuntimeError(
                "SVD backend is not available. Add wm/svd_qim.py with "
                "embed_y_svd_qim and extract_y_svd_corrs, or use --backend dct."
            )
        return embed_y_svd_qim, extract_y_svd_corrs

    raise ValueError(f"Unknown backend: {backend}. Use dct or svd.")


def main():
    p = argparse.ArgumentParser()
    sub = p.add_subparsers(dest="cmd", required=True)

    # --- keygen ---
    k = sub.add_parser("keygen")
    k.add_argument("--out_dir", required=True)

    # --- embed ---
    e = sub.add_parser("embed")
    e.add_argument("--inp", required=True)
    e.add_argument("--out", required=True)
    e.add_argument("--sk", required=True)
    e.add_argument("--pk", required=True)
    e.add_argument("--owner", default="team")
    e.add_argument("--content_id", default="demo1")
    e.add_argument("--user_id", default="userA")
    e.add_argument("--nonce", type=int, default=1)

    e.add_argument("--backend", default="dct", choices=["dct", "svd"])
    e.add_argument("--key", type=int, default=12345)
    e.add_argument("--delta", type=float, default=16.0)  # dct: alpha; svd: QIM step
    e.add_argument("--nsym", type=int, default=64)
    e.add_argument("--payload_bytes", type=int, default=120)

    e.add_argument("--jpeg", type=int, default=None, help="If output is jpg, quality param")

    # --- extract ---
    x = sub.add_parser("extract")
    x.add_argument("--inp", required=True)
    x.add_argument("--pk", required=True)

    x.add_argument("--backend", default="dct", choices=["dct", "svd"])
    x.add_argument("--key", type=int, default=12345)
    x.add_argument("--delta", type=float, default=16.0)  # kept for compatibility
    x.add_argument("--nsym", type=int, default=64)
    x.add_argument("--payload_bytes", type=int, default=120)
    x.add_argument("--sig_len", type=int, default=64, help="Ed25519 signature length")

    # scale-search for crop/geometry
    x.add_argument(
        "--scale_search",
        action="store_true",
        help="Enable small scale-search (useful for crop/resize/print-scan)",
    )
    x.add_argument(
        "--scales",
        default="0.98,1.00,1.02",
        help="Comma-separated scales for scale-search, e.g. 0.96,0.98,1.00,1.02,1.04",
    )

    # --- attack ---
    a = sub.add_parser("attack")
    a.add_argument("--inp", required=True)
    a.add_argument("--out", required=True)
    a.add_argument("--jpeg", type=int, default=None)
    a.add_argument("--resize", type=float, default=None)
    a.add_argument("--crop", type=float, default=None)

    args = p.parse_args()

    # --- optional debug: show which module is used ---
    try:
        import wm.dct_qim as dq
        print("[DEBUG] dct_qim file:", dq.__file__)
        print("[DEBUG] has REP:", hasattr(dq, "REP"), "REP=", getattr(dq, "REP", None))
    except Exception:
        pass

    try:
        if _HAS_SVD:
            import wm.svd_qim as sq  # type: ignore
            print("[DEBUG] svd_qim file:", sq.__file__)
            print("[DEBUG] has REP:", hasattr(sq, "REP"), "REP=", getattr(sq, "REP", None))
        else:
            print("[DEBUG] svd_qim: not available")
    except Exception:
        pass

    if args.cmd == "keygen":
        os.makedirs(args.out_dir, exist_ok=True)
        sk, pk = gen_keypair()
        save_private_key_pem(os.path.join(args.out_dir, "ed25519_sk.pem"), sk)
        save_public_key_pem(os.path.join(args.out_dir, "ed25519_pk.pem"), pk)
        print("Saved keys to", args.out_dir)
        return

    if args.cmd == "attack":
        rgb = imread_rgb(args.inp)
        out = rgb
        if args.jpeg is not None:
            out = attack_jpeg(out, args.jpeg)
        if args.resize is not None:
            out = attack_resize(out, args.resize)
        if args.crop is not None:
            out = attack_crop(out, args.crop)

        imwrite_rgb(
            args.out,
            out,
            jpeg_quality=args.jpeg if args.out.lower().endswith((".jpg", ".jpeg")) else None,
        )
        print("Attacked saved:", args.out)
        return

    if args.cmd == "embed":
        embed_fn, _ = _get_backend(args.backend)

        if args.backend == "svd":
            import wm.svd_qim as sq
            sq.DELTA = args.delta

        sk = load_private_key_pem(args.sk)
        pk = load_public_key_pem(args.pk)  # sanity check

        rgb = imread_rgb(args.inp)
        y = rgb_to_y(rgb)

        payload = build_payload(args.owner, args.content_id, args.user_id, args.nonce)
        if len(payload) > args.payload_bytes:
            raise ValueError(f"payload too large: {len(payload)} > {args.payload_bytes}")

        payload_padded = payload + b"\x00" * (args.payload_bytes - len(payload))
        header = len(payload).to_bytes(2, "big")

        to_sign = header + payload_padded
        sig = sign(sk, to_sign)
        assert verify(pk, to_sign, sig)

        msg = to_sign + sig

        ecc = RSECC(nsym=args.nsym)
        codeword = ecc.encode(msg)
        bits = bytes_to_bits(codeword)

        # ===== PREAMBLE (pilot) =====
        PREAMBLE_LEN = 256
        preamble = np.tile(np.array([1, 0], dtype=np.uint8), PREAMBLE_LEN // 2)
        bits = np.concatenate([preamble, bits])
        # ============================

        # ===== DEBUG: Y-domain self-test (no RGB) =====
        bits_test = bits.copy()
        y_test = embed_fn(y, bits_test, key=args.key, delta=args.delta)
        if args.backend == "svd":
            import wm.svd_qim as sq
            sq.DELTA = args.delta

            PREAMBLE_LEN = 256
            preamble = np.tile(np.array([1, 0], dtype=np.uint8), PREAMBLE_LEN // 2)

            corrs = extract_y_svd_corrs(y_test, bits_test.size, key=args.key, ox=0, oy=0)

            corr_pre = corrs[:PREAMBLE_LEN]
            mu1 = float(np.mean(corr_pre[preamble == 1]))
            mu0 = float(np.mean(corr_pre[preamble == 0]))
            tau = (mu0 + mu1) / 2.0
            invert = mu1 < mu0

            bits_rec = (corrs > tau).astype(np.uint8) if not invert else (corrs < tau).astype(np.uint8)

            bit_errors = int(np.sum(bits_test != bits_rec))
            print("[DEBUG] SVD self-test (Y only): bit errors:", bit_errors, "BER:", bit_errors / bits_test.size)

        # NOTE: this self-test uses thresholding extractor from DCT only.
        # For SVD (and for authoritative extraction), use 'extract' command.
        if args.backend == "dct":
            bits_rec = extract_y_dct_qim(y_test, bits_test.size, key=args.key, delta=args.delta)
            bit_errors = int(np.sum(bits_test != bits_rec))
            print("[DEBUG] Y-domain self-test (no RGB):")
            print("  backend:", args.backend)
            print("  bits:", bits_test.size)
            print("  bit errors:", bit_errors)
            print("  BER:", bit_errors / bits_test.size)
        else:
            print("[DEBUG] Y-domain self-test skipped for backend:", args.backend)
        # =============================================

        y_wm = embed_fn(y, bits, key=args.key, delta=args.delta)
        y_wm = np.rint(np.clip(y_wm, 0, 255)).astype(np.float32)
        if args.backend == "svd":
            # Y-preserving lift: add same delta to all RGB channels
            y0 = rgb_to_y(rgb).astype(np.float32)
            d = (y_wm - y0).astype(np.float32)
            rgb_f = rgb.astype(np.float32)
            rgb_wm = np.rint(np.clip(rgb_f + d[:, :, None], 0, 255)).astype(np.uint8)
        else:
            rgb_wm = y_to_rgb(rgb, y_wm)

        # ===== DEBUG: Y-RGB-Y consistency =====
        y_roundtrip = rgb_to_y(rgb_wm)
        diff = np.abs(y_roundtrip - y_wm)
        print("[DEBUG] Y->RGB->Y diff:")
        print("  max:", float(diff.max()))
        print("  mean:", float(diff.mean()))
        # ====================================

        imwrite_rgb(args.out, rgb_wm, jpeg_quality=args.jpeg)
        print("Embedded saved:", args.out)
        print("backend:", args.backend)
        print(
            "payload bytes:", len(payload),
            "msg bytes:", len(msg),
            "codeword bytes:", len(codeword),
            "bits:", bits.size,
            "total bits (with preamble):", bits.size + PREAMBLE_LEN,
        )
        return

    if args.cmd == "extract":
        _, extract_corrs_fn = _get_backend(args.backend)

        if args.backend == "svd":
            import wm.svd_qim as sq
            sq.DELTA = args.delta

        pk = load_public_key_pem(args.pk)

        rgb = imread_rgb(args.inp)
        y0 = rgb_to_y(rgb).astype(np.float32)

        PREAMBLE_LEN = 256
        preamble = np.tile(np.array([1, 0], dtype=np.uint8), PREAMBLE_LEN // 2)

        msg_len = 2 + args.payload_bytes + args.sig_len
        codeword_len = rs_encoded_len(msg_len, args.nsym)
        code_bits = codeword_len * 8

        # читаем preamble + payload
        nbits_total = PREAMBLE_LEN + code_bits

        # --- build scale list ---
        if args.scale_search:
            try:
                scales = [float(s.strip()) for s in args.scales.split(",") if s.strip()]
            except Exception:
                scales = [0.98, 1.00, 1.02]
        else:
            scales = [1.00]

        best = None

        for s in scales:
            y = y0 if abs(s - 1.0) < 1e-9 else _rescale_y_back_to_same(y0, s)

            bs = 8
            if args.backend == "svd":
                import wm.svd_qim as sq
                bs = sq.BS

            for oy in range(0, bs):
                for ox in range(0, bs):
                    # NOTE: delta is not used here; kept in CLI for compatibility
                    corrs = extract_corrs_fn(y, nbits_total, key=args.key, ox=ox, oy=oy)

                    corr_pre = corrs[:PREAMBLE_LEN]
                    corr_pay = corrs[PREAMBLE_LEN:]  # length should be code_bits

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
                        best = {
                            "pre_err": pre_err,
                            "ox": ox,
                            "oy": oy,
                            "scale": s,
                            "mu0": mu0,
                            "mu1": mu1,
                            "tau": tau,
                            "invert": invert,
                            "bits_hat": bits_pay,
                            "bits_pre": bits_pre,
                        }

        print(
            "[DEBUG] backend:", args.backend,
            "best scale:", best["scale"],
            "ox:", best["ox"],
            "oy:", best["oy"],
            "preamble errors:", best["pre_err"],
        )
        print(
            "[DEBUG] preamble mu0:", best["mu0"],
            "mu1:", best["mu1"],
            "tau:", best["tau"],
            "invert:", best["invert"],
        )
        print("[DEBUG] preamble errors:", best["pre_err"], "of", PREAMBLE_LEN)

        bits_hat = best["bits_hat"]
        print("[DEBUG] preamble BER:", best["pre_err"] / PREAMBLE_LEN)
        print("[DEBUG] mu1-mu0:", best["mu1"] - best["mu0"])
        print("[DEBUG] Extracted bits:", bits_hat.size)
        ones = int(np.sum(bits_hat))
        print("[DEBUG] ones:", ones, "zeros:", bits_hat.size - ones)

        codeword_hat = bits_to_bytes(bits_hat)

        ecc = RSECC(nsym=args.nsym)
        try:
            msg = ecc.decode(codeword_hat)
        except Exception as ex:
            print("ECC decode failed:", ex)
            return

        plen = int.from_bytes(msg[:2], "big")
        payload_padded = msg[2 : 2 + args.payload_bytes]
        sig = msg[2 + args.payload_bytes : 2 + args.payload_bytes + args.sig_len]

        to_verify = msg[: 2 + args.payload_bytes]
        ok = verify(pk, to_verify, sig)

        payload = payload_padded[:plen]

        print("VERIFY:", ok)
        print("payload:", payload.decode("utf-8", errors="replace"))
        return


if __name__ == "__main__":
    main()
