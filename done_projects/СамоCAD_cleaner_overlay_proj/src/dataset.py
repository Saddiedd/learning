from pathlib import Path
import cv2
import numpy as np
import torch
from torch.utils.data import Dataset

class DrawingDataset(Dataset):
    def __init__(self, images_dir, masks_dir, transform=None):
        self.images = sorted(Path(images_dir).glob("*.png"))
        self.masks = sorted(Path(masks_dir).glob("*.png"))
        assert len(self.images) == len(self.masks), "images/masks count mismatch"   # получаем все маски и картинки а также список аугментаций
        self.transform = transform

    def __len__(self):
        return len(self.images) # получение длины списка картинок

    def __getitem__(self, idx): # включается, когда идёт обращение по индексу к объекту датасета dataset[idx]
        img = cv2.imread(str(self.images[idx]), cv2.IMREAD_GRAYSCALE)
        mask = cv2.imread(str(self.masks[idx]), cv2.IMREAD_GRAYSCALE)

        if img is None or mask is None:
            raise ValueError(f"Broken file at index {idx}")

        img = img.astype(np.float32) / 255.0 # получение списка байтов изображения и перевод в 0..1
        mask = (mask > 127).astype(np.float32) # порог - 127 - тоже 0..1

        if self.transform is not None:
            aug = self.transform(image=img, mask=mask)
            img, mask = aug["image"], aug["mask"]

        img = torch.from_numpy(img).unsqueeze(0)   # [1,H,W]
        mask = torch.from_numpy(mask).unsqueeze(0) # [1,H,W]
        return img, mask # на выходе тензоры



