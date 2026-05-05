from container import build_container


def main():

    container = build_container() #dependencies and services which we have
    arc_service = container.arcs
    dote_service = container.dotes
    image_service = container.images
    contour_service = container.contours




