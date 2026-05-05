
from dataclasses import dataclass

@dataclass(frozen=True)
class Deps:
    cv2: object
    np: object
    Image: object
    ransac: object
    ski: object
    plt: object
    CircleModel: object
    # 2)

def build_deps() -> Deps:
    import cv2
    import numpy as np
    from PIL import Image
    from skimage.measure import ransac, CircleModel
    import skimage as ski
    import matplotlib.pyplot as plt # 1) Если хотим добавить еще зависимости, то вписываем сюда


    return Deps(cv2=cv2, np=np, Image=Image, ransac=ransac, ski=ski, plt=plt, CircleModel=CircleModel) # 3) потом нужно подставить зависимость как атрибут в 3) и передать его сюда
    # после этого не нужно копипастить ту или иную библу в каждый файл - во всех сервисах уже есть импорт этого класса зависимостей. Нужно просто обратиться.
