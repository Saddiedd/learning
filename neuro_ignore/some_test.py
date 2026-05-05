import torch
import torch.nn as nn

bn = nn.BatchNorm2d(3)  # 3 канала
x = torch.randn(4, 3, 2, 2)  # батч 4x3x2x2
print("Вход:", x[0,0])  # первый пиксель первого канала первого изображения

out = bn(x)
print("После BN:", out[0,0])
print("running_mean:", bn.running_mean)  # накопленная статистика