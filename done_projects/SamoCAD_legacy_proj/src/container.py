from services.arcs import ArcsSerivce
from services.contours import ContoursService
from services.images import ImageService
from services.dotes import DotesService
from dataclasses import dataclass
from deps import build_deps


@dataclass
class Container:
    deps: object
    arcs: ArcsSerivce
    contours: ContoursService
    dotes: DotesService
    images: ImageService

def build_container() -> Container:
    deps = build_deps()

    arcs = ArcsSerivce(deps)
    contours = ContoursService(deps, arc_service=arcs)
    dotes = DotesService(deps)
    images = ImageService(deps)


    return Container(deps, arcs, contours, dotes, images)


