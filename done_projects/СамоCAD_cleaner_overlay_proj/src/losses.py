import torch
import torch.nn.functional as F

def dice_loss_with_logits(logits, targets, eps=1e-6):
    probs = torch.sigmoid(logits)
    num = 2.0 * (probs * targets).sum(dim=(2,3))
    den = (probs + targets).sum(dim=(2,3)) + eps
    dice = 1.0 - (num / den)
    return dice.mean()

def bce_dice_loss(logits, targets, bce_w=0.5, dice_w=0.5):
    bce = F.binary_cross_entropy_with_logits(logits, targets)
    dice = dice_loss_with_logits(logits, targets)
    return bce_w * bce + dice_w * dice
