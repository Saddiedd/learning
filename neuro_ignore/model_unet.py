from pathlib import Path
import cv2
import numpy as np
import torch
import torchvision
from torch.utils.data import Dataset


class Model:
    def __init__(self):
        self.device = torch.device("cuda" if torch.cuda.is_available() else "cpu")
        self.model = torchvision.models.resnet34(pretrained=True)


model = torchvision.models.resnet34()
print(model.weights)

