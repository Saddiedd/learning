from pathlib import Path
import cv2
import numpy as np
import torch
from torch.utils.data import Dataset


class DraftSegDataset(Dataset):
    """
    Возвращает:
      image: FloatTensor [1,H,W] в [0,1]
      mask:  LongTensor  [H,W] с классами 0..num_classes-1
    """
    def __init__(self, img_dir, mask_dir, size=(512, 512), num_classes=6):
        self.img_paths = sorted(Path(img_dir).glob("*.png"))
        self.mask_paths = sorted(Path(mask_dir).glob("*.png"))
        self.size = size
        self.num_classes = num_classes

        if len(self.img_paths) == 0:
            raise ValueError(f"No images found in {img_dir}")
        if len(self.img_paths) != len(self.mask_paths):
            raise ValueError("images/masks count mismatch")

    def __len__(self):
        return len(self.img_paths)

    def __getitem__(self, idx):
        img_path = self.img_paths[idx]
        mask_path = self.mask_paths[idx]

        img = cv2.imread(str(img_path), cv2.IMREAD_GRAYSCALE)
        mask = cv2.imread(str(mask_path), cv2.IMREAD_GRAYSCALE)

        if img is None:
            raise ValueError(f"Failed to read image: {img_path}")
        if mask is None:
            raise ValueError(f"Failed to read mask: {mask_path}")

        # resize
        img = cv2.resize(img, self.size, interpolation=cv2.INTER_AREA)
        mask = cv2.resize(mask, self.size, interpolation=cv2.INTER_NEAREST)

        # image -> float32 [0,1], shape [1,H,W]
        img = img.astype(np.float32) / 255.0
        img = np.expand_dims(img, axis=0)  # [1,H,W]

        # mask -> int64 [H,W]
        mask = mask.astype(np.int64)

        # sanity check class range
        mmin, mmax = int(mask.min()), int(mask.max())
        if mmin < 0 or mmax >= self.num_classes:
            raise ValueError(
                f"Mask class out of range in {mask_path}. "
                f"Found [{mmin}, {mmax}], expected [0, {self.num_classes-1}]"
            )

        return torch.from_numpy(img), torch.from_numpy(mask)
