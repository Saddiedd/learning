import os
import tempfile
from typing import Optional

import cv2
from moviepy import VideoFileClip

from vm_project.image_vm import embed_png, extract_png


def embed_mp4(in_path: str, out_path: str, payload_bytes: bytes,
              every_n_frames: int = 10, delta: float = 6.0) -> None:
    clip = VideoFileClip(in_path)
    fps = clip.fps

    with tempfile.TemporaryDirectory() as tmp:
        frames_dir = os.path.join(tmp, "frames")
        os.makedirs(frames_dir, exist_ok=True)

        # вытаскиваем кадры
        frame_paths = []
        for i, frame in enumerate(clip.iter_frames(fps=fps, dtype="uint8")):
            p = os.path.join(frames_dir, f"f_{i:06d}.png")
            cv2.imwrite(p, cv2.cvtColor(frame, cv2.COLOR_RGB2BGR))
            frame_paths.append(p)

        # встраиваем в каждый N-й кадр
        for i in range(0, len(frame_paths), every_n_frames):
            p_in = frame_paths[i]
            embed_png(p_in, p_in, payload_bytes, delta=delta)

        # собираем обратно через moviepy (быстро и просто)
        # moviepy проще пересобирает через ImageSequenceClip, но чтобы не усложнять:
        from moviepy.video.io.ImageSequenceClip import ImageSequenceClip

        imgs = []
        for p in frame_paths:
            bgr = cv2.imread(p, cv2.IMREAD_COLOR)
            rgb = cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB)
            imgs.append(rgb)

        out_clip = ImageSequenceClip(imgs, fps=fps)
        # аудио сохраняем если было
        out_clip = out_clip.set_audio(clip.audio)
        out_clip.write_videofile(out_path, codec="libx264", audio_codec="aac", verbose=False, logger=None)


def extract_mp4(in_path: str, nbytes: int, every_n_frames: int = 10, delta: float = 6.0) -> bytes:
    clip = VideoFileClip(in_path)
    fps = clip.fps

    votes = []

    with tempfile.TemporaryDirectory() as tmp:
        for i, frame in enumerate(clip.iter_frames(fps=fps, dtype="uint8")):
            if i % every_n_frames != 0:
                continue
            p = os.path.join(tmp, f"f_{i:06d}.png")
            cv2.imwrite(p, cv2.cvtColor(frame, cv2.COLOR_RGB2BGR))
            blob = extract_png(p, nbytes=nbytes, delta=delta)
            votes.append(blob)

    if not votes:
        return b""

    # majority vote по байтам (очень простой)
    import numpy as np
    arr = np.stack([np.frombuffer(v, dtype=np.uint8) for v in votes], axis=0)
    out = np.round(np.mean(arr, axis=0)).astype(np.uint8)
    return out.tobytes()
