

# ==== ТОЧКИ ====

class DotesService:
    def __init__(self, deps):
        self.d = deps

    def dot_finder(self, XYZimg_array):

        XY = XYZimg_array[0]
        XZ = XYZimg_array[1]
        YZ = XYZimg_array[2]

        XYhierarchy, XY_contours = self.corner_finder(XY)
        XZhierarchy, XZ_contours = self.corner_finder(XZ)
        YZhierarchy, YZ_contours = self.corner_finder(YZ)

        self.corner_2D_to_3D(XY_contours, XZ_contours, YZ_contours)

    def corner_finder(self, img, aprox_value = 1):
        cv2 = self.d.cv2


        # НЕ РЕАЛИЗОВАНЫ ДУГИ!!!
        _, img_bin = cv2.threshold(img, 254, 255, cv2.THRESH_BINARY_INV)
        simple_contours, hierarchy = cv2.findContours(img_bin, cv2.RETR_TREE, cv2.CHAIN_APPROX_SIMPLE)
        #print(simple_contours)
        filtered_contours = []
        for i in range(len(simple_contours)):
            corners = simple_contours[i]
            filtered_corners = cv2.approxPolyDP(corners, aprox_value, False)
            filtered_contours.append(filtered_corners)
        filtered_contours = self.corner_fixer(filtered_contours)
        return(hierarchy, filtered_contours)

    def corner_fixer(self, contours):
        # Подгоняем съехавшие координаты стремясь к 0 в конце и удаляем дубли
        for i in range(len(contours)):
            contour = contours[i]
            for j in range(len(contour)):
                if contour[j][0][0] % 10 != 0:
                    if contour[j][0][0] % 10 <= 5:
                        contour[j][0][0] = contour[j][0][0] // 10 * 10
                    else:
                        contour[j][0][0] = contour[j][0][0] // 10 * 10 + 10
                if contour[j][0][1] % 10 != 0:
                    if contour[j][0][1] % 10 <= 5:
                        contour[j][0][1] = contour[j][0][1] // 10 * 10
                    else:
                        contour[j][0][1] = contour[j][0][1] // 10 * 10 + 10



            new_contour = []
            for j in range(len(contour)-1):
                if contour[j][0][0] == contour[(j+1) % len(contour)][0][0] and contour[j][0][1] == contour[(j+1) % len(contour)][0][1]:
                    pass
                new_contour.append(contour[j])
            contours[i] = new_contour

        #print(contours)
        return contours

    def corner_2D_to_3D(self, xy, xz, yz):
        np = self.d.np

        xy = np.vstack([np.array(contour).reshape(-1, 2) for contour in xy])
        xy = xy.reshape(-1, xy.shape[-1])
        xy = np.unique(xy, axis=0)

        xz = np.vstack([np.array(contour).reshape(-1, 2) for contour in xz])
        xz = xz.reshape(-1, xz.shape[-1])
        xz = np.unique(xz, axis=0)

        yz = np.vstack([np.array(contour).reshape(-1, 2) for contour in yz])
        yz = yz.reshape(-1, yz.shape[-1])
        yz = np.unique(yz, axis=0)

        XyZ = []
        xYZ = []
        corners_3D = []
        for i in range(len(xy)):
            x = xy[i][0]
            y = xy[i][1]
            for j in range(len(xz)):
                x1 = xz[j][0]
                z = xz[j][1]
                if x1 == x:
                    XyZ.append([int(x1),int(y),int(z)])

            for j in range(len(yz)):
                y1 = yz[j][0]
                z = yz[j][1]
                if y1 == y:
                    xYZ.append([int(x),int(y1),int(z)])

        for i in range(len(XyZ)):
            for j in range(len(xYZ)):
                if XyZ[i] == xYZ[j]:
                    corners_3D.append(XyZ[i])

        print(corners_3D)
# ==============